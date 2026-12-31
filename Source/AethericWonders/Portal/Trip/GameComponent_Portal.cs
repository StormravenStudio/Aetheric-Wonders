using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace AethericWonders
{
    /// <summary>Holds the one open trip of the game. The game adds it to old saves by itself.</summary>
    public class GameComponent_Portal : GameComponent
    {
        private const int CheckInterval = 250;

        private PortalTrip trip;

        public GameComponent_Portal(Game game)
        {
        }

        public static GameComponent_Portal Instance => Current.Game?.GetComponent<GameComponent_Portal>();

        /// <summary>The open trip, or null.</summary>
        public PortalTrip Trip => trip;

        /// <summary>A portal is being opened: the far map is about to be made. Not saved.</summary>
        public bool Opening { get; private set; }

        /// <summary>Opens the portal in this altar, behind a loading screen. It happens once the
        /// current tick or click is over, not within this call.</summary>
        public void StartOpening(Building_PortalAltar altar)
        {
            if (!altar.CanSwitchOn.Accepted)
            {
                return;
            }
            Opening = true;
            LongEventHandler.QueueLongEvent(() => Open(altar), "AW_OpeningPortal", false, null);
        }

        /// <summary>Records a portal that has just opened. Both ends and the far map exist
        /// already. False if another portal is open.</summary>
        public bool BeginTrip(Building_PortalAltar altar, Building_PortalBack portalBack, PortalDestination destination)
        {
            if (trip != null)
            {
                return false;
            }
            int now = Find.TickManager.TicksGame;
            portalBack.altar = altar;
            destination.tripOpen = true;
            // Before the charge is taken, so that a failure here leaves it in the altar.
            string surprise = altar.def.GetModExtension<AltarLayersExtension>()?.PickSurprise();
            altar.Notify_PortalOpened();
            int length = AethericWondersMod.Settings.timeOpenDays * GenDate.TicksPerDay;
            trip = new PortalTrip
            {
                altar = altar,
                portalBack = portalBack,
                destination = destination,
                openedTick = now,
                closesTick = now + length,
                lengthTicks = length,
                surprise = surprise
            };
            altar.RefreshLight();
            portalBack.RefreshLight();
            return true;
        }

        /// <summary>Changes what the open portal shows, whatever the weights: a surprise's name, or
        /// null for the black hole. False if no portal is open.</summary>
        public bool ShowSurprise(string name)
        {
            if (trip == null)
            {
                return false;
            }
            trip.surprise = name;
            return true;
        }

        /// <summary>The one way a trip ends, whatever the cause. Nobody is moved: everyone stays on
        /// the map they are on.</summary>
        public void CloseTrip()
        {
            if (trip == null || trip.closing)
            {
                return;
            }
            trip.closing = true;
            Building_PortalAltar altar = trip.altar;
            PortalDestination destination = trip.destination;
            Building_PortalBack portalBack = trip.portalBack;
            // Each step on its own: one that fails must not leave the portal open.
            Try("stop the crossing at the altar", () => altar?.StopCrossing());
            // While the portal back still stands.
            int vanished = 0;
            Try("end the encounters", () => vanished = EncounterScheduler.PortalClosing(trip));
            Try("stop the crossing at the portal back", () => portalBack?.StopCrossing());
            Try("remove the portal back", () =>
            {
                if (portalBack != null && portalBack.Spawned)
                {
                    portalBack.Destroy();
                }
            });
            // It marks the trip over before anything in it can fail.
            Try("close the far side", () => destination?.Notify_PortalClosed());
            trip = null;
            Try("put out the light", () => altar?.RefreshLight());
            Try("tell the player", () => TellClosed(altar, destination, vanished > 0));
        }

        private static void Try(string what, Action step)
        {
            try
            {
                step();
            }
            catch (Exception ex)
            {
                LogOnce.Error("close:" + what + ":" + ex.GetType().Name,
                    $"Closing the aether portal, could not {what}: {ex}");
            }
        }

        public override void GameComponentTick()
        {
            if (trip == null)
            {
                return;
            }
            int now = Find.TickManager.TicksGame;
            if (now >= trip.closesTick || (now % CheckInterval == 0 && !BothSidesExist()))
            {
                CloseTrip();
                return;
            }
            if (!trip.warned && trip.TicksLeft <= trip.WarnTicks)
            {
                trip.warned = true;
                WarnTimeLow();
            }
            // Once an hour, counted from the opening.
            if (EncounterScheduler.RunsByItself && now > trip.openedTick
                && (now - trip.openedTick) % GenDate.TicksPerHour == 0)
            {
                EncounterScheduler.HourlyCheck(trip, now);
            }
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            EncounterScheduler.Reset();
            // Both maps are back by now.
            trip?.altar?.RefreshLight();
            trip?.portalBack?.RefreshLight();
        }

        /// <summary>The one low-time warning. It takes the player to whoever is still away, or to
        /// the portal back if nobody is.</summary>
        private void WarnTimeLow()
        {
            List<Pawn> away = trip.destination?.OwnPawns() ?? new List<Pawn>();
            string left = trip.TicksLeft.ToStringTicksToPeriod();
            Find.LetterStack.ReceiveLetter(
                "AW_PortalLowLabel".Translate(),
                away.Count > 0
                    ? "AW_PortalLowAwayText".Translate(left, PortalDestination.Names(away))
                    : "AW_PortalLowText".Translate(left),
                LetterDefOf.NegativeEvent,
                away.Count > 0 ? new LookTargets(away) : new LookTargets(trip.portalBack));
        }

        private static void TellClosed(Building_PortalAltar altar, PortalDestination destination,
            bool vanished)
        {
            string also = vanished ? "\n\n" + "AW_PortalClosedVanished".Translate() : string.Empty;
            List<Pawn> stranded = destination?.OwnPawns() ?? new List<Pawn>();
            if (stranded.Count > 0)
            {
                Find.LetterStack.ReceiveLetter(
                    "AW_PortalClosedLabel".Translate(),
                    "AW_PortalClosedStrandedText".Translate(PortalDestination.Names(stranded)) + also,
                    LetterDefOf.NegativeEvent,
                    new LookTargets(stranded));
                return;
            }
            Find.LetterStack.ReceiveLetter(
                "AW_PortalClosedLabel".Translate(),
                "AW_PortalClosedText".Translate() + also,
                LetterDefOf.NeutralEvent,
                altar != null && altar.Spawned ? new LookTargets(altar) : LookTargets.Invalid);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref trip, "trip");
        }

        /// <summary>Makes the far side. If any part of it fails, all of it is undone and the altar
        /// keeps its charge.</summary>
        private void Open(Building_PortalAltar altar)
        {
            Opening = false;
            if (!altar.Spawned || !altar.CanSwitchOn.Accepted)
            {
                return;
            }
            PortalDestination destination = null;
            Building_PortalBack portalBack = null;
            Map map;
            try
            {
                if (!DestinationFinder.TryFindTile(altar.Map.Tile, out PlanetTile tile))
                {
                    altar.Notify_NoDestination();
                    Messages.Message("AW_OpenFailed_NoDestination".Translate(), altar, MessageTypeDefOf.NegativeEvent);
                    return;
                }
                WorldObjectDef def = AethericWondersDefOf.AW_PortalDestination;
                destination = (PortalDestination)WorldObjectMaker.MakeWorldObject(def);
                destination.Tile = tile;
                destination.SetFaction(Faction.OfPlayer);
                destination.tripOpen = true;
                Find.WorldObjects.Add(destination);
                map = GetOrGenerateMapUtility.GetOrGenerateMap(tile, def.overrideMapSize ?? Find.World.info.initialMapSize, def);
                if (!DestinationFinder.TryFindArrivalSpot(map, out IntVec3 spot))
                {
                    Undo(destination, null);
                    Messages.Message("AW_OpenFailed".Translate(), altar, MessageTypeDefOf.NegativeEvent);
                    return;
                }
                portalBack = (Building_PortalBack)ThingMaker.MakeThing(AethericWondersDefOf.AW_PortalBack);
                portalBack.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(portalBack, spot, map, Rot4.North);
                if (spot.Fogged(map))
                {
                    FloodFillerFog.FloodUnfog(spot, map);
                }
                if (!BeginTrip(altar, portalBack, destination))
                {
                    Undo(destination, portalBack);
                    return;
                }
            }
            catch (Exception ex)
            {
                LogOnce.Error("open:" + ex.GetType().Name, $"Could not open the aether portal: {ex}");
                Undo(destination, portalBack);
                Messages.Message("AW_OpenFailed".Translate(), altar, MessageTypeDefOf.NegativeEvent);
                return;
            }
            float temperature = map.mapTemperature.OutdoorTemp;
            FarSideLineDef.Fitting(map.Biome, temperature).TryRandomElement(out FarSideLineDef line);
            Find.LetterStack.ReceiveLetter(
                "AW_PortalOpenedLabel".Translate(),
                "AW_PortalOpenedText".Translate(map.Biome.label,
                    temperature.ToStringTemperature("F0"),
                    AethericWondersMod.Settings.timeOpenDays,
                    line?.description ?? string.Empty),
                LetterDefOf.PositiveEvent,
                portalBack);
        }

        private static void Undo(PortalDestination destination, Building_PortalBack portalBack)
        {
            if (portalBack != null && portalBack.Spawned)
            {
                portalBack.Destroy();
            }
            if (destination != null && !destination.Destroyed)
            {
                destination.tripOpen = false;
                // Takes its map with it.
                destination.Destroy();
            }
        }

        /// <summary>The altar and the portal back still stand, each on a map. This covers a colony
        /// that is abandoned.</summary>
        private bool BothSidesExist()
        {
            return trip.altar != null && trip.altar.Spawned
                && trip.portalBack != null && trip.portalBack.Spawned
                && trip.destination != null && !trip.destination.Destroyed && trip.destination.HasMap;
        }
    }
}
