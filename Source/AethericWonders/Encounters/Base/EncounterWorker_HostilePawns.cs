using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace AethericWonders
{
    /// <summary>One kind of creature that can come through. A name, not a reference, so that one
    /// another mod has renamed is skipped instead of being an XML error.</summary>
    public class HostilePawnOption
    {
        public string kind;
        public float cost;
        public float weight = 1f;
    }

    public class HostilePawnsProperties : EncounterWorkerProperties
    {
        public string faction;
        public List<HostilePawnOption> options;

        /// <summary>The strength spent is never below this, nor above the maximum.</summary>
        public float minPoints;
        public float maxPoints = float.MaxValue;

        /// <summary>The colony's threat points are multiplied by this.</summary>
        public float pointsFactor = 1f;

        /// <summary>The creatures are the base mod's summoned ones, which vanish unless the bridge
        /// makes them stay.</summary>
        public bool summonedByBaseMod;

        /// <summary>They are tethered to the portal, and vanish when it closes.</summary>
        public bool tethered;

        public override IEnumerable<string> ConfigErrors()
        {
            if (faction.NullOrEmpty())
            {
                yield return "workerProperties.faction is missing";
            }
            if (options.NullOrEmpty() || options.Any(o => o.kind.NullOrEmpty() || o.cost <= 0f || o.weight <= 0f))
            {
                yield return "workerProperties.options each need a kind, and a cost and weight above 0";
            }
            if (maxPoints < minPoints)
            {
                yield return "workerProperties.maxPoints is below minPoints";
            }
        }
    }

    /// <summary>Creatures come through beside a portal end and attack
    /// (specs/001-aether-portal/research.md, R9). The strength follows the home colony, at either
    /// end.</summary>
    public class EncounterWorker_HostilePawns : EncounterWorker
    {
        private HostilePawnsProperties Properties => (HostilePawnsProperties)def.workerProperties;

        public override bool CanHappen(EncounterContext c)
        {
            return c.arrivalCell.IsValid
                && (!Properties.summonedByBaseMod || BaseMod.Bridge.Available(BridgeArea.Elementals))
                && FindFaction() != null
                && UsableOptions().Any(o => o.option.cost <= Properties.maxPoints);
        }

        /// <summary>What would come for a colony with these threat points. Spawns nothing.</summary>
        public List<PawnKindDef> Choose(float threatPoints)
        {
            float left = Math.Min(Properties.maxPoints,
                Math.Max(Properties.minPoints, threatPoints * Properties.pointsFactor));
            var usable = UsableOptions().ToList();
            var chosen = new List<PawnKindDef>();
            while (usable.Where(o => o.option.cost <= left)
                .TryRandomElementByWeight(o => o.option.weight, out var next))
            {
                chosen.Add(next.kind);
                left -= next.option.cost;
            }
            return chosen;
        }

        public override bool TryStart(EncounterContext c, out LookTargets arrived)
        {
            arrived = LookTargets.Invalid;
            Faction faction = FindFaction();
            Map home = c.trip.altar?.Map;
            if (faction == null || home == null)
            {
                return false;
            }
            var pawns = new List<Pawn>();
            foreach (PawnKindDef kind in Choose(StorytellerUtility.DefaultThreatPointsNow(home)))
            {
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, faction,
                    tile: c.map.Tile, forceGenerateNewPawn: true));
                if (!c.TryFindCellNearEnd(out IntVec3 cell))
                {
                    cell = c.arrivalCell;
                }
                GenSpawn.Spawn(pawn, cell, c.map);
                // At once, so that one is not left behind if what follows fails.
                if (Properties.tethered)
                {
                    c.trip.tethered.Add(pawn);
                }
                if (Properties.summonedByBaseMod)
                {
                    BaseMod.Bridge.PrepareSummoned(pawn);
                }
                pawns.Add(pawn);
            }
            if (pawns.Count == 0)
            {
                return false;
            }
            // They neither leave nor give up. Closing the portal takes away the tethered ones.
            LordMaker.MakeNewLord(faction, new LordJob_AssaultColony(faction, canKidnap: false,
                canTimeoutOrFlee: false, sappers: false, useAvoidGridSmart: false, canSteal: false), c.map, pawns);
            arrived = new LookTargets(pawns);
            return true;
        }

        private Faction FindFaction()
        {
            FactionDef factionDef = DefDatabase<FactionDef>.GetNamedSilentFail(Properties.faction);
            Faction faction = factionDef == null ? null : Find.FactionManager.FirstFactionOfDef(factionDef);
            if (faction == null)
            {
                LogOnce.Warning("faction:" + Properties.faction, $"The faction {Properties.faction} isn't in "
                    + $"this game, so {def.defName} can't happen.");
            }
            return faction;
        }

        private IEnumerable<(HostilePawnOption option, PawnKindDef kind)> UsableOptions()
        {
            foreach (HostilePawnOption option in Properties.options)
            {
                // A free creature (a config error) would be chosen without end.
                if (option.cost <= 0f)
                {
                    continue;
                }
                PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(option.kind);
                if (kind == null)
                {
                    LogOnce.Warning("kind:" + option.kind, $"There is no creature called {option.kind}, "
                        + $"so {def.defName} leaves it out.");
                    continue;
                }
                yield return (option, kind);
            }
        }
    }
}
