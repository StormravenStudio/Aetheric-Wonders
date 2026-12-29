using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>What the altar is doing. Worked out from what it holds, never saved.</summary>
    public enum AltarState
    {
        Unavailable,
        NotOpened,
        Charging,
        NothingChargingIt,
        Ready,
        Open
    }

    /// <summary>The portal altar, the colony's end of the portal
    /// (specs/001-aether-portal/data-model.md, Portal altar).</summary>
    public class Building_PortalAltar : Building_PortalEnd, IThingHolder
    {
        /// <summary>How often meditating psycasters are counted.</summary>
        private const int MeditationInterval = 60;

        private bool opened;
        private AltarCharge store;
        private AltarUpgrade upgrade;

        private bool magesMayCharge = true;
        private float manaToKeep = -1f;

        /// <summary>The last attempt to open found nowhere to go.</summary>
        private bool noDestination;

        private readonly AltarOddsLine odds = new AltarOddsLine();

        public Building_PortalAltar()
        {
            store = new AltarCharge(this);
            upgrade = new AltarUpgrade(this);
        }

        public PortalAltarExtension Numbers => def.GetModExtension<PortalAltarExtension>() ?? new PortalAltarExtension();

        /// <summary>The painted stone keeps its own colours, whatever blocks it is built from.</summary>
        public override Color DrawColor => Color.white;

        /// <summary>The portal has torn open for the first time.</summary>
        public bool Opened
        {
            get => opened;
            set => opened = value;
        }

        public AltarUpgrade Upgrade => upgrade;

        /// <summary>The upgrade step the encounters' odds follow, 0 to 3.</summary>
        public int UpgradeStep => upgrade.Step;

        /// <summary>The game's portal has no children. The materials for an upgrade are one, so
        /// that they are found like any other held thing.</summary>
        public new void GetChildHolders(List<IThingHolder> outChildren)
        {
            outChildren.Add(upgrade);
        }

        /// <summary>Units of aether held, never more than a full charge.</summary>
        public float Charge
        {
            get => store.Charge;
            set => store.Charge = value;
        }

        /// <summary>Follows the cooldown option.</summary>
        public float FullCharge => store.FullCharge;

        public bool Full => store.Full;

        /// <summary>Ticks until full at the present flow, or -1 if the altar isn't charging.</summary>
        public int TicksToFull
        {
            get
            {
                if (State != AltarState.Charging)
                {
                    return -1;
                }
                float rate = store.RecentUnitsPerTick;
                return rate > 0f ? Mathf.CeilToInt((FullCharge - Charge) / rate) : -1;
            }
        }

        /// <summary>Units of the first opening done so far.</summary>
        public float OpeningProgress
        {
            get => store.OpeningProgress;
            set => store.OpeningProgress = value;
        }

        public float OpeningUnits => store.OpeningUnits;

        /// <summary>The bar being filled now, from 0 to 1: the first opening, then the charge.</summary>
        public float BarFraction => opened ? Charge / FullCharge : OpeningProgress / OpeningUnits;

        /// <summary>Whether mages go to the altar by themselves.</summary>
        public bool MagesMayCharge
        {
            get => magesMayCharge;
            set => magesMayCharge = value;
        }

        /// <summary>The share of their mana that mages keep, 0 to 0.9.</summary>
        public float ManaToKeep
        {
            get => manaToKeep < 0f ? Numbers.defaultManaToKeep : manaToKeep;
            set => manaToKeep = Mathf.Clamp(value, 0f, 0.9f);
        }

        /// <summary>Whether mages and psycasters can add something now.</summary>
        public bool WantsWork
        {
            get
            {
                AltarState state = State;
                return state == AltarState.NotOpened || state == AltarState.Charging
                    || state == AltarState.NothingChargingIt;
            }
        }

        /// <summary>Whether pipes and reservoirs can add something now. The first opening is not
        /// theirs to do.</summary>
        public bool WantsAether => opened && WantsWork;

        /// <summary>Takes what fits and says how much that was.</summary>
        public float AddCharge(float units, ChargeSource source) => store.Add(units, source);

        /// <summary>Completes the first opening at once.</summary>
        public void TearOpen() => store.TearOpen();

        public AltarState State
        {
            get
            {
                PortalTrip trip = GameComponent_Portal.Instance?.Trip;
                if (trip != null && trip.altar == this)
                {
                    return AltarState.Open;
                }
                if (!BaseMod.Bridge.AetherEnabled)
                {
                    return AltarState.Unavailable;
                }
                if (!opened)
                {
                    return AltarState.NotOpened;
                }
                if (Full)
                {
                    return AltarState.Ready;
                }
                return store.CameInWithinTheHour
                    ? AltarState.Charging
                    : AltarState.NothingChargingIt;
            }
        }

        /// <summary>Whether the portal can be switched on now. A refusal carries its reason.</summary>
        public AcceptanceReport CanSwitchOn
        {
            get
            {
                switch (State)
                {
                    case AltarState.Open:
                        return Refuse("AW_CannotSwitchOn_Open");
                    case AltarState.Unavailable:
                        return Refuse(BaseMod.Linked ? "AW_CannotSwitchOn_AetherOff" : "AW_CannotSwitchOn_NoLink");
                    case AltarState.NotOpened:
                        return Refuse("AW_CannotSwitchOn_NotOpened");
                    case AltarState.Charging:
                    case AltarState.NothingChargingIt:
                        return Refuse("AW_CannotSwitchOn_NotFull");
                }
                if (GameComponent_Portal.Instance.Trip != null)
                {
                    return Refuse("AW_CannotSwitchOn_OtherOpen");
                }
                if (GameComponent_Portal.Instance.Opening)
                {
                    return Refuse("AW_CannotSwitchOn_Opening");
                }
                return true;
            }
        }

        public void Notify_NoDestination()
        {
            noDestination = true;
        }

        public void Notify_PortalOpened()
        {
            store.Empty();
            noDestination = false;
        }

        /// <summary>The stone is the Def's graphic; the layers that change are drawn over and
        /// around it.</summary>
        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);
            AltarLayers.Draw(this, drawLoc);
            if (Lit)
            {
                PortalShine.Draw(this, drawLoc);
            }
        }

        protected override void Tick()
        {
            base.Tick();
            if (Spawned && this.IsHashIntervalTick(MeditationInterval))
            {
                CountMeditation();
            }
        }

        /// <summary>Every psylinked pawn meditating nearby counts, however they came to it and
        /// whatever their focus types.</summary>
        private void CountMeditation()
        {
            CellRect rect = this.OccupiedRect();
            float radius = Numbers.meditationRadius;
            int meditating = 0;
            foreach (Pawn pawn in Map.mapPawns.AllPawnsSpawned)
            {
                if (pawn.HasPsylink && pawn.psychicEntropy.IsCurrentlyMeditating
                    && rect.ClosestCellTo(pawn.Position).DistanceTo(pawn.Position) <= radius)
                {
                    meditating++;
                }
            }
            if (meditating > 0)
            {
                AddCharge(meditating * Numbers.unitsPerMeditationTick * MeditationInterval, ChargeSource.Psycasters);
            }
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            // While still spawned, so that the jobs at this end can be stopped.
            if (GameComponent_Portal.Instance?.Trip?.altar == this)
            {
                GameComponent_Portal.Instance.CloseTrip();
            }
            Map map = Map;
            base.DeSpawn(mode);
            // After, so that the materials can lie where the altar stood.
            if (mode != DestroyMode.WillReplace)
            {
                upgrade.Cancel(map);
            }
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos())
            {
                yield return gizmo;
            }
            if (Faction == Faction.OfPlayer)
            {
                foreach (Gizmo gizmo in AltarChargeGizmos.For(this))
                {
                    yield return gizmo;
                }
                foreach (Gizmo gizmo in AltarUpgradeControls.Gizmos(this))
                {
                    yield return gizmo;
                }
            }
            PortalTrip trip = GameComponent_Portal.Instance?.Trip;
            if (trip == null || trip.altar != this || trip.portalBack == null)
            {
                yield break;
            }
            yield return new Command_Action
            {
                defaultLabel = "AW_ViewPortalBack".Translate(),
                defaultDesc = "AW_ViewPortalBackDesc".Translate(trip.TicksLeft.ToStringTicksToPeriod()),
                icon = ContentFinder<Texture2D>.Get("UI/Commands/ViewCave"),
                action = () => CameraJumper.TryJumpAndSelect(trip.portalBack)
            };
            if (Faction == Faction.OfPlayer)
            {
                yield return new Command_Action
                {
                    defaultLabel = "AW_ClosePortal".Translate(),
                    defaultDesc = "AW_ClosePortalDesc".Translate(),
                    icon = ContentFinder<Texture2D>.Get("UI/Designators/Cancel"),
                    action = () => ConfirmClose(trip)
                };
            }
        }

        /// <summary>Closing early asks first and names who is still away.</summary>
        private static void ConfirmClose(PortalTrip trip)
        {
            List<Pawn> away = trip.destination?.OwnPawns() ?? new List<Pawn>();
            string text = away.Count > 0
                ? "AW_ClosePortalConfirmAway".Translate(PortalDestination.Names(away))
                : "AW_ClosePortalConfirm".Translate();
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(text, () =>
            {
                // It may have closed by itself while the question stood.
                if (GameComponent_Portal.Instance?.Trip == trip)
                {
                    GameComponent_Portal.Instance.CloseTrip();
                }
            }, destructive: true));
        }

        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)
        {
            foreach (FloatMenuOption option in base.GetFloatMenuOptions(selPawn))
            {
                yield return option;
            }
            // Slaves count: they are colonists to the game.
            if (!selPawn.IsColonistPlayerControlled)
            {
                yield break;
            }
            foreach (FloatMenuOption option in ChargingOptions(selPawn))
            {
                yield return option;
            }
            AcceptanceReport report = CanSwitchOn;
            if (report.Accepted && !selPawn.CanReach(this, PathEndMode.Touch, Danger.Deadly))
            {
                report = "NoPath".Translate().Resolve();
            }
            if (!report.Accepted)
            {
                yield return new FloatMenuOption("AW_CannotSwitchOn".Translate(report.Reason), null);
                yield break;
            }
            yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption("AW_SwitchOn".Translate(), () =>
            {
                Job job = JobMaker.MakeJob(AethericWondersDefOf.AW_SwitchOnPortal, this);
                job.playerForced = true;
                selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            }), selPawn, this);
        }

        /// <summary>The orders to channel and to meditate. Whoever can do neither gets a disabled
        /// option that says why.</summary>
        private IEnumerable<FloatMenuOption> ChargingOptions(Pawn pawn)
        {
            if (!WantsWork)
            {
                yield break;
            }
            bool mage = BaseMod.Bridge.HasMana(pawn);
            bool psycaster = pawn.HasPsylink;
            if (!mage && !psycaster)
            {
                yield return Disabled("AW_CannotChannel",
                    ModsConfig.RoyaltyActive ? "AW_CannotChannel_NeitherRoyalty" : "AW_CannotChannel_Neither");
                yield break;
            }
            if (mage)
            {
                if (!JobDriver_ChannelMana.HasFullMana(pawn))
                {
                    yield return Disabled("AW_CannotChannel", "AW_CannotChannel_NotFullMana");
                }
                else if (!ChargingSpot.TryFind(pawn, this, Danger.Deadly, out IntVec3 spot))
                {
                    yield return Disabled("AW_CannotChannel", "NoPath");
                }
                else
                {
                    yield return Order("AW_Channel", pawn,
                        () => JobMaker.MakeJob(AethericWondersDefOf.AW_ChannelMana, this, spot));
                }
            }
            if (psycaster)
            {
                if (!MeditationUtility.CanMeditateNow(pawn))
                {
                    yield return Disabled("AW_CannotMeditate", "AW_CannotMeditate_NotNow");
                }
                else if (!ChargingSpot.TryFind(pawn, this, Danger.Deadly, out IntVec3 spot))
                {
                    yield return Disabled("AW_CannotMeditate", "NoPath");
                }
                else
                {
                    yield return Order("AW_Meditate", pawn, () =>
                    {
                        Job job = JobMaker.MakeJob(AethericWondersDefOf.AW_MeditateAtAltar, spot, null, this);
                        // Ordered, so it doesn't end when the pawn has had enough joy.
                        job.ignoreJoyTimeAssignment = true;
                        return job;
                    });
                }
            }
        }

        private static FloatMenuOption Disabled(string key, string reasonKey)
        {
            return new FloatMenuOption(key.Translate(reasonKey.Translate()), null);
        }

        private FloatMenuOption Order(string key, Pawn pawn, Func<Job> makeJob)
        {
            return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(key.Translate(), () =>
            {
                Job job = makeJob();
                job.playerForced = true;
                pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            }), pawn, this);
        }

        public override string GetInspectString()
        {
            List<string> lines = new List<string>();
            string own = base.GetInspectString();
            if (!own.NullOrEmpty())
            {
                lines.Add(own);
            }
            AddStateLines(lines);
            AltarUpgradeControls.AddStepLine(this, lines);
            AddNotWorkingLines(lines);
            return string.Join("\n", lines);
        }

        /// <summary>Makes the card work its odds out anew, for the tests.</summary>
        public void ForgetOdds() => odds.Forget();

        /// <summary>The state, the charge, and what goes with each. An ordered upgrade comes right
        /// after the first of these, so that it is in view without scrolling.</summary>
        private void AddStateLines(List<string> lines)
        {
            AltarState state = State;
            if (state == AltarState.NotOpened)
            {
                lines.Add("AW_AltarNotOpened".Translate(BarFraction.ToStringPercent("F0")));
                AltarUpgradeControls.AddOrderedLine(this, lines);
                lines.Add(ModsConfig.RoyaltyActive
                    ? "AW_AltarNeedsMagesOrPsycasters".Translate()
                    : "AW_AltarNeedsMages".Translate());
                return;
            }
            lines.Add(("AW_AltarState_" + state).Translate());
            AltarUpgradeControls.AddOrderedLine(this, lines);
            if (state == AltarState.Open)
            {
                string chances = odds.For(GameComponent_Portal.Instance.Trip);
                if (chances != null)
                {
                    lines.Add(chances);
                }
                return;
            }
            lines.Add(opened
                ? "AW_AltarCharge".Translate(BarFraction.ToStringPercent("F0"))
                : "AW_AltarNotOpened".Translate(BarFraction.ToStringPercent("F0")));
            if (state == AltarState.Charging)
            {
                int ticks = TicksToFull;
                if (ticks >= 0)
                {
                    lines.Add("AW_AltarTimeLeft".Translate(ticks.ToStringTicksToPeriod()));
                }
            }
            if (state == AltarState.Charging || state == AltarState.NothingChargingIt)
            {
                AddWaysToCharge(lines);
                return;
            }
            AcceptanceReport report = CanSwitchOn;
            if (!report.Accepted)
            {
                lines.Add("AW_CannotSwitchOn".Translate(report.Reason));
            }
            else if (noDestination)
            {
                lines.Add("AW_OpenFailed_NoDestination".Translate());
            }
        }

        /// <summary>Only the ways that work with the installed base mod.</summary>
        private static void AddWaysToCharge(List<string> lines)
        {
            bool mages = BaseMod.Bridge.Available(BridgeArea.Mana);
            if (mages)
            {
                lines.Add(ModsConfig.RoyaltyActive
                    ? "AW_ChargeWay_MagesOrPsycasters".Translate()
                    : "AW_ChargeWay_Mages".Translate());
            }
            else if (ModsConfig.RoyaltyActive)
            {
                lines.Add("AW_ChargeWay_Psycasters".Translate());
            }
            if (BaseMod.Bridge.Available(BridgeArea.Aether))
            {
                lines.Add("AW_ChargeWay_Pipes".Translate());
                lines.Add("AW_ChargeWay_Reservoir".Translate());
            }
        }

        /// <summary>Parts of the base mod that are lost by themselves (FR-029). With the whole link
        /// gone, the altar is unavailable and says why there.</summary>
        private static void AddNotWorkingLines(List<string> lines)
        {
            if (!BaseMod.Linked)
            {
                return;
            }
            if (!BaseMod.Bridge.Available(BridgeArea.Aether))
            {
                lines.Add("AW_AltarNotWorking_Aether".Translate());
            }
            if (!BaseMod.Bridge.Available(BridgeArea.Mana))
            {
                lines.Add("AW_AltarNotWorking_Mana".Translate());
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref opened, "opened");
            Scribe_Deep.Look(ref store, "store", this);
            Scribe_Deep.Look(ref upgrade, "upgrade", this);
            Scribe_Values.Look(ref magesMayCharge, "magesMayCharge", true);
            Scribe_Values.Look(ref manaToKeep, "manaToKeep", -1f);
            Scribe_Values.Look(ref noDestination, "noDestination");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                store ??= new AltarCharge(this);
                upgrade ??= new AltarUpgrade(this);
            }
        }

        private static AcceptanceReport Refuse(string key)
        {
            return key.Translate().Resolve();
        }
    }
}
