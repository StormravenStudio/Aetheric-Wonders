using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.Sound;

namespace AethericWonders
{
    /// <summary>One end of the aether portal. The game's own portal jobs do all the carrying
    /// across; this class points them at the other end (specs/001-aether-portal/research.md, R1).
    /// Its Def needs tickerType Normal.</summary>
    public abstract class Building_PortalEnd : MapPortal, IThingGlower
    {
        /// <summary>Who has just crossed to the far side, until the next tick.</summary>
        private List<Pawn> justCrossed = new List<Pawn>();

        /// <summary>The end that this one leads to now, or null while there is no open portal
        /// between them.</summary>
        public Building_PortalEnd OtherEnd
        {
            get
            {
                PortalTrip trip = GameComponent_Portal.Instance?.Trip;
                if (trip == null || trip.closing)
                {
                    return null;
                }
                Building_PortalEnd other = null;
                if (trip.altar == this)
                {
                    other = trip.portalBack;
                }
                else if (trip.portalBack == this)
                {
                    other = trip.altar;
                }
                return other != null && other.Spawned ? other : null;
            }
        }

        /// <summary>This end of an open portal, which shines and gives light. It doesn't ask for
        /// the other end to stand: after loading, one map may be back before the other.</summary>
        public bool Lit
        {
            get
            {
                PortalTrip trip = GameComponent_Portal.Instance?.Trip;
                return trip != null && !trip.closing && (trip.altar == this || trip.portalBack == this);
            }
        }

        /// <summary>For the game's glower.</summary>
        public bool ShouldBeLitNow() => Lit;

        /// <summary>Switches the light to match. The glower hears nothing of the portal by
        /// itself.</summary>
        public void RefreshLight()
        {
            if (Spawned)
            {
                GetComp<CompGlower>()?.UpdateLit(Map);
            }
        }

        public override bool IsEnterable(out string reason)
        {
            if (!Spawned || OtherEnd == null)
            {
                reason = "AW_PortalClosed".Translate();
                return false;
            }
            return base.IsEnterable(out reason);
        }

        /// <summary>With the portal closed this is our own map, so that a delivery that comes late
        /// lands on the side it is on. Never the game's pocket map.</summary>
        public override Map GetOtherMap()
        {
            return OtherEnd?.Map ?? Map;
        }

        public override IntVec3 GetDestinationLocation()
        {
            Building_PortalEnd end = OtherEnd ?? this;
            return StandableCellBeside(end, end.Map);
        }

        public override void OnEntered(Pawn pawn)
        {
            // Not the base method: it expects a pocket map's exit.
            Notify_ThingAdded(pawn);
            Building_PortalEnd other = OtherEnd;
            if (other is Building_PortalBack)
            {
                // The enter job tells the pawn to unload right after this call.
                justCrossed.Add(pawn);
            }
            Building_PortalEnd heard = Find.CurrentMap == Map ? this : other;
            if (heard != null && Find.CurrentMap == heard.Map)
            {
                def.portal?.traverseSound?.PlayOneShot(heard);
            }
        }

        public override string GetInspectString()
        {
            string text = base.GetInspectString();
            if (OtherEnd == null)
            {
                return text;
            }
            string left = "AW_PortalTimeLeft".Translate(
                GameComponent_Portal.Instance.Trip.TicksLeft.ToStringTicksToPeriod());
            return text.NullOrEmpty() ? left : text + "\n" + left;
        }

        /// <summary>Ends the group job and the hauling to this end. The enter job ends by itself
        /// once the portal is closed.</summary>
        public void StopCrossing()
        {
            // This end may be gone before its next tick.
            SettleCrossed();
            if (Spawned)
            {
                // The game's method expects the list to be there.
                leftToLoad ??= new List<TransferableOneWay>();
                CancelLoad();
            }
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            bool open = OtherEnd != null;
            foreach (Gizmo gizmo in base.GetGizmos())
            {
                if (gizmo is Command_Action command && command.icon == EnterTex)
                {
                    // No send button at all while there is nowhere to send anyone.
                    if (!open)
                    {
                        continue;
                    }
                    // Our own window: the game's one also lists prisoners, guests and mechanoids.
                    command.action = () => Find.WindowStack.Add(new Dialog_SendThroughPortal(this));
                }
                yield return gizmo;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref justCrossed, "justCrossed", LookMode.Reference);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                justCrossed ??= new List<Pawn>();
                justCrossed.RemoveAll(p => p == null);
            }
        }

        protected override void Tick()
        {
            base.Tick();
            SettleCrossed();
        }

        /// <summary>Whoever went over to the far side keeps their pack.</summary>
        private void SettleCrossed()
        {
            if (justCrossed.Count == 0)
            {
                return;
            }
            foreach (Pawn pawn in justCrossed)
            {
                if (pawn.inventory != null && pawn.MapHeld != Map)
                {
                    pawn.inventory.UnloadEverything = false;
                }
            }
            justCrossed.Clear();
        }

        /// <summary>A cell next to the building, the front first. Never the building itself.</summary>
        private static IntVec3 StandableCellBeside(Thing thing, Map map)
        {
            foreach (IntVec3 cell in GenAdj.CellsAdjacent8Way(thing)
                         .Where(c => c.InBounds(map) && c.Standable(map))
                         .OrderBy(c => c.z)
                         .ThenBy(c => Math.Abs(c.x - thing.Position.x)))
            {
                return cell;
            }
            CellRect footprint = thing.OccupiedRect();
            IntVec3 near = CellFinder.StandableCellNear(thing.Position, map, 8f, c => !footprint.Contains(c));
            return near.IsValid ? near : thing.Position;
        }
    }
}
