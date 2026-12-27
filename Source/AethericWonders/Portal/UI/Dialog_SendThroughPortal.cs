using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace AethericWonders
{
    /// <summary>The game's "enter portal" window, listing only who can travel
    /// (see <see cref="TravellerRules"/>). The group job and hauling behind it are the game's.</summary>
    public class Dialog_SendThroughPortal : Window
    {
        private enum Tab
        {
            Pawns,
            Items
        }

        private static readonly Vector2 ButtonSize = new Vector2(160f, 40f);

        private readonly Building_PortalEnd portal;
        private readonly List<TabRecord> tabs = new List<TabRecord>();
        private TransferableOneWayWidget pawnsWidget;
        private TransferableOneWayWidget itemsWidget;
        private Tab tab;

        public Dialog_SendThroughPortal(Building_PortalEnd portal)
        {
            this.portal = portal;
            forcePause = true;
            absorbInputAroundWindow = true;
        }

        /// <summary>Everyone and everything that can be chosen, filled by <see cref="Recalculate"/>.</summary>
        public List<TransferableOneWay> Transferables { get; private set; }

        public override Vector2 InitialSize => new Vector2(1024f, UI.screenHeight);

        protected override float Margin => 0f;

        public override void PostOpen()
        {
            base.PostOpen();
            Recalculate();
        }

        public override void DoWindowContents(Rect inRect)
        {
            using (new TextBlock(GameFont.Medium, TextAnchor.MiddleCenter))
            {
                Widgets.Label(new Rect(0f, 0f, inRect.width, 35f), portal.EnterString);
            }
            tabs.Clear();
            tabs.Add(new TabRecord("PawnsTab".Translate(), () => tab = Tab.Pawns, tab == Tab.Pawns));
            tabs.Add(new TabRecord("ItemsTab".Translate(), () => tab = Tab.Items, tab == Tab.Items));
            inRect.yMin += 67f;
            Widgets.DrawMenuSection(inRect);
            TabDrawer.DrawTabs(inRect, tabs);
            inRect = inRect.ContractedBy(17f);
            Widgets.BeginGroup(inRect);
            Rect area = inRect.AtZero();
            DoBottomButtons(area);
            area.yMax -= 76f;
            (tab == Tab.Pawns ? pawnsWidget : itemsWidget).OnGUI(area, out _);
            Widgets.EndGroup();
        }

        public override void OnAcceptKeyPressed()
        {
            AcceptAndClose();
        }

        /// <summary>Builds the lists afresh, keeping what is already on its way.</summary>
        public void Recalculate()
        {
            Transferables = new List<TransferableOneWay>();
            if (portal.LoadInProgress)
            {
                Transferables.AddRange(portal.leftToLoad);
            }
            Map map = portal.Map;
            // Everyone in a mental state too: our rules leave them out, all but crying babies.
            foreach (Pawn pawn in CaravanFormingUtility.AllSendablePawns(map, allowEvenIfDowned: true,
                allowEvenIfInMentalState: true))
            {
                if (TravellerRules.CanTravel(pawn).Accepted)
                {
                    Add(pawn);
                }
            }
            // The far side has no home area, and its things are still the player's to take.
            bool farSide = portal is Building_PortalBack;
            foreach (Thing thing in CaravanFormingUtility.AllReachableColonyItems(map, farSide, farSide))
            {
                Add(thing);
            }
            foreach (Thing thing in EnterPortalUtility.ThingsBeingHauledTo(portal))
            {
                Add(thing);
            }
            pawnsWidget = MakeWidget(null);
            CaravanUIUtility.AddPawnsSections(pawnsWidget, Transferables);
            itemsWidget = MakeWidget(Transferables.Where(t => t.ThingDef.category != ThingCategory.Pawn));
        }

        /// <summary>Sends what has been chosen, as the accept button does.</summary>
        public bool TryAccept()
        {
            List<Pawn> pawns = TransferableUtility.GetPawnsFromTransferables(Transferables);
            portal.leftToLoad = new List<TransferableOneWay>();
            portal.notifiedCantLoadMore = false;
            foreach (TransferableOneWay transferable in Transferables)
            {
                portal.AddToTheToLoadList(transferable, transferable.CountToTransfer);
            }
            // Coming home marks a pack for unloading, and the group job unloads it before entering.
            // Someone sent through again takes what they carry, as with the right-click option.
            foreach (Pawn pawn in pawns)
            {
                if (pawn.inventory != null)
                {
                    pawn.inventory.UnloadEverything = false;
                }
            }
            EnterPortalUtility.MakeLordsAsAppropriate(pawns, portal);
            return true;
        }

        private TransferableOneWayWidget MakeWidget(IEnumerable<TransferableOneWay> transferables)
        {
            return new TransferableOneWayWidget(transferables, null, null,
                "TransferMapPortalColonyThingCountTip".Translate(), drawMass: true,
                IgnorePawnsInventoryMode.IgnoreIfAssignedToUnload, includePawnsMassInMassUsage: true,
                () => float.MaxValue, 0f, ignoreSpawnedCorpseGearAndInventoryMass: false, portal.Map.Tile,
                drawMarketValue: false, drawEquippedWeapon: transferables == null);
        }

        private void Add(Thing thing)
        {
            if (portal.LoadInProgress && portal.leftToLoad.Any(t => t.things.Contains(thing)))
            {
                return;
            }
            TransferableOneWay transferable = TransferableUtility.TransferableMatching(thing, Transferables, TransferAsOneMode.PodsOrCaravanPacking);
            if (transferable == null)
            {
                transferable = new TransferableOneWay();
                Transferables.Add(transferable);
            }
            if (!transferable.things.Contains(thing))
            {
                transferable.things.Add(thing);
            }
        }

        private void DoBottomButtons(Rect rect)
        {
            float y = rect.height - 55f - 17f;
            if (Widgets.ButtonText(new Rect(0f, y, ButtonSize.x, ButtonSize.y), "CancelButton".Translate()))
            {
                Close();
            }
            if (Widgets.ButtonText(new Rect((rect.width - ButtonSize.x) / 2f, y, ButtonSize.x, ButtonSize.y), "ResetButton".Translate()))
            {
                SoundDefOf.Tick_Low.PlayOneShotOnCamera();
                Recalculate();
            }
            if (Widgets.ButtonText(new Rect(rect.width - ButtonSize.x, y, ButtonSize.x, ButtonSize.y), "AcceptButton".Translate()))
            {
                AcceptAndClose();
            }
        }

        private void AcceptAndClose()
        {
            // The portal may have closed while the window was open.
            if (portal.IsEnterable(out string reason))
            {
                TryAccept();
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
                Close(doCloseSound: false);
            }
            else
            {
                Messages.Message(reason, MessageTypeDefOf.RejectInput, historical: false);
                Close();
            }
        }
    }
}
