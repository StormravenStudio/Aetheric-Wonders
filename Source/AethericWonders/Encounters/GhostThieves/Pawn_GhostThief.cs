using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace AethericWonders
{
    /// <summary>A ghost thief. Its loot is in its own inventory, so the game saves it, and is
    /// dropped on every way off the map but through the portal.</summary>
    public class Pawn_GhostThief : Pawn
    {
        private CompGhostThief comp;

        public CompGhostThief Comp => comp ?? (comp = GetComp<CompGhostThief>());

        public bool Cloaked => Comp.cloaked;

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
            Comp.SetDuty();
            Drawer?.renderer?.SetAllGraphicsDirty();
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
            for (int i = things.Count - 1; i >= 0; i--)
            {
                if (things.TryDrop(things[i], Position, Map, ThingPlaceMode.Near, out Thing dropped))
                {
                    dropped.SetForbidden(false, warnOnFail: false);
                }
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

        public static bool AnyCloakedOn(Map map) => On(map).Any(g => g.Cloaked);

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
