using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>Facts about right-click orders at the portal, for finding out why a creature that
    /// can be drafted gets none somewhere (T074). The log lines start with "[AW-diag]".</summary>
    [PickleSteps]
    public class DiagnosisSteps
    {
        private const string Prefix = "[AW-diag] ";

        private static bool patchesLogged;

        /// <summary>A colony creature with all its training, and no stand-in for anything that
        /// lets it be drafted: that has to come from the mods in the game.</summary>
        [Given("a trained creature {string} of kind {string} stands at \\({int}, {int}\\)")]
        public Task TrainedCreature(PickleContext ctx, string name, string kindName, int x, int z)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                PawnKindDef kind = FindKind(ctx, kindName);
                float age = kind.race.race.lifeStageAges.Last().minAge + 1f;
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction.OfPlayer,
                    forceGenerateNewPawn: true, fixedBiologicalAge: age, fixedChronologicalAge: age));
                pawn.Name = pawn.RaceProps.Humanlike ? new NameTriple(name, name, "Test") : (Name)new NameSingle(name);
                TestPawns.FillNeeds(pawn);
                GenSpawn.Spawn(pawn, new IntVec3(x, 0, z), state.Home(ctx));
                state.Pawns[name] = pawn.thingIDNumber;
                if (pawn.training == null)
                {
                    Diag($"{name} is a {kind.defName} and can't be trained");
                }
                else
                {
                    Train(pawn);
                    Diag($"{name} is a {kind.defName}, trained in: " + string.Join(", ",
                        DefDatabase<TrainableDef>.AllDefsListForReading.Where(t => pawn.training.HasLearned(t))
                            .Select(t => t.defName)));
                }
                LogCreature(name, pawn, "when spawned");
            });
        }

        /// <summary>The kind with that defName, or else the first whose label or race label is
        /// that text.</summary>
        private static PawnKindDef FindKind(PickleContext ctx, string text)
        {
            PawnKindDef named = DefDatabase<PawnKindDef>.GetNamedSilentFail(text);
            if (named != null)
            {
                return named;
            }
            List<PawnKindDef> all = DefDatabase<PawnKindDef>.AllDefsListForReading;
            List<PawnKindDef> matches = all.Where(k => string.Equals(k.label, text, StringComparison.OrdinalIgnoreCase)
                || string.Equals(k.race?.label, text, StringComparison.OrdinalIgnoreCase)).ToList();
            if (matches.Count == 0)
            {
                string word = text.Split(' ').Last();
                string near = string.Join("; ", all
                    .Where(k => k.defName.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0
                        || (k.label ?? string.Empty).IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)
                    .Select(k => $"{k.defName} \"{k.label}\""));
                Diag($"no kind \"{text}\"; kinds with \"{word}\": {near}");
                ctx.Require(false, $"there is no PawnKindDef \"{text}\", by defName or label; is its mod active? "
                    + $"Kinds with \"{word}\": {(near.Length == 0 ? "none" : near)}");
            }
            if (matches.Count > 1)
            {
                Diag($"\"{text}\" is several kinds, the first is taken: "
                    + string.Join(", ", matches.Select(k => k.defName)));
            }
            return matches[0];
        }

        /// <summary>What may decide whether a creature is given orders.</summary>
        private static void LogCreature(string name, Pawn pawn, string moment)
        {
            Lord lord = pawn.GetLord();
            Diag($"{name} {moment}: kind {pawn.kindDef.defName}, race {pawn.def.defName}, "
                + $"thingClass {pawn.def.thingClass.FullName}, intelligence {pawn.RaceProps.intelligence}, "
                + $"comps [{string.Join(", ", pawn.AllComps.Select(c => c.GetType().FullName))}], "
                + $"hediffs [{string.Join(", ", pawn.health.hediffSet.hediffs.Select(h => h.def.defName))}], "
                + $"CanTakeOrder {pawn.CanTakeOrder}, IsColonistPlayerControlled {pawn.IsColonistPlayerControlled}, "
                + $"drafter {(pawn.drafter == null ? "null" : "present")}, "
                + $"flight tracker {(pawn.flight == null ? "null" : "present")}, Flying {pawn.Flying}, "
                + $"lord {(lord == null ? "none" : lord.LordJob?.GetType().FullName)}, "
                + $"Manipulation {pawn.health.capacities.GetLevel(PawnCapacityDefOf.Manipulation)}, "
                + $"Moving {pawn.health.capacities.GetLevel(PawnCapacityDefOf.Moving)}");
        }

        [When("{string} is drafted as the player would")]
        public Task DraftByButton(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                foreach (Pawn pawn in TestState.Of(ctx).PawnList(ctx, names))
                {
                    if (pawn.Drafted)
                    {
                        continue;
                    }
                    Current.Game.CurrentMap = pawn.Map;
                    Find.Selector.ClearSelection();
                    Find.Selector.Select(pawn, playSound: false);
                    List<Gizmo> gizmos = pawn.GetGizmos().ToList();
                    Command button = gizmos.OfType<Command>().FirstOrDefault(c => (c is Command_Toggle || c is Command_Action)
                        && (c.hotKey == KeyBindingDefOf.Command_ColonistDraft
                            || c.defaultLabel == "CommandDraftLabel".Translate().Resolve()));
                    ctx.Assert(button != null && !button.Disabled, $"{pawn.LabelShort} has no Draft button to press. "
                        + "Its gizmos: " + string.Join(", ", gizmos.Select(g => g is Command c
                            ? c.defaultLabel + (c.Disabled ? " (disabled)" : string.Empty)
                            : g.GetType().Name)));
                    if (button is Command_Toggle toggle)
                    {
                        toggle.toggleAction();
                    }
                    else
                    {
                        ((Command_Action)button).action();
                    }
                    ctx.Assert(pawn.Drafted, pawn.LabelShort + " is not drafted after pressing its Draft button");
                }
            });
        }

        [When("I log what a right-click offers {string} on the altar")]
        public Task LogAltar(PickleContext ctx, string name)
        {
            return OnMain(() => LogRightClicks(ctx, name, TestState.Of(ctx).Altar(ctx)));
        }

        [When("I log what a right-click offers {string} on the portal back")]
        public Task LogPortalBack(PickleContext ctx, string name)
        {
            return OnMain(() => LogRightClicks(ctx, name, TestState.Of(ctx).PortalBack(ctx)));
        }

        [When("{string} is placed standing on the portal back")]
        public Task PlaceOnPortalBack(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                Building_PortalBack portalBack = TestState.Of(ctx).PortalBack(ctx);
                List<IntVec3> cells = portalBack.OccupiedRect().Cells.ToList();
                int next = 0;
                foreach (Pawn pawn in TestState.Of(ctx).PawnList(ctx, names))
                {
                    if (pawn.Spawned)
                    {
                        pawn.DeSpawn();
                    }
                    GenSpawn.Spawn(pawn, cells[next++ % cells.Count], portalBack.Map);
                }
            });
        }

        [Then("the middle of the portal back offers {string} its enter option")]
        public Task MiddleOffers(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                Building_PortalBack portalBack = TestState.Of(ctx).PortalBack(ctx);
                Current.Game.CurrentMap = portalBack.Map;
                List<FloatMenuOption> options = FloatMenuMakerMap.GetOptions(TestState.Of(ctx).PawnList(ctx, names),
                    portalBack.Position.ToVector3Shifted(), out _);
                ctx.Assert(options.Any(o => !o.Disabled
                        && o.Label.StartsWith(portalBack.EnterString, StringComparison.Ordinal)),
                    "no option to enter: " + Describe(options));
            });
        }

        private static PickleContext clickOwner;
        private static string clickFacts;
        private static bool clickPatchesLogged;
        private static bool fileBegun;

        [When("I really right-click the middle of the portal back with {string} selected", TimeoutSeconds = 60)]
        public Task ClickMiddle(PickleContext ctx, string name)
        {
            return RealRightClick(ctx, name, "middle of the portal back",
                () => TestState.Of(ctx).PortalBack(ctx), b => b.TrueCenter());
        }

        [When("I really right-click the drawn rim of the portal back with {string} selected", TimeoutSeconds = 60)]
        public Task ClickRim(PickleContext ctx, string name)
        {
            return RealRightClick(ctx, name, "drawn rim of the portal back",
                () => TestState.Of(ctx).PortalBack(ctx), DrawnRim);
        }

        [When("I really right-click the middle of the portal altar with {string} selected", TimeoutSeconds = 60)]
        public Task ClickAltar(PickleContext ctx, string name)
        {
            return RealRightClick(ctx, name, "middle of the portal altar",
                () => TestState.Of(ctx).Altar(ctx), b => b.TrueCenter());
        }

        [Then("a right-click menu is open that offers {string} its way back")]
        public Task MenuOffersWayBack(PickleContext ctx, string name)
        {
            return OnMain(() => RequireMenu(ctx, name, TestState.Of(ctx).PortalBack(ctx).EnterString));
        }

        [Then("a right-click menu is open that offers {string} the altar's enter option")]
        public Task MenuOffersEnter(PickleContext ctx, string name)
        {
            return OnMain(() => RequireMenu(ctx, name, TestState.Of(ctx).Altar(ctx).EnterString));
        }

        [When("{string} is left undrafted")]
        public Task LeaveUndrafted(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                if (pawn.drafter != null && pawn.Drafted)
                {
                    pawn.drafter.Drafted = false;
                }
                ctx.Assert(!pawn.Drafted, name + " is still drafted");
                Diag(name + " is not drafted");
            });
        }

        private static Vector3 DrawnRim(Thing building)
        {
            return building.DrawPos + new Vector3(building.def.graphicData.drawSize.x / 2f - 0.2f, 0f, 0f);
        }

        private static void RequireMenu(PickleContext ctx, string name, string enterString)
        {
            List<string> labels = Find.WindowStack.Windows.OfType<FloatMenu>()
                .SelectMany(MenuOptions)
                .Where(o => !o.Disabled)
                .Select(o => o.Label)
                .ToList();
            // Judged: no menu may stay open into the next scenario's load, where drawing it
            // reads a map that is going away.
            foreach (FloatMenu menu in Find.WindowStack.Windows.OfType<FloatMenu>().ToList())
            {
                Find.WindowStack.TryRemove(menu, false);
            }
            ctx.Assert(labels.Any(l => l.StartsWith(enterString, StringComparison.Ordinal)),
                $"no open right-click menu offers {name} \"{enterString}\". Open now: "
                + $"{(labels.Count == 0 ? "no menu" : string.Join("; ", labels))}. The click: "
                + (clickOwner == ctx ? clickFacts : "none made in this scenario"));
        }

        private static List<FloatMenuOption> MenuOptions(FloatMenu menu)
        {
            return Traverse.Create(menu).Field("options").GetValue<List<FloatMenuOption>>();
        }

        /// <summary>A right button press and release at a spot on the map, delivered to the game's
        /// own UI pass, so that every patch on the click path sees it (see ClickProbe).</summary>
        private static async Task RealRightClick(PickleContext ctx, string name, string what,
            Func<Thing> building, Func<Thing, Vector3> place)
        {
            var spot = default(Vector3);
            await OnMain(() =>
            {
                LogClickPatches();
                Thing thing = building();
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                ctx.Require(pawn.Map == thing.Map, name + " is not on the map of what is to be clicked");
                spot = place(thing);
                CloseBaseModWindows();
                CameraJumper.TryHideWorld();
                Current.Game.CurrentMap = thing.Map;
                Find.CameraDriver.SetRootPosAndSize(spot, 14f);
                foreach (FloatMenu menu in Find.WindowStack.Windows.OfType<FloatMenu>().ToList())
                {
                    Find.WindowStack.TryRemove(menu, false);
                }
                Find.Selector.ClearSelection();
                Find.Selector.Select(pawn, playSound: false);
            });
            await ctx.WaitFrames(20);
            // Only now, with the camera in place, is it known where on screen the spot is.
            await OnMain(() => CloseWindowsInTheWay(spot));
            await ctx.WaitFrames(20);
            // First a trace, not judged: the event put in for the whole UI pass, to see where on
            // the way to the selector it gets used.
            try
            {
                await OnMain(() =>
                {
                    Diag($"---- {name}, {what}: trace of a whole UI pass (not judged)");
                    ClickProbe.Install(spot, trace: true);
                });
                await PressAndRelease(ctx);
            }
            finally
            {
                await OnMain(() => { ClickProbe.Remove(); });
            }
            await OnMain(() =>
            {
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                foreach (FloatMenu menu in Find.WindowStack.Windows.OfType<FloatMenu>().ToList())
                {
                    Find.WindowStack.TryRemove(menu, false);
                }
                Find.Selector.ClearSelection();
                Find.Selector.Select(pawn, playSound: false);
                CloseWindowsInTheWay(spot);
            });
            await ctx.WaitFrames(20);
            try
            {
                await OnMain(() =>
                {
                    Diag($"---- {name}, {what}: the click, put in just before Selector.SelectorOnGUI");
                    Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                    LogCreature(name, pawn, "at the click");
                    ClickProbe.Install(spot, trace: false);
                    Vector2 ui = ClickProbe.UiSpot;
                    ctx.Require(ui.x > 0f && ui.y > 0f && ui.x < UI.screenWidth && ui.y < UI.screenHeight,
                        $"the spot is not on screen: {ui}");
                    Window over = Find.WindowStack.GetWindowAt(ClickProbe.GuiSpot);
                    List<Window> blocking = WindowsInTheWay(ClickProbe.GuiSpot);
                    ctx.Require(blocking.Count == 0, "the click would be swallowed, nothing to judge by: still in the way "
                        + string.Join(", ", blocking.Select(w => w.GetType().FullName)));
                    ClickProbe.Note($"{name} selected {Find.Selector.IsSelected(pawn)}, Drafted {pawn.Drafted}, "
                        + $"{what} at {spot}, on screen at {ClickProbe.GuiSpot}, camera size "
                        + $"{Find.CameraDriver.ZoomRootSize}, window over the spot: "
                        + $"{(over == null ? "none" : over.GetType().Name)}, job before {Job(pawn)}");
                });
                await PressAndRelease(ctx);
                await OnMain(() =>
                {
                    Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                    List<FloatMenu> menus = Find.WindowStack.Windows.OfType<FloatMenu>().ToList();
                    ClickProbe.Note("afterwards: " + (menus.Count == 0 ? "no float menu is open"
                        : string.Join(" / ", menus.Select(m => m.GetType().Name + " [" + Describe(MenuOptions(m)) + "]")))
                        + $", job {Job(pawn)}, Drafted {pawn.Drafted}, selected {Find.Selector.IsSelected(pawn)}, "
                        + $"gotoController.Active {Find.Selector.gotoController.Active}");
                });
            }
            finally
            {
                await OnMain(() =>
                {
                    clickOwner = ctx;
                    clickFacts = ClickProbe.Remove();
                });
            }
        }

        /// <summary>The windows that would take a click at the spot: those over it and those that
        /// take all input around them, such as another mod's first-start dialog. The game's
        /// immediate windows, which are part of its own screen, don't count.</summary>
        private static List<Window> WindowsInTheWay(Vector2 guiSpot)
        {
            return Find.WindowStack.Windows
                .Where(w => !(w is ImmediateWindow) && (w.absorbInputAroundWindow || w.windowRect.Contains(guiSpot)))
                .ToList();
        }

        /// <summary>Closes them without choosing anything in them. A main tab is left open.</summary>
        private static void CloseWindowsInTheWay(Vector3 spot)
        {
            foreach (Window window in WindowsInTheWay(ClickProbe.GuiOf(spot)).Where(w => !(w is MainTabWindow)).ToList())
            {
                bool closed = Find.WindowStack.TryRemove(window, false);
                Diag($"window in the way of the click, {window.GetType().FullName}: "
                    + (closed ? "closed" : "could not be closed"));
            }
        }

        /// <summary>Every "[AW-diag]" line, in the log and, when the game's data folder belongs to
        /// a test setup under "_investigations", in a text file beside that data folder, begun
        /// anew with each game run.</summary>
        private static void Diag(string line)
        {
            Log.Message(Prefix + line);
            DirectoryInfo setup = new DirectoryInfo(GenFilePaths.SaveDataFolderPath.TrimEnd('/', '\\')).Parent;
            if (setup?.Parent == null || !setup.FullName.Contains("_investigations"))
            {
                return;
            }
            string path = Path.Combine(setup.FullName, "diag-click.txt");
            if (!fileBegun)
            {
                File.WriteAllText(path, string.Empty);
                fileBegun = true;
            }
            File.AppendAllText(path, Prefix + line + Environment.NewLine);
        }

        private static async Task PressAndRelease(PickleContext ctx)
        {
            await Deliver(ctx, EventType.MouseDown);
            await ctx.WaitFrames(3);
            await Deliver(ctx, EventType.MouseUp);
            await ctx.WaitFrames(5);
        }

        private static async Task Deliver(PickleContext ctx, EventType type)
        {
            await OnMain(() => ClickProbe.Pending = type);
            bool delivered = await PollUntil(ctx, () => ClickProbe.Pending == null, 20, 1);
            await OnMain(() => ctx.Require(delivered, "no UI pass took the " + type));
        }

        private static string Job(Pawn pawn)
        {
            return pawn.CurJob == null ? "none" : $"{pawn.CurJobDef.defName} (target {pawn.CurJob.targetA})";
        }

        /// <summary>Who has patched the click path. The probe's own patches are left out.</summary>
        private static void LogClickPatches()
        {
            if (clickPatchesLogged)
            {
                return;
            }
            clickPatchesLogged = true;
            var methods = new (Type, string)[]
            {
                (typeof(Selector), "SelectorOnGUI"),
                (typeof(Selector), "HandleMapClicks"),
                (typeof(FloatMenuMakerMap), "GetOptions"),
                (typeof(FloatMenuMakerMap), "GetAutoTakeOption"),
                (typeof(MapInterface), "HandleMapClicks"),
                (typeof(MapInterface), "HandleLowPriorityInput"),
                (typeof(MapInterface), "MapInterfaceOnGUI_BeforeMainTabs"),
                (typeof(MapInterface), "MapInterfaceOnGUI_AfterMainTabs"),
                (typeof(UIRoot_Play), "UIRootOnGUI"),
                (typeof(MainTabsRoot), "HandleLowPriorityShortcuts"),
                (typeof(FloatMenuOptionProvider_DraftedMove), "GetSingleOption"),
                (typeof(Pawn_DraftController), "set_Drafted")
            };
            foreach ((Type type, string name) in methods)
            {
                // Every overload of the name; a method that doesn't exist is left out.
                foreach (MethodInfo method in AccessTools.GetDeclaredMethods(type).Where(m => m.Name == name))
                {
                    Patches info = Harmony.GetPatchInfo(method);
                    var found = new List<string>();
                    if (info != null)
                    {
                        AddPatches(found, "prefix", info.Prefixes);
                        AddPatches(found, "postfix", info.Postfixes);
                        AddPatches(found, "transpiler", info.Transpilers);
                        AddPatches(found, "finalizer", info.Finalizers);
                    }
                    Diag($"patches on {type.Name}.{name}({method.GetParameters().Length} parameters): "
                        + (found.Count == 0 ? "none" : string.Join("; ", found)));
                }
            }
        }

        private static void AddPatches(List<string> found, string kind, IEnumerable<Patch> patches)
        {
            found.AddRange(patches.Where(p => p.owner != ClickProbe.Id).Select(p =>
                $"{kind} {p.PatchMethod.DeclaringType?.FullName}.{p.PatchMethod.Name} (owner {p.owner})"));
        }

        /// <summary>
        /// Patches that exist only while a test click is under way. In one Repaint pass, once the
        /// in-game UI root is done, Event.current is swapped for a right button event at the spot,
        /// Selector.SelectorOnGUI is called, and Event.current is swapped back: every patch on the
        /// selector runs after the swap. A trace instead swaps at the start of the pass and notes
        /// where the event is first seen used. From the press until the release, the game's mouse
        /// position (the UI class) is the spot.
        ///
        /// Limit: patches on what is above the selector (the UI root, MapInterface) see nothing
        /// of the judged click.
        ///
        /// Limit: UnityEngine.Input can't be faked. Input.GetMouseButton(1) stays false, so
        /// Selector.HandleMapClicks finishes a drafted goto drag at once rather than on release,
        /// and a mod that watches Input.GetMouseButtonDown/Up or Input.mousePosition sees nothing
        /// of this click.
        /// </summary>
        private static class ClickProbe
        {
            public const string Id = "AethericWonders.Steps.ClickProbe";

            public static EventType? Pending;

            private static Harmony harmony;
            private static Vector3 mapSpot;
            private static StringBuilder facts = new StringBuilder();
            private static Event real;
            private static bool inPass;
            private static bool held;
            private static bool tracing;
            private static bool armed;
            private static bool usedSeen;
            private static string lastUnused;
            private static int useCalls;

            public static Vector2 UiSpot => UiOf(mapSpot);

            public static Vector2 GuiSpot => GuiOf(mapSpot);

            /// <summary>Where a spot on the map is in GUI coordinates, from the top left.</summary>
            public static Vector2 GuiOf(Vector3 spot) => new Vector2(UiOf(spot).x, UI.screenHeight - UiOf(spot).y);

            private static Vector2 UiOf(Vector3 spot) =>
                (Vector2)Find.Camera.WorldToScreenPoint(spot) / Prefs.UIScale;

            public static void Install(Vector3 spot, bool trace)
            {
                mapSpot = spot;
                facts = new StringBuilder();
                Pending = null;
                inPass = held = armed = false;
                tracing = trace;
                harmony = new Harmony(Id);
                // The mouse position first: a patched method is no longer inlined into the
                // callers that are patched, and so compiled again, after it.
                Patch(AccessTools.PropertyGetter(typeof(UI), "MousePositionOnUI"), prefix: nameof(MouseOnUi));
                Patch(AccessTools.PropertyGetter(typeof(UI), "MousePositionOnUIInverted"), prefix: nameof(MouseInverted));
                Patch(AccessTools.Method(typeof(UI), "MouseMapPosition"), prefix: nameof(MouseOnMap));
                Patch(AccessTools.Method(typeof(UI), "MouseCell"), prefix: nameof(MouseOnCell));
                try
                {
                    Patch(AccessTools.DeclaredMethod(typeof(Event), "Use"), prefix: nameof(Used));
                }
                catch (Exception ex)
                {
                    Note("Event.Use can't be watched: " + ex.Message);
                }
                if (trace)
                {
                    WatchCheckpoints();
                }
                MethodInfo root = AccessTools.DeclaredMethod(typeof(UIRoot_Play), "UIRootOnGUI");
                Patch(root, prefix: nameof(PassStart), priority: Priority.First);
                Patch(root, finalizer: nameof(PassEnd), priority: Priority.Last);
                foreach (string name in new[] { "SelectorOnGUI", "HandleMapClicks" })
                {
                    MethodInfo method = AccessTools.DeclaredMethod(typeof(Selector), name);
                    Patch(method, prefix: nameof(Reached), priority: Priority.First);
                    Patch(method, prefix: nameof(AfterOtherPrefixes), priority: Priority.Last);
                    Patch(method, postfix: nameof(Left), priority: Priority.Last);
                }
                Patch(AccessTools.Method(typeof(FloatMenuMakerMap), "GetOptions"),
                    postfix: nameof(GotOptions), priority: Priority.Last);
                Patch(AccessTools.Method(typeof(FloatMenuMakerMap), "GetAutoTakeOption"),
                    postfix: nameof(GotAutoTake), priority: Priority.Last);
            }

            /// <summary>The calls of UIRoot_Play.UIRootOnGUI, of its base and of MapInterface's
            /// part before the main tabs, in the order the game's source has them. What is inside
            /// another comes before it, so that it is patched first.</summary>
            private static readonly string[] Checkpoints =
            {
                "DebugInputLogger.InputLogOnGUI", "UnityGUIBugsFixer.OnGUI", "SteamDeck.OnGUI", "SteamDeck.RootOnGUI",
                "OriginalEventUtility.RecordOriginalEvent", "Text.StartOfOnGUI", "UIRoot.CheckOpenLogWindow",
                "DelayedErrorWindowRequest.DelayedErrorWindowRequestOnGUI", "DebugWindowsOpener.DevToolStarterOnGUI",
                "WindowStack.HandleEventsHighPriority", "ScreenshotModeHandler.ScreenshotModesOnGUI",
                "TooltipHandler.DoTooltipGUI", "FeedbackFloaters.FeedbackOnGUI", "DragSliderManager.DragSlidersOnGUI",
                "Messages.MessagesDoGUI", "ShortcutKeys.ShortcutKeysOnGUI", "NoiseDebugUI.NoiseDebugOnGUI",
                "GameComponentUtility.GameComponentOnGUI", "CellInspectorDrawer.OnGUI", "World.WorldOnGUI",
                "UIRoot.UIRootOnGUI",
                "GameInfo.GameInfoOnGUI", "WorldInterface.WorldInterfaceOnGUI",
                "ThingOverlays.ThingOverlaysOnGUI", "Map.MapOnGUI", "MapComponentUtility.MapComponentOnGUI",
                "BeautyDrawer.BeautyDrawerOnGUI", "ColonistBar.ColonistBarOnGUI", "DragBox.DragBoxOnGUI",
                "DesignatorManager.DesignationManagerOnGUI", "Targeter.TargeterOnGUI",
                "Selector.SelectorOnGUI_BeforeMainTabs", "TooltipGiverList.DispenseAllThingTooltips",
                "FleckManager.FleckManagerOnGUI", "MouseoverReadout.MouseoverReadoutOnGUI",
                "GlobalControls.GlobalControlsOnGUI", "ResourceReadout.ResourceReadoutOnGUI",
                "MapGizmoUtility.MapUIOnGUI", "MapInterface.MapInterfaceOnGUI_BeforeMainTabs",
                "MainButtonsRoot.MainButtonsOnGUI", "AlertsReadout.AlertsReadoutOnGUI",
                "MapInterface.MapInterfaceOnGUI_AfterMainTabs", "Tutor.TutorOnGUI",
                "ReorderableWidget.ReorderableWidgetOnGUI_BeforeWindowStack",
                "DragAndDropWidget.DragAndDropWidgetOnGUI_BeforeWindowStack", "WindowStack.WindowStackOnGUI",
                "DragAndDropWidget.DragAndDropWidgetOnGUI_AfterWindowStack",
                "ReorderableWidget.ReorderableWidgetOnGUI_AfterWindowStack", "Widgets.WidgetsOnGUI",
                "MapInterface.HandleMapClicks", "DebugTools.DebugToolsOnGUI",
                "MainButtonsRoot.HandleLowPriorityShortcuts", "WorldInterface.HandleLowPriorityInput",
                "MapInterface.HandleLowPriorityInput"
            };

            private static void WatchCheckpoints()
            {
                usedSeen = false;
                lastUnused = "the start of the pass";
                var missing = new List<string>();
                Type[] types = typeof(Root).Assembly.GetTypes();
                foreach (string checkpoint in Checkpoints)
                {
                    string[] parts = checkpoint.Split('.');
                    List<MethodInfo> methods = types.Where(t => t.Name == parts[0])
                        .SelectMany(t => AccessTools.GetDeclaredMethods(t))
                        .Where(m => m.Name == parts[1] && !m.IsAbstract && !m.ContainsGenericParameters)
                        .ToList();
                    if (methods.Count == 0)
                    {
                        missing.Add(checkpoint);
                    }
                    foreach (MethodInfo method in methods)
                    {
                        try
                        {
                            Patch(method, prefix: nameof(Entering), priority: Priority.First);
                            Patch(method, postfix: nameof(Leaving), priority: Priority.Last);
                        }
                        catch (Exception ex)
                        {
                            missing.Add(checkpoint + " (" + ex.Message + ")");
                        }
                    }
                }
                if (missing.Count > 0)
                {
                    Note("not watched: " + string.Join(", ", missing));
                }
            }

            private static void Entering(MethodBase __originalMethod) => Check("on entering ", __originalMethod);

            private static void Leaving(MethodBase __originalMethod) => Check("on leaving ", __originalMethod);

            private static void Check(string when, MethodBase method)
            {
                if (!inPass || !tracing || usedSeen)
                {
                    return;
                }
                string point = when + method.DeclaringType?.Name + "." + method.Name;
                if (Event.current.type == EventType.Used)
                {
                    usedSeen = true;
                    Note($"trace: the event is first seen used {point}; last seen unused {lastUnused}; "
                        + $"mousePosition {Event.current.mousePosition}");
                }
                else
                {
                    lastUnused = $"{point} ({Event.current.type}, mousePosition {Event.current.mousePosition})";
                }
            }

            private static void Used(Event __instance)
            {
                // A few are enough to name whoever takes the event.
                if (inPass && useCalls < 3)
                {
                    useCalls++;
                    Note($"Event.Use on {__instance.type} by:\n{new System.Diagnostics.StackTrace()}");
                }
            }

            /// <summary>Takes the patches out again and returns what was noted.</summary>
            public static string Remove()
            {
                Pending = null;
                inPass = held = armed = false;
                harmony?.UnpatchAll(Id);
                harmony = null;
                return facts.ToString();
            }

            public static void Note(string fact)
            {
                facts.Append(fact).Append(" | ");
                Diag("click: " + fact);
            }

            private static void Patch(MethodBase method, string prefix = null, string postfix = null,
                string finalizer = null, int priority = Priority.Normal)
            {
                HarmonyMethod Own(string name) => name == null ? null
                    : new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ClickProbe), name)) { priority = priority };
                harmony.Patch(method, prefix: Own(prefix), postfix: Own(postfix), finalizer: Own(finalizer));
            }

            private static bool MouseOnUi(ref Vector2 __result)
            {
                if (!held)
                {
                    return true;
                }
                __result = UiSpot;
                return false;
            }

            private static bool MouseInverted(ref Vector2 __result)
            {
                if (!held)
                {
                    return true;
                }
                __result = GuiSpot;
                return false;
            }

            private static bool MouseOnMap(ref Vector3 __result)
            {
                if (!held)
                {
                    return true;
                }
                __result = UI.UIToMapPosition(UiSpot);
                return false;
            }

            private static bool MouseOnCell(ref IntVec3 __result)
            {
                if (!held)
                {
                    return true;
                }
                __result = UI.UIToMapPosition(UiSpot).ToIntVec3();
                return false;
            }

            private static void PassStart()
            {
                // A Repaint pass: losing one costs a frame's drawing and no input or layout.
                if (Pending == null || inPass || armed || Event.current.type != EventType.Repaint)
                {
                    return;
                }
                held = true;
                if (tracing)
                {
                    Swap();
                }
                else
                {
                    armed = true;
                }
            }

            private static void Swap()
            {
                inPass = true;
                useCalls = 0;
                real = Event.current;
                Event.current = new Event
                {
                    type = Pending.Value,
                    button = 1,
                    clickCount = 1,
                    mousePosition = GuiSpot
                };
                Note($"synthetic {Event.current.type} put in for one UI pass, frame {Time.frameCount}");
            }

            private static void PassEnd(Exception __exception)
            {
                if (armed)
                {
                    CallSelector();
                }
                else if (!inPass)
                {
                    return;
                }
                List<FloatMenu> menus = Find.WindowStack.Windows.OfType<FloatMenu>().ToList();
                foreach (FloatMenu menu in menus)
                {
                    // The real mouse is elsewhere; the menu would fade out and close.
                    menu.vanishIfMouseDistant = false;
                }
                Note($"end of the {Pending} pass: event {Event.current.type}, {menus.Count} float menus, "
                    + $"gotoController.Active {Find.Selector.gotoController.Active}"
                    + (__exception == null ? string.Empty : ", exception " + __exception));
                Event.current = real;
                inPass = armed = false;
                held = Pending != EventType.MouseUp;
                Pending = null;
            }

            /// <summary>The judged delivery: the event is made and Selector.SelectorOnGUI called
            /// here, so nothing that patches the selector can run before the swap.</summary>
            private static void CallSelector()
            {
                Swap();
                Note($"before calling Selector.SelectorOnGUI: event {Event.current.type}, "
                    + $"mousePosition {Event.current.mousePosition}");
                try
                {
                    Find.Selector.SelectorOnGUI();
                }
                catch (Exception ex)
                {
                    Note("Selector.SelectorOnGUI threw: " + ex);
                }
                Note($"after Selector.SelectorOnGUI: event {Event.current.type}");
            }

            private static void Reached(MethodBase __originalMethod)
            {
                if (!inPass)
                {
                    return;
                }
                Note($"{__originalMethod.Name} reached: event {Event.current.type} (raw {Event.current.rawType}), "
                    + $"button {Event.current.button}, mousePosition {Event.current.mousePosition}, "
                    + $"already used {Event.current.type == EventType.Used}, "
                    + $"gotoController.Active {Find.Selector.gotoController.Active}");
            }

            private static void AfterOtherPrefixes(MethodBase __originalMethod, bool __runOriginal)
            {
                if (inPass)
                {
                    Note($"{__originalMethod.Name} after the other prefixes: event {Event.current.type}, "
                        + $"the game's own runs {__runOriginal}");
                }
            }

            private static void Left(MethodBase __originalMethod)
            {
                if (inPass)
                {
                    Note($"{__originalMethod.Name} done: event {Event.current.type}");
                }
            }

            private static void GotOptions(Vector3 clickPos, List<FloatMenuOption> __result)
            {
                if (inPass)
                {
                    Note($"GetOptions at {clickPos} gave {__result?.Count ?? 0}: "
                        + (__result == null ? string.Empty : Describe(__result)));
                }
            }

            private static void GotAutoTake(FloatMenuOption __result)
            {
                if (inPass)
                {
                    Note("GetAutoTakeOption gave " + (__result == null ? "none" : "\"" + __result.Label + "\""));
                }
            }
        }

        private static void Train(Pawn pawn)
        {
            // Again and again, for trainables that need another one first.
            bool learned = true;
            while (learned)
            {
                learned = false;
                foreach (TrainableDef trainable in DefDatabase<TrainableDef>.AllDefsListForReading)
                {
                    if (!pawn.training.HasLearned(trainable) && pawn.training.CanAssignToTrain(trainable).Accepted)
                    {
                        pawn.training.SetWantedRecursive(trainable, true);
                        pawn.training.Train(trainable, null, complete: true);
                        learned = pawn.training.HasLearned(trainable) || learned;
                    }
                }
            }
        }

        private static void LogRightClicks(PickleContext ctx, string name, Thing building)
        {
            LogPatches();
            Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
            bool wasSelected = Find.Selector.IsSelected(pawn);
            Current.Game.CurrentMap = building.Map;
            // As when the player orders it: the pawn selected.
            Find.Selector.ClearSelection();
            if (pawn.Map == building.Map)
            {
                Find.Selector.Select(pawn, playSound: false);
            }
            Diag($"{name} at {pawn.Position}, {building.def.defName} at {building.Position}: "
                + $"map {pawn.Map?.uniqueID} (building's {building.Map.uniqueID}), Drafted {pawn.Drafted}, "
                + $"drafter {(pawn.drafter == null ? "null" : "present")}, CanTakeOrder {pawn.CanTakeOrder}, "
                + $"IsColonistPlayerControlled {pawn.IsColonistPlayerControlled}, Faction {pawn.Faction?.def.defName}, "
                + $"IsAnimal {pawn.IsAnimal}, selected before {wasSelected}, selected now {Find.Selector.IsSelected(pawn)}, "
                + $"CanTravel {TravellerRules.CanTravel(pawn).Accepted} {TravellerRules.CanTravel(pawn).Reason}");

            var places = new List<(string, Vector3)> { ("centre", building.TrueCenter()) };
            places.AddRange(building.OccupiedRect().Cells.Select(c => ("cell " + c, c.ToVector3Shifted())));
            if (pawn.Map == building.Map && building.OccupiedRect().Contains(pawn.Position))
            {
                places.Add(("its own cell " + pawn.Position, pawn.Position.ToVector3Shifted()));
            }
            places.Add(("drawn rim",
                building.DrawPos + new Vector3(building.def.graphicData.drawSize.x / 2f - 0.2f, 0f, 0f)));
            foreach ((string what, Vector3 place) in places)
            {
                LogClick(name, pawn, what, place);
            }
        }

        private static void LogClick(string name, Pawn pawn, string what, Vector3 place)
        {
            // A new list each time: the game takes out of it whoever can't take orders.
            List<FloatMenuOption> options = FloatMenuMakerMap.GetOptions(new List<Pawn> { pawn }, place,
                out FloatMenuContext context);
            var line = new StringBuilder($"{name}, {what}: {options.Count} options: {Describe(options)}");
            FloatMenuOption auto = options.Count > 0 ? FloatMenuMakerMap.GetAutoTakeOption(options) : null;
            line.Append(auto != null ? $" | a right-click takes \"{auto.Label}\" without a menu" : string.Empty);
            if (context == null || context.allSelectedPawns.Count == 0)
            {
                line.Append(" | the pawn was not taken into the click");
                Diag(line.ToString());
                return;
            }
            var providers = (List<FloatMenuOptionProvider>)AccessTools.Field(typeof(FloatMenuMakerMap), "providers")
                .GetValue(null);
            var applicable = new List<string>();
            try
            {
                FloatMenuMakerMap.makingFor = pawn;
                foreach (FloatMenuOptionProvider provider in providers)
                {
                    FloatMenuMakerMap.currentProvider = provider;
                    bool valid = context.ValidSelectedPawns.Any();
                    bool applies = valid && provider.Applies(context);
                    if (applies)
                    {
                        applicable.Add(provider.GetType().Name);
                    }
                    if (provider is FloatMenuOptionProvider_EnterMapPortal)
                    {
                        line.Append($" | enter-portal provider: pawn valid {valid}, applies {applies}");
                    }
                }
            }
            finally
            {
                FloatMenuMakerMap.currentProvider = null;
                FloatMenuMakerMap.makingFor = null;
            }
            line.Append($" | clicked things: {string.Join(", ", context.ClickedThings.Select(t => t.def.defName))}");
            line.Append(" | applicable providers: " + string.Join(", ", applicable));
            Diag(line.ToString());
        }

        private static string Describe(List<FloatMenuOption> options)
        {
            return string.Join("; ", options.Select(o => o.Label + (o.Disabled ? " (disabled)" : string.Empty)));
        }

        private static void LogPatches()
        {
            if (patchesLogged)
            {
                return;
            }
            patchesLogged = true;
            Type[] thing = { typeof(Thing), typeof(FloatMenuContext) };
            var methods = new (string, MethodBase)[]
            {
                ("FloatMenuMakerMap.GetOptions", AccessTools.Method(typeof(FloatMenuMakerMap), "GetOptions")),
                ("EnterMapPortal.GetSingleOptionFor",
                    AccessTools.DeclaredMethod(typeof(FloatMenuOptionProvider_EnterMapPortal), "GetSingleOptionFor", thing)),
                ("FloatMenuOptionProvider.SelectedPawnValid",
                    AccessTools.Method(typeof(FloatMenuOptionProvider), "SelectedPawnValid")),
                ("Selector.SelectorOnGUI", AccessTools.Method(typeof(Selector), "SelectorOnGUI")),
                ("Selector.HandleMapClicks", AccessTools.Method(typeof(Selector), "HandleMapClicks")),
                ("Pawn.CanTakeOrder", AccessTools.PropertyGetter(typeof(Pawn), "CanTakeOrder")),
                ("Pawn.IsColonistPlayerControlled",
                    AccessTools.PropertyGetter(typeof(Pawn), "IsColonistPlayerControlled"))
            };
            foreach ((string name, MethodBase method) in methods)
            {
                string owners = method == null ? "no such method"
                    : string.Join(", ", Harmony.GetPatchInfo(method)?.Owners ?? Enumerable.Empty<string>());
                Diag($"patch owners of {name}: {(owners.Length == 0 ? "none" : owners)}");
            }
        }
    }
}
