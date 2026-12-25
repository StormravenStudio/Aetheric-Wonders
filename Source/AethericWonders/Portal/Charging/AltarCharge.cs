using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace AethericWonders
{
    /// <summary>Where aether that reaches the altar comes from.</summary>
    public enum ChargeSource
    {
        Mages,
        Psycasters,
        Pipes
    }

    /// <summary>
    /// The one place that adds to the altar (specs/001-aether-portal/data-model.md, Portal
    /// altar): the progress of the first opening, then the charge of each trip, and what came in
    /// hour by hour over the last day.
    /// </summary>
    public class AltarCharge : IExposable
    {
        private const int HoursKept = 24;

        /// <summary>Less than this short of a full bar is full: many small amounts don't add up
        /// exactly.</summary>
        private const float Rounding = 0.01f;

        private Building_PortalAltar altar;

        private float openingProgress;
        private float charge;

        /// <summary>When something last added.</summary>
        private int lastIncomeTick = -GenDate.TicksPerDay;

        /// <summary>When the first of what is being added now came in, or -1.</summary>
        private int incomeStartTick = -1;

        /// <summary>Units per hour of the day, as a ring.</summary>
        private List<float> hourly = EmptyDay();

        /// <summary>The hour that was last written to.</summary>
        private int lastHour;

        public AltarCharge(Building_PortalAltar altar)
        {
            this.altar = altar;
        }

        /// <summary>Units for the first opening. The cooldown option leaves it alone.</summary>
        public float OpeningUnits => altar.Numbers.firstOpeningUnits;

        public float FullCharge => altar.Numbers.fullChargeUnits
            * AethericWondersMod.Settings.cooldownDays / AethericWondersSettings.DefaultCooldownDays;

        public float OpeningProgress
        {
            get => Mathf.Min(openingProgress, OpeningUnits);
            set => openingProgress = Mathf.Clamp(value, 0f, OpeningUnits);
        }

        /// <summary>Never more than a full charge, also after the cooldown option was lowered.</summary>
        public float Charge
        {
            get => Mathf.Min(charge, FullCharge);
            set => charge = Mathf.Clamp(value, 0f, FullCharge);
        }

        public bool Full => charge >= FullCharge - Rounding;

        public bool CameInWithinTheHour => Find.TickManager.TicksGame - lastIncomeTick <= GenDate.TicksPerHour;

        /// <summary>Units per tick over the last day, or since it began to come in if that is
        /// shorter. 0 if nothing came.</summary>
        public float RecentUnitsPerTick
        {
            get
            {
                if (incomeStartTick < 0)
                {
                    return 0f;
                }
                Roll();
                int span = Mathf.Clamp(Find.TickManager.TicksGame - incomeStartTick,
                    GenDate.TicksPerHour, GenDate.TicksPerDay);
                return hourly.Sum() / span;
            }
        }

        /// <summary>Takes what fits into the bar being filled and says how much of what was
        /// offered that used. For pipes the two differ by the pipe charge option: what comes back is
        /// pipe units, and the altar gains them scaled. The altar tears open here when the first
        /// opening is complete.</summary>
        public float Add(float units, ChargeSource source)
        {
            AltarState state = altar.State;
            bool takes = state == AltarState.NotOpened || state == AltarState.Charging
                || state == AltarState.NothingChargingIt;
            // The first opening is work by mages and psycasters; pipes don't help with it.
            if (!takes || units <= 0f || (!altar.Opened && source == ChargeSource.Pipes))
            {
                return 0f;
            }
            float room = altar.Opened ? FullCharge - charge : OpeningUnits - openingProgress;
            float factor = source == ChargeSource.Pipes ? AethericWondersMod.Settings.PipeChargeFactor : 1f;
            float offered = units * factor;
            float gain = Mathf.Clamp(offered, 0f, Mathf.Max(room, 0f));
            if (gain <= 0f)
            {
                return 0f;
            }
            // Only what is needed to fill the altar is drawn.
            float used = gain < offered ? gain / factor : units;
            Record(gain);
            if (altar.Opened)
            {
                charge += gain;
                if (Full)
                {
                    charge = FullCharge;
                }
                return used;
            }
            openingProgress += gain;
            if (openingProgress >= OpeningUnits - Rounding)
            {
                TearOpen();
            }
            return used;
        }

        /// <summary>The end of the first opening. It also fills the first charge
        /// (research.md, R6).</summary>
        public void TearOpen()
        {
            if (altar.Opened)
            {
                return;
            }
            openingProgress = OpeningUnits;
            altar.Opened = true;
            charge = FullCharge;
            Find.LetterStack.ReceiveLetter("AW_TornOpenLabel".Translate(), "AW_TornOpenText".Translate(),
                LetterDefOf.PositiveEvent, altar.Spawned ? new LookTargets(altar) : LookTargets.Invalid);
        }

        /// <summary>A trip has begun: the charge is used up, and the counting starts again.</summary>
        public void Empty()
        {
            charge = 0f;
            lastIncomeTick = -GenDate.TicksPerDay;
            incomeStartTick = -1;
            hourly = EmptyDay();
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref openingProgress, "openingProgress");
            Scribe_Values.Look(ref charge, "charge");
            Scribe_Values.Look(ref lastIncomeTick, "lastIncomeTick", -GenDate.TicksPerDay);
            Scribe_Values.Look(ref incomeStartTick, "incomeStartTick", -1);
            Scribe_Values.Look(ref lastHour, "lastHour");
            Scribe_Collections.Look(ref hourly, "hourly", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && (hourly == null || hourly.Count != HoursKept))
            {
                hourly = EmptyDay();
            }
        }

        private void Record(float units)
        {
            Roll();
            int now = Find.TickManager.TicksGame;
            // After a day with nothing, it begins again.
            if (incomeStartTick < 0 || now - lastIncomeTick >= GenDate.TicksPerDay)
            {
                incomeStartTick = now;
            }
            lastIncomeTick = now;
            hourly[lastHour % HoursKept] += units;
        }

        /// <summary>Clears the hours that have gone by since the last one written.</summary>
        private void Roll()
        {
            int hour = Find.TickManager.TicksGame / GenDate.TicksPerHour;
            for (int h = Mathf.Max(lastHour + 1, hour - HoursKept + 1); h <= hour; h++)
            {
                hourly[h % HoursKept] = 0f;
            }
            lastHour = hour;
        }

        private static List<float> EmptyDay() => Enumerable.Repeat(0f, HoursKept).ToList();
    }
}
