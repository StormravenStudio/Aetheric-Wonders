using System;
using System.Collections.Generic;
using LudeonTK;
using RimWorld;
using Verse;

namespace AethericWonders
{
    /// <summary>Dev mode shortcuts for trying the portal without building up to it.</summary>
    internal static class DebugActions_Portal
    {
        private const string Category = "Aetheric Wonders";

        private static readonly float[] DaysLeftChoices = { 0.05f, 0.25f, 0.5f, 1f, 3f };

        [DebugAction(Category, "Portal: finish the opening", actionType = DebugActionType.ToolMap,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void FinishOpening()
        {
            WithAltarUnderMouse(altar => altar.Opened = true);
        }

        [DebugAction(Category, "Portal: fill the charge", actionType = DebugActionType.ToolMap,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void FillCharge()
        {
            WithAltarUnderMouse(altar => altar.Charge = altar.FullCharge);
        }

        [DebugAction(Category, "Portal: open", actionType = DebugActionType.ToolMap,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void Open()
        {
            WithAltarUnderMouse(altar =>
            {
                altar.Opened = true;
                altar.Charge = altar.FullCharge;
                AcceptanceReport report = altar.CanSwitchOn;
                if (!report.Accepted)
                {
                    Messages.Message(report.Reason, MessageTypeDefOf.RejectInput, historical: false);
                    return;
                }
                GameComponent_Portal.Instance.StartOpening(altar);
            });
        }

        [DebugAction(Category, "Portal: set the time left", allowedGameStates = AllowedGameStates.Playing)]
        private static void SetTimeLeft()
        {
            PortalTrip trip = GameComponent_Portal.Instance?.Trip;
            if (trip == null)
            {
                Messages.Message("No aether portal is open.", MessageTypeDefOf.RejectInput, historical: false);
                return;
            }
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            foreach (float days in DaysLeftChoices)
            {
                int ticks = (int)(days * GenDate.TicksPerDay);
                options.Add(new FloatMenuOption($"{days} days",
                    () => trip.closesTick = Find.TickManager.TicksGame + ticks));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        [DebugAction(Category, "Portal: close", allowedGameStates = AllowedGameStates.Playing)]
        private static void Close()
        {
            if (GameComponent_Portal.Instance?.Trip == null)
            {
                Messages.Message("No aether portal is open.", MessageTypeDefOf.RejectInput, historical: false);
                return;
            }
            GameComponent_Portal.Instance.CloseTrip();
        }

        private static void WithAltarUnderMouse(Action<Building_PortalAltar> action)
        {
            foreach (Thing thing in UI.MouseCell().GetThingList(Find.CurrentMap))
            {
                if (thing is Building_PortalAltar altar)
                {
                    action(altar);
                    return;
                }
            }
            Messages.Message("Click on a portal altar.", MessageTypeDefOf.RejectInput, historical: false);
        }
    }
}
