using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using UnityEngine;
using Verse;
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
                PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(kindName);
                ctx.Require(kind != null, $"there is no PawnKindDef \"{kindName}\"; is its mod active?");
                float age = kind.race.race.lifeStageAges.Last().minAge + 1f;
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction.OfPlayer,
                    forceGenerateNewPawn: true, fixedBiologicalAge: age, fixedChronologicalAge: age));
                pawn.Name = pawn.RaceProps.Humanlike ? new NameTriple(name, name, "Test") : (Name)new NameSingle(name);
                TestPawns.FillNeeds(pawn);
                GenSpawn.Spawn(pawn, new IntVec3(x, 0, z), state.Home(ctx));
                ctx.Require(pawn.training != null, name + " can't be trained");
                Train(pawn);
                state.Pawns[name] = pawn.thingIDNumber;
                Log.Message(Prefix + $"{name} is a {kindName}, trained in: " + string.Join(", ",
                    DefDatabase<TrainableDef>.AllDefsListForReading.Where(t => pawn.training.HasLearned(t))
                        .Select(t => t.defName)));
            });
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
            Log.Message(Prefix + $"{name} at {pawn.Position}, {building.def.defName} at {building.Position}: "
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
            var line = new StringBuilder(Prefix + $"{name}, {what}: {options.Count} options: {Describe(options)}");
            FloatMenuOption auto = options.Count > 0 ? FloatMenuMakerMap.GetAutoTakeOption(options) : null;
            line.Append(auto != null ? $" | a right-click takes \"{auto.Label}\" without a menu" : string.Empty);
            if (context == null || context.allSelectedPawns.Count == 0)
            {
                line.Append(" | the pawn was not taken into the click");
                Log.Message(line.ToString());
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
            Log.Message(line.ToString());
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
                Log.Message(Prefix + $"patch owners of {name}: {(owners.Length == 0 ? "none" : owners)}");
            }
        }
    }
}
