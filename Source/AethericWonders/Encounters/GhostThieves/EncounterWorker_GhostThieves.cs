using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace AethericWonders
{
    public class GhostThievesProperties : EncounterWorkerProperties
    {
        public PawnKindDef pawnKind;

        /// <summary>Home colony wealth, to how many ghosts come at once (rounded).</summary>
        public SimpleCurve countByWealth;

        public override IEnumerable<string> ConfigErrors()
        {
            if (pawnKind == null)
            {
                yield return "workerProperties.pawnKind is missing";
            }
            if (countByWealth == null || countByWealth.PointsCount == 0)
            {
                yield return "workerProperties.countByWealth is empty";
            }
        }
    }

    /// <summary>Cloaked thieves come through at home, take materials and run for the portal. What
    /// they do once here is their own AI's (<see cref="JobGiver_GhostThief"/>).</summary>
    public class EncounterWorker_GhostThieves : EncounterWorker
    {
        private GhostThievesProperties Properties => (GhostThievesProperties)def.workerProperties;

        public override bool CanHappen(EncounterContext c)
        {
            return c.end == EncounterEnd.Home && c.arrivalCell.IsValid && TheftRules.AnyOn(c.map);
        }

        public int CountFor(float wealth) => Math.Max(1, Mathf.RoundToInt(Properties.countByWealth.Evaluate(wealth)));

        public override bool TryStart(EncounterContext c, out LookTargets arrived)
        {
            var ghosts = new List<Pawn>();
            int count = CountFor(c.map.wealthWatcher.WealthTotal);
            for (int i = 0; i < count; i++)
            {
                if (!c.TryFindCellNearEnd(out IntVec3 cell))
                {
                    cell = c.arrivalCell;
                }
                ghosts.Add(GhostThieves.Spawn(Properties.pawnKind, cell, c.map, c.trip.altar));
            }
            arrived = new LookTargets(ghosts);
            return true;
        }

        /// <summary>Every ghost drops what it carries and fades. By every map, because the altar
        /// may be gone already; only one portal is ever open.</summary>
        public override void PortalClosing(PortalTrip trip)
        {
            foreach (Map map in Find.Maps.ToList())
            {
                foreach (Pawn_GhostThief ghost in GhostThieves.On(map).ToList())
                {
                    ghost.FadeAway();
                }
            }
        }
    }
}
