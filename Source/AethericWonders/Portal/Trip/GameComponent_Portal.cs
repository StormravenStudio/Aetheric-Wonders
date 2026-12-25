using RimWorld;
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
            trip = new PortalTrip
            {
                altar = altar,
                portalBack = portalBack,
                destination = destination,
                openedTick = now,
                closesTick = now + AethericWondersMod.Settings.timeOpenDays * GenDate.TicksPerDay
            };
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
            trip.altar?.StopCrossing();
            Building_PortalBack portalBack = trip.portalBack;
            if (portalBack != null)
            {
                portalBack.StopCrossing();
                if (portalBack.Spawned)
                {
                    portalBack.Destroy();
                }
            }
            if (trip.destination != null)
            {
                trip.destination.tripOpen = false;
            }
            trip = null;
        }

        public override void GameComponentTick()
        {
            if (trip != null && Find.TickManager.TicksGame % CheckInterval == 0 && !BothSidesExist())
            {
                CloseTrip();
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref trip, "trip");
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
