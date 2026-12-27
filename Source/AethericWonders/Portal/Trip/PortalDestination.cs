using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace AethericWonders
{
    /// <summary>The far side of a portal: a camp-like map on the world map, which is why anyone
    /// left there can walk home (specs/001-aether-portal/research.md, R2). Unlike a camp, its map
    /// is kept while the portal is open, and while a colony animal is on it.</summary>
    public class PortalDestination : MapParent
    {
        /// <summary>The game's own numbers for a camp: raiders after four days, a warning after
        /// one.</summary>
        private const int RaidAfterTicks = 4 * GenDate.TicksPerDay;
        private const int RaidNoticeAfterTicks = GenDate.TicksPerDay;

        public bool tripOpen;

        /// <summary>The player has given up the animals left here alone.</summary>
        public bool animalsGivenUp;

        /// <summary>The colony's living people and animals on this map, carried ones too, people
        /// first.</summary>
        public List<Pawn> OwnPawns()
        {
            if (!HasMap)
            {
                return new List<Pawn>();
            }
            return Map.mapPawns.AllPawns
                .Where(p => !p.Dead && p.Faction == Faction.OfPlayer && !p.IsPrisoner)
                .OrderBy(p => p.IsAnimal)
                .ToList();
        }

        public static string Names(IEnumerable<Pawn> pawns)
        {
            return string.Join(", ", pawns.Select(p => p.LabelShortCap));
        }

        /// <summary>Only animals of the colony are left, so the player may give them up.</summary>
        private bool CanGiveUpAnimals
        {
            get
            {
                if (tripOpen || animalsGivenUp)
                {
                    return false;
                }
                List<Pawn> own = OwnPawns();
                return own.Count > 0 && own.All(p => p.IsAnimal);
            }
        }

        /// <summary>From now on this is a camp like any other, raids included.</summary>
        public void Notify_PortalClosed()
        {
            tripOpen = false;
            if (HasMap)
            {
                GetComponent<TimedDetectionRaids>()?.StartDetectionCountdown(RaidAfterTicks, RaidNoticeAfterTicks);
            }
        }

        public override bool ShouldRemoveMapNow(out bool alsoRemoveWorldObject)
        {
            alsoRemoveWorldObject = false;
            if (tripOpen
                || Map.mapPawns.AnyPawnBlockingMapRemoval
                || TransporterUtility.IncomingTransporterPreventingMapRemoval(Map)
                || (!animalsGivenUp && OwnPawns().Any(p => p.IsAnimal)))
            {
                return false;
            }
            alsoRemoveWorldObject = true;
            return true;
        }

        /// <summary>While the portal is open the storyteller leaves this map alone: the only dangers
        /// are what comes through the portal. Afterwards it is a camp like any other.</summary>
        public override IEnumerable<IncidentTargetTagDef> IncidentTargetTags()
        {
            if (tripOpen)
            {
                yield break;
            }
            foreach (IncidentTargetTagDef tag in base.IncidentTargetTags())
            {
                yield return tag;
            }
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos())
            {
                yield return gizmo;
            }
            if (!CanGiveUpAnimals)
            {
                yield break;
            }
            yield return new Command_Action
            {
                defaultLabel = "AW_GiveUpAnimals".Translate(),
                defaultDesc = "AW_GiveUpAnimalsDesc".Translate(),
                icon = ContentFinder<Texture2D>.Get("UI/Designators/Cancel"),
                action = ConfirmGiveUpAnimals
            };
        }

        private void ConfirmGiveUpAnimals()
        {
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                "AW_GiveUpAnimalsConfirm".Translate(Names(OwnPawns())),
                () =>
                {
                    // A colonist may have arrived while the question stood.
                    if (CanGiveUpAnimals)
                    {
                        animalsGivenUp = true;
                    }
                },
                destructive: true));
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref tripOpen, "tripOpen");
            Scribe_Values.Look(ref animalsGivenUp, "animalsGivenUp");
        }
    }
}
