using System;
using System.Linq;
using RimWorld;
using Verse;

namespace AethericWonders
{
    /// <summary>What is tethered to the portal vanishes when it closes (FR-041). The list is the
    /// trip's own, so it works whatever has since become of the encounter that brought them.</summary>
    public static class Tether
    {
        /// <summary>Removes every living tethered creature, wherever it is. No corpse, no leavings
        /// and no letter; the dead stay where they lie. Returns how many went.</summary>
        public static int Vanish(PortalTrip trip)
        {
            int gone = 0;
            foreach (Pawn pawn in trip.tethered.ToList())
            {
                // Each on its own: one that fails must not keep the others.
                try
                {
                    if (pawn == null || pawn.Dead || pawn.Destroyed)
                    {
                        continue;
                    }
                    DropWhatItHas(pawn);
                    // Out of whoever or whatever has it.
                    pawn.holdingOwner?.Remove(pawn);
                    pawn.Destroy();
                    gone++;
                }
                catch (Exception ex)
                {
                    LogOnce.Error("tether:" + ex.GetType().Name,
                        $"Closing the aether portal, could not remove {pawn.ToStringSafe()}: {ex}");
                }
            }
            return gone;
        }

        /// <summary>Puts down what it carries and holds, which is not its to take along.</summary>
        private static void DropWhatItHas(Pawn pawn)
        {
            Map map = pawn.MapHeld;
            if (map == null)
            {
                return;
            }
            IntVec3 cell = pawn.PositionHeld;
            // Straight from the container: the carry tracker's own drop forbids what a hostile drops.
            pawn.carryTracker?.innerContainer.TryDropAll(cell, map, ThingPlaceMode.Near, FreeToUse);
            pawn.equipment?.DropAllEquipment(cell, forbid: false);
            pawn.inventory?.innerContainer.TryDropAll(cell, map, ThingPlaceMode.Near, FreeToUse);
        }

        // Also lifts a forbid the piece already had, or one set on the stack it merged into.
        private static void FreeToUse(Thing thing, int count) => thing.SetForbidden(false, warnOnFail: false);
    }
}
