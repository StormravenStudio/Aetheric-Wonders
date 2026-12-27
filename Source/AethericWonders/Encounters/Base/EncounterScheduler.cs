using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace AethericWonders
{
    /// <summary>An encounter that has started.</summary>
    public class EncounterStart
    {
        public EncounterDef def;
        public EncounterEnd end;
        public int tick;
        public LookTargets arrived;
    }

    /// <summary>Decides when encounters happen (specs/001-aether-portal/contracts/encounter-def.md).
    /// Knows nothing of what any of them does: that is the workers'. An error in one is logged once
    /// and that encounter is skipped until the next load.</summary>
    public static class EncounterScheduler
    {
        private const float RollsPerDay = 24f;

        private static readonly HashSet<EncounterDef> Broken = new HashSet<EncounterDef>();

        private static List<EncounterDef> Defs => DefDatabase<EncounterDef>.AllDefsListForReading;

        /// <summary>Whether the game's own ticking brings encounters. Only the tests switch it
        /// off; <see cref="HourlyCheck"/> and <see cref="Force"/> work either way.</summary>
        public static bool RunsByItself = true;

        /// <summary>A game has been started or loaded.</summary>
        public static void Reset() => Broken.Clear();

        /// <summary>The upgrade step the clock goes by for this trip, read afresh at every
        /// roll.</summary>
        public static int StepFor(PortalTrip trip) => trip?.altar?.UpgradeStep ?? 0;

        /// <summary>The chance that one hourly roll succeeds.</summary>
        public static float ChancePerRoll(EncounterDef def, float ageDays, int step)
        {
            float days = def.averageDaysByAge?.Evaluate(ageDays) ?? 0f;
            if (days <= 0f)
            {
                return 0f;
            }
            return Math.Min(1f, Math.Max(0f, def.UpgradeFactor(step) / (RollsPerDay * days)));
        }

        /// <summary>The hourly check at the tick <paramref name="now"/>. At most one encounter
        /// starts, and none within an hour of the last one.</summary>
        public static EncounterStart HourlyCheck(PortalTrip trip, int now)
        {
            if (trip == null || trip.closing || now - trip.lastEncounterTick < GenDate.TicksPerHour)
            {
                return null;
            }
            float ageDays = (now - trip.openedTick) / (float)GenDate.TicksPerDay;
            int step = StepFor(trip);
            // In random order, so that none always has the first go at the hour.
            foreach (EncounterDef def in Defs.InRandomOrder().ToList())
            {
                if (!Roll(def, trip, ageDays, step, out EncounterContext context))
                {
                    continue;
                }
                EncounterStart start = Start(def, context, now);
                if (start != null)
                {
                    return start;
                }
            }
            return null;
        }

        /// <summary>One roll: whether the encounter would start, without starting it.</summary>
        public static bool Roll(EncounterDef def, PortalTrip trip, float ageDays, int step, out EncounterContext context)
        {
            context = null;
            if (trip == null || Broken.Contains(def) || !AethericWondersMod.Settings.IsEncounterOn(def))
            {
                return false;
            }
            try
            {
                if (!Rand.Chance(ChancePerRoll(def, ageDays, step)) || !TryPickEnd(def, trip, out EncounterEnd end))
                {
                    return false;
                }
                context = EncounterContext.For(trip, end, step);
                return context != null && def.Worker.CanHappen(context);
            }
            catch (Exception ex)
            {
                Break(def, ex);
                return false;
            }
        }

        /// <summary>Starts one now, whatever the odds, the options and the hour between
        /// encounters say, if its worker allows it. Null if nothing happened. For dev mode and the
        /// tests.</summary>
        public static EncounterStart Force(EncounterDef def, EncounterEnd end)
        {
            PortalTrip trip = GameComponent_Portal.Instance?.Trip;
            if (def == null || trip == null || Broken.Contains(def))
            {
                return null;
            }
            EncounterContext context;
            try
            {
                context = EncounterContext.For(trip, end, StepFor(trip));
                if (context == null || !def.Worker.CanHappen(context))
                {
                    return null;
                }
            }
            catch (Exception ex)
            {
                Break(def, ex);
                return null;
            }
            return Start(def, context, Find.TickManager.TicksGame);
        }

        /// <summary>Tells every encounter that the portal is closing, switched off or not: something
        /// of it may still be about.</summary>
        public static void PortalClosing(PortalTrip trip)
        {
            foreach (EncounterDef def in Defs)
            {
                try
                {
                    def.Worker.PortalClosing(trip);
                }
                catch (Exception ex)
                {
                    Break(def, ex);
                }
            }
        }

        private static EncounterStart Start(EncounterDef def, EncounterContext context, int now)
        {
            try
            {
                if (!def.Worker.TryStart(context, out LookTargets arrived))
                {
                    return null;
                }
                context.trip.lastEncounterTick = now;
                Find.LetterStack.ReceiveLetter(def.letterLabel.CapitalizeFirst(), def.letterText, def.letterDef, arrived);
                return new EncounterStart { def = def, end = context.end, tick = now, arrived = arrived };
            }
            catch (Exception ex)
            {
                Break(def, ex);
                return null;
            }
        }

        /// <summary>The far side counts only while one of the colony's people is there. With both
        /// ends possible, each is as likely.</summary>
        private static bool TryPickEnd(EncounterDef def, PortalTrip trip, out EncounterEnd end)
        {
            end = EncounterEnd.Home;
            if (def.ends == EncounterEnds.Home)
            {
                return true;
            }
            bool away = trip.destination != null && trip.destination.OwnPawns().Any(p => p.RaceProps.Humanlike);
            if (def.ends == EncounterEnds.Away)
            {
                end = EncounterEnd.Away;
                return away;
            }
            if (away && Rand.Bool)
            {
                end = EncounterEnd.Away;
            }
            return true;
        }

        private static void Break(EncounterDef def, Exception ex)
        {
            Broken.Add(def);
            LogOnce.Error("encounter:" + def.defName, $"The encounter {def.defName} failed. "
                + $"It is skipped until the next load: {ex}");
        }
    }
}
