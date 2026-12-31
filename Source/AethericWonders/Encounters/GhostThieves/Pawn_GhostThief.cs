using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>A ghost thief. Its loot is in its own inventory, so the game saves it, and is
    /// dropped on every way off the map but through the portal.</summary>
    public class Pawn_GhostThief : Pawn
    {
        private CompGhostThief comp;

        public CompGhostThief Comp => comp ?? (comp = GetComp<CompGhostThief>());

        public bool Cloaked => Comp.cloaked;

        /// <summary>The cloak has broken and the ghost has not ticked since.</summary>
        public bool JustUncloaked => Comp.justUncloaked;

        /// <summary>The field behind Position, to write another cell into a save without moving
        /// the ghost.</summary>
        private static readonly AccessTools.FieldRef<Thing, IntVec3> PositionField =
            AccessTools.FieldRefAccess<Thing, IntVec3>("positionInt");

        /// <summary>The stolen stack, or null.</summary>
        public Thing Loot
        {
            get
            {
                ThingOwner<Thing> things = inventory?.innerContainer;
                return things != null && things.Count > 0 ? things[0] : null;
            }
        }

        /// <summary>Breaks the cloak, for good.</summary>
        public void BreakCloak()
        {
            if (!Comp.cloaked || Destroyed)
            {
                return;
            }
            Comp.cloaked = false;
            // Not at once: the explosion that calls this may still be going through the things
            // around the ghost.
            Comp.justUncloaked = true;
            Comp.SetDuty();
            Drawer?.renderer?.SetAllGraphicsDirty();
        }

        protected override void Tick()
        {
            if (Comp.justUncloaked)
            {
                StartWalking();
            }
            base.Tick();
        }

        /// <summary>The first tick without the cloak: out of whatever solid or unseen place the
        /// ghost is in, and on to a new job, which walks.</summary>
        private void StartWalking()
        {
            Comp.justUncloaked = false;
            if (!Spawned)
            {
                return;
            }
            IntVec3 cell = CellInSight();
            if (cell != Position)
            {
                Position = cell;
            }
            // Every time: whatever way it came, the pather has it where it stands now.
            pather.Notify_Teleported_Int();
            if (jobs?.curJob != null)
            {
                jobs.EndCurrentJob(JobCondition.InterruptForced);
            }
        }

        /// <summary>The ghost's own cell, or the nearest free one if it is in something
        /// solid.</summary>
        private IntVec3 CellOutside()
        {
            if (!GhostGlide.IsSolid(Position, Map))
            {
                return Position;
            }
            IntVec3 free = GhostGlide.NearestFree(Position, Map);
            return free.IsValid ? free : Position;
        }

        /// <summary>As <see cref="CellOutside"/>, but never where the player can't see, so that
        /// neither the ghost nor its loot comes out in an undiscovered place.</summary>
        private IntVec3 CellInSight()
        {
            if (!GhostGlide.IsSolid(Position, Map) && !Position.Fogged(Map))
            {
                return Position;
            }
            IntVec3 free = GhostGlide.NearestFree(Position, Map);
            // Deep in undiscovered ground: by the altar it came for.
            if (!free.IsValid && Comp.altar != null && Comp.altar.Map == Map)
            {
                free = GhostGlide.NearestFree(Comp.altar.Position, Map);
            }
            return free.IsValid ? free : Position;
        }

        /// <summary>The game drops a building it finds a pawn inside when loading, so a ghost in
        /// something solid is written to the save as standing outside it, with its real cell
        /// beside that. Nothing moves in the running game.</summary>
        public override void ExposeData()
        {
            if (Scribe.mode != LoadSaveMode.Saving || !Spawned)
            {
                base.ExposeData();
                return;
            }
            IntVec3 real = Position;
            IntVec3 written = CellOutside();
            Comp.realCell = written == real ? IntVec3.Invalid : real;
            PositionField(this) = written;
            try
            {
                base.ExposeData();
            }
            finally
            {
                PositionField(this) = real;
                Comp.realCell = IntVec3.Invalid;
            }
        }

        /// <summary>After loading, with the whole map there and before the first tick: a ghost that
        /// still has its cloak goes back into its real cell.</summary>
        public override void PostMapInit()
        {
            base.PostMapInit();
            IntVec3 cell = Comp.realCell;
            Comp.realCell = IntVec3.Invalid;
            if (cell.IsValid && Cloaked && cell.InBounds(Map))
            {
                Position = cell;
                Notify_Teleported(endCurrentJob: false);
            }
        }

        public override void Notify_Explosion(Explosion explosion)
        {
            base.Notify_Explosion(explosion);
            CloakBreaking.FromExplosion(this, explosion);
        }

        public override void DynamicDrawPhaseAt(DrawPhase phase, Vector3 drawLoc, bool flip = false)
        {
            base.DynamicDrawPhaseAt(phase, drawLoc, flip);
            if (phase == DrawPhase.Draw)
            {
                GhostLootDrawing.Draw(this, drawLoc);
            }
        }

        /// <summary>Takes a stack, or part of it, into empty hands.</summary>
        public bool TakeLoot(Thing thing, int count)
        {
            if (Loot != null || thing == null || thing.Destroyed || count <= 0)
            {
                return false;
            }
            Thing taken = thing.SplitOff(System.Math.Min(count, thing.stackCount));
            if (!inventory.innerContainer.TryAdd(taken))
            {
                GenPlace.TryPlaceThing(taken, Position, Map, ThingPlaceMode.Near);
                return false;
            }
            Comp.target = null;
            return true;
        }

        /// <summary>Puts everything it carries down where it stands, free to use.</summary>
        public void DropLoot()
        {
            if (!Spawned || inventory == null)
            {
                return;
            }
            ThingOwner<Thing> things = inventory.innerContainer;
            // From inside a wall or a mass of rock there may be no room near enough.
            IntVec3 cell = CellInSight();
            for (int i = things.Count - 1; i >= 0; i--)
            {
                // For every piece: a load above the stack limit lands as several.
                things.TryDrop(things[i], cell, Map, ThingPlaceMode.Near, out _,
                    (piece, count) => piece.SetForbidden(false, warnOnFail: false));
            }
        }

        /// <summary>Gives up: drops its loot and is gone.</summary>
        public void FadeAway()
        {
            if (Destroyed)
            {
                return;
            }
            DropLoot();
            Destroy();
        }

        /// <summary>The one way out that keeps the loot: it is gone, and the player is told what it
        /// was.</summary>
        public void LeaveThroughPortal()
        {
            Thing loot = Loot;
            if (loot != null)
            {
                Messages.Message("AW_GhostTook".Translate(loot.LabelCap),
                    Comp.altar != null && Comp.altar.Spawned ? new LookTargets(Comp.altar) : LookTargets.Invalid,
                    MessageTypeDefOf.NegativeEvent);
                inventory.innerContainer.ClearAndDestroyContents();
            }
            Destroy();
        }

        public override void Kill(DamageInfo? dinfo, Hediff exactCulprit = null)
        {
            DropLoot();
            base.Kill(dinfo, exactCulprit);
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            // WillReplace is a jump or the like: it lands again with what it carries.
            if (mode != DestroyMode.WillReplace)
            {
                DropLoot();
            }
            base.DeSpawn(mode);
        }
    }

    /// <summary>Making and finding ghost thieves.</summary>
    public static class GhostThieves
    {
        public static IEnumerable<Pawn_GhostThief> On(Map map) =>
            map?.mapPawns.AllPawnsSpawned.OfType<Pawn_GhostThief>() ?? Enumerable.Empty<Pawn_GhostThief>();

        /// <summary>The ghosts' hidden faction, hostile for good. Made when first needed, so that
        /// an existing save gets it too.</summary>
        public static Faction Faction()
        {
            FactionDef def = AethericWondersDefOf.AW_GhostThiefFaction;
            Faction faction = Find.FactionManager.FirstFactionOfDef(def);
            if (faction == null)
            {
                faction = FactionGenerator.NewGeneratedFaction(new FactionGeneratorParms(def));
                Find.FactionManager.Add(faction);
            }
            return faction;
        }

        /// <summary>One cloaked ghost at this cell, to leave again through this altar.</summary>
        public static Pawn_GhostThief Spawn(PawnKindDef kind, IntVec3 cell, Map map, Building_PortalAltar altar)
        {
            // A young age, so that the game deals it no scars of old age.
            var ghost = (Pawn_GhostThief)PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction(),
                tile: map.Tile, forceGenerateNewPawn: true, fixedBiologicalAge: 1f, fixedChronologicalAge: 1f));
            ghost.Comp.altar = altar;
            GenSpawn.Spawn(ghost, cell, map);
            return ghost;
        }
    }
}
