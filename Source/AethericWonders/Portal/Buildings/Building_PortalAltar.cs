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
    public class Building_PortalAltar : Building_PortalEnd
    {
        private bool opened;
        private float charge;

        /// <summary>When something last added to the charge.</summary>
        private int lastIncomeTick = -GenDate.TicksPerDay;

        /// <summary>The last attempt to open found nowhere to go.</summary>
        private bool noDestination;

        public PortalAltarExtension Numbers => def.GetModExtension<PortalAltarExtension>() ?? new PortalAltarExtension();

        /// <summary>The portal has torn open for the first time.</summary>
        public bool Opened
        {
            get => opened;
            set => opened = value;
        }

        /// <summary>Units of aether held, never more than a full charge.</summary>
        public float Charge
        {
            get => Mathf.Min(charge, FullCharge);
            set => charge = Mathf.Clamp(value, 0f, FullCharge);
        }

        /// <summary>Follows the cooldown option.</summary>
        public float FullCharge => Numbers.fullChargeUnits
            * AethericWondersMod.Settings.cooldownDays / AethericWondersSettings.DefaultCooldownDays;

        public bool Full => charge >= FullCharge;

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
                return Find.TickManager.TicksGame - lastIncomeTick <= GenDate.TicksPerHour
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
            charge = 0f;
            noDestination = false;
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            // While still spawned, so that the jobs at this end can be stopped.
            if (GameComponent_Portal.Instance?.Trip?.altar == this)
            {
                GameComponent_Portal.Instance.CloseTrip();
            }
            base.DeSpawn(mode);
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos())
            {
                yield return gizmo;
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

        public override string GetInspectString()
        {
            List<string> lines = new List<string>();
            string own = base.GetInspectString();
            if (!own.NullOrEmpty())
            {
                lines.Add(own);
            }
            if (State != AltarState.Open)
            {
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
            return string.Join("\n", lines);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref opened, "opened");
            Scribe_Values.Look(ref charge, "charge");
            Scribe_Values.Look(ref lastIncomeTick, "lastIncomeTick", -GenDate.TicksPerDay);
            Scribe_Values.Look(ref noDestination, "noDestination");
        }

        private static AcceptanceReport Refuse(string key)
        {
            return key.Translate().Resolve();
        }
    }
}
