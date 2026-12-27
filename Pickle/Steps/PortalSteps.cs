using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>The altar, opening, the far side, and what the player is told.</summary>
    [PickleSteps]
    public class PortalSteps
    {
        private const int SampleSeed = 1;

        [When("the portal is opened", TimeoutSeconds = 300)]
        public async Task Open(PickleContext ctx)
        {
            await OnMain(() =>
            {
                Building_PortalAltar altar = TestState.Of(ctx).Altar(ctx);
                ctx.Require(altar.CanSwitchOn.Accepted, "the portal can't be switched on: " + altar.CanSwitchOn.Reason);
                GameComponent_Portal.Instance.StartOpening(altar);
            });
            await FinishLongEvents(ctx);
            await OnMain(() =>
            {
                ctx.Require(GameComponent_Portal.Instance.Trip != null, "the portal did not open");
                RememberFarItems(ctx);
            });
        }

        private static void RememberFarItems(PickleContext ctx)
        {
            TestState state = TestState.Of(ctx);
            var things = new List<Thing>();
            ThingOwnerUtility.GetAllThingsRecursively(state.Far(ctx), ThingRequest.ForGroup(ThingRequestGroup.Everything), things);
            state.FarItems.UnionWith(things.Where(t => t.def.category == ThingCategory.Item).Select(t => t.thingIDNumber));
        }

        [When("{string} is ordered to switch on the portal")]
        public Task OrderSwitchOn(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                FloatMenuOption option = state.Altar(ctx).GetFloatMenuOptions(state.Pawn(ctx, name))
                    .FirstOrDefault(o => o.action != null && o.Label.StartsWith("AW_SwitchOn".Translate(), StringComparison.Ordinal));
                ctx.Assert(option != null, "there is no option to switch on the portal");
                option.action();
            });
        }

        [When("the game runs until the portal is open, at most {int} ticks", TimeoutSeconds = 300)]
        public async Task RunUntilOpen(PickleContext ctx, int ticks)
        {
            bool open = await TickUntil(ctx, ticks, () => GameComponent_Portal.Instance.Trip != null);
            await OnMain(() =>
            {
                ctx.Assert(open, "the portal did not open");
                RememberFarItems(ctx);
            });
        }

        // Long enough for three game days at a hundred ticks a second.
        [When("the game runs for {int} ticks", TimeoutSeconds = 2400)]
        public async Task Run(PickleContext ctx, int ticks)
        {
            await TickUntil(ctx, ticks, () => false);
            await ctx.WaitFrames(1);
        }

        [Then("the portal is open")]
        public Task IsOpen(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(GameComponent_Portal.Instance.Trip != null, "the portal is closed"));
        }

        [Then("the portal is closed")]
        public Task IsClosed(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(GameComponent_Portal.Instance.Trip == null, "the portal is open"));
        }

        [Then("the altar reports the state {string}")]
        public Task State(PickleContext ctx, string state)
        {
            return OnMain(() =>
            {
                AltarState expected = state switch
                {
                    "not opened" => AltarState.NotOpened,
                    "charging" => AltarState.Charging,
                    "nothing charging" => AltarState.NothingChargingIt,
                    "ready" => AltarState.Ready,
                    "open" => AltarState.Open,
                    "unavailable" => AltarState.Unavailable,
                    _ => throw new ArgumentException("unknown altar state: " + state)
                };
                AltarState actual = TestState.Of(ctx).Altar(ctx).State;
                ctx.Assert(actual == expected, $"the altar's state is {actual}");
            });
        }

        [When("the altar's progress is set to {int} percent")]
        public Task SetProgress(PickleContext ctx, int percent)
        {
            return OnMain(() =>
            {
                Building_PortalAltar altar = TestState.Of(ctx).Altar(ctx);
                float share = percent >= 100 ? 1f : percent / 100f;
                if (altar.Opened)
                {
                    altar.Charge = altar.FullCharge * share;
                }
                else
                {
                    altar.OpeningProgress = altar.OpeningUnits * share;
                }
            });
        }

        [Then("the altar's progress is between {int} and {int} percent")]
        public Task Progress(PickleContext ctx, int low, int high)
        {
            return OnMain(() =>
            {
                float percent = TestState.Of(ctx).Altar(ctx).BarFraction * 100f;
                ctx.Assert(percent >= low - 0.5f && percent <= high + 0.5f, $"the altar's progress is {percent} percent");
            });
        }

        [Then("the altar is full")]
        public Task Full(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(TestState.Of(ctx).Altar(ctx).Full, "the altar is not full"));
        }

        [Then("the portal cannot be switched on, and the altar says why")]
        public Task CannotSwitchOn(PickleContext ctx)
        {
            return OnMain(() => RequireRefused(ctx, TestState.Of(ctx).Altar(ctx)));
        }

        [Then("the second colony's portal cannot be switched on, and its altar says why")]
        public Task SecondCannotSwitchOn(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Map home = TestState.Of(ctx).Home(ctx);
                Building_PortalAltar altar = Find.Maps.Where(m => m != home)
                    .SelectMany(m => m.listerThings.AllThings.OfType<Building_PortalAltar>()).FirstOrDefault();
                ctx.Require(altar != null, "there is no second altar");
                RequireRefused(ctx, altar);
            });
        }

        private static void RequireRefused(PickleContext ctx, Building_PortalAltar altar)
        {
            Pawn pawn = TestState.Of(ctx).Home(ctx).mapPawns.FreeColonistsSpawned.First();
            List<FloatMenuOption> options = altar.GetFloatMenuOptions(pawn).ToList();
            string start = "AW_SwitchOn".Translate();
            ctx.Assert(!options.Any(o => !o.Disabled && o.Label.StartsWith(start, StringComparison.Ordinal)),
                "the portal can be switched on");
            string refusal = "AW_CannotSwitchOn".Translate(string.Empty);
            ctx.Assert(options.Any(o => o.Disabled && o.Label.Length > refusal.Length
                && o.Label.StartsWith(refusal, StringComparison.Ordinal)), "the altar does not say why");
        }

        [Then("a portal back stands on the far side")]
        public Task PortalBackStands(PickleContext ctx)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                ctx.Assert(state.PortalBack(ctx).Map == state.Far(ctx) && state.Far(ctx) != state.Home(ctx),
                    "there is no portal back on the far side");
            });
        }

        [Then("the far side is a different place on the planet from the colony")]
        public Task DifferentPlace(PickleContext ctx)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                ctx.Assert(state.Far(ctx).Tile != state.Home(ctx).Tile, "the far side is the colony's own tile");
            });
        }

        [Given("the planet offers no valid destination")]
        public Task NoDestination(PickleContext ctx)
        {
            return OnMain(() => { DestinationFinder.RejectEveryTile = true; });
        }

        [Then("{int} sampled destinations are all unoccupied, on land, settleable and walkable home", TimeoutSeconds = 300)]
        public Task Sampled(PickleContext ctx, int count)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                PlanetTile home = state.Home(ctx).Tile;
                state.SampledTiles.Clear();
                state.SampledTiles.AddRange(DestinationFinder.Sample(home, count, SampleSeed));
                ctx.Assert(state.SampledTiles.Count == count, $"only {state.SampledTiles.Count} destinations were found");
                List<PlanetTile> bad = state.SampledTiles.Where(t => Find.WorldObjects.AnyWorldObjectAt(t)
                    || Find.WorldGrid[t].WaterCovered
                    || !TileFinder.IsValidTileForNewSettlement(t)
                    || !Find.WorldReachability.CanReach(home, t)).ToList();
                ctx.Assert(bad.Count == 0, "unusable destinations: " + string.Join(", ", bad.Take(10)));
            });
        }

        [Then("the sampled destinations include at least {int} kinds of land")]
        public Task Kinds(PickleContext ctx, int kinds)
        {
            return OnMain(() =>
            {
                int found = TestState.Of(ctx).SampledTiles.Select(t => Find.WorldGrid[t].PrimaryBiome).Distinct().Count();
                ctx.Assert(found >= kinds, $"only {found} kind(s) of land");
            });
        }

        [Then("the open portal's destination is unoccupied, on land, settleable and walkable home")]
        public Task OpenDestination(PickleContext ctx)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                PortalDestination destination = state.Trip(ctx).destination;
                PlanetTile tile = destination.Tile;
                Tile info = Find.WorldGrid[tile];
                // The game's settle check refuses the tile now, because the far side itself is on it.
                ctx.Assert(Find.WorldObjects.ObjectsAt(tile).All(o => o == destination), "something else is on the tile");
                ctx.Assert(!info.WaterCovered && info.hilliness != Hilliness.Impassable
                    && info.PrimaryBiome.canBuildBase && info.PrimaryBiome.implemented
                    && !Find.WorldObjects.AnySettlementBaseAtOrAdjacent(tile), "the tile can't be settled");
                ctx.Assert(Find.WorldReachability.CanReach(state.Home(ctx).Tile, tile), "there is no way home");
            });
        }

        [Then("the far side is an ordinary map for its place, with its usual plants, animals and rock")]
        public Task OrdinaryMap(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Map map = TestState.Of(ctx).Far(ctx);
                Tile tile = Find.WorldGrid[map.Tile];
                ctx.Assert(map.Biome == tile.PrimaryBiome, "the map's biome is not the tile's");
                if (map.Biome.plantDensity > 0.05f)
                {
                    ctx.Assert(map.listerThings.ThingsInGroup(ThingRequestGroup.Plant).Count > 0, "there are no plants");
                }
                if (map.Biome.animalDensity > 0.5f)
                {
                    ctx.Assert(map.mapPawns.AllPawnsSpawned.Any(p => p.IsAnimal && p.Faction == null), "there are no wild animals");
                }
                if (tile.hilliness != Hilliness.Flat)
                {
                    ctx.Assert(map.listerThings.AllThings.Any(t => t.def.building?.isNaturalRock == true), "there is no rock");
                }
            });
        }

        [Then("the portal back is on dry open ground with a way to the map's edge")]
        public Task DryOpenGround(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_PortalBack portalBack = TestState.Of(ctx).PortalBack(ctx);
                Map map = portalBack.Map;
                foreach (IntVec3 cell in portalBack.OccupiedRect())
                {
                    ctx.Assert(cell.Standable(map) && !cell.GetTerrain(map).IsWater && !cell.Roofed(map)
                        && map.reachability.CanReachMapEdge(cell, TraverseParms.For(TraverseMode.PassDoors)),
                        "bad ground at " + cell);
                }
            });
        }

        [Then("everyone in {string} has a way to the far map's edge")]
        public Task WayToEdge(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                Map far = state.Far(ctx);
                foreach (Pawn pawn in state.PawnList(ctx, names))
                {
                    ctx.Assert(pawn.MapHeld == far
                        && far.reachability.CanReachMapEdge(pawn.PositionHeld, TraverseParms.For(pawn)),
                        pawn.LabelShort + " has no way to the far map's edge");
                }
            });
        }

        [Then("the portal back covers {int} by {int} cells and is drawn")]
        public Task Covers(PickleContext ctx, int width, int height)
        {
            return OnMain(() =>
            {
                Building_PortalBack portalBack = TestState.Of(ctx).PortalBack(ctx);
                CellRect rect = portalBack.OccupiedRect();
                ctx.Assert(rect.Width == width && rect.Height == height, $"it covers {rect.Width} by {rect.Height}");
                Graphic graphic = portalBack.Graphic;
                ctx.Assert(graphic != null && graphic != BaseContent.BadGraphic && graphic.MatSingle != BaseContent.BadMat,
                    "its picture is missing");
            });
        }

        [Then("the portal back can be walked over")]
        public Task WalkedOver(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_PortalBack portalBack = TestState.Of(ctx).PortalBack(ctx);
                ctx.Assert(portalBack.OccupiedRect().Cells.All(c => c.Standable(portalBack.Map)), "it blocks the way");
            });
        }

        [Then("the portal back cannot be damaged, moved, claimed or deconstructed")]
        public Task Untouchable(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_PortalBack portalBack = TestState.Of(ctx).PortalBack(ctx);
                int hitPoints = portalBack.HitPoints;
                portalBack.TakeDamage(new DamageInfo(DamageDefOf.Bomb, 5000f));
                ctx.Assert(portalBack.Spawned && portalBack.HitPoints == hitPoints, "it was damaged");
                ctx.Assert(!portalBack.def.Minifiable, "it can be packed up");
                ctx.Assert(!portalBack.ClaimableBy(Faction.OfPlayer).Accepted, "it can be claimed");
                ctx.Assert(!portalBack.DeconstructibleBy(Faction.OfPlayer).Accepted, "it can be deconstructed");
                string[] forbidden =
                {
                    "DesignatorDeconstruct".Translate(), "DesignatorClaim".Translate(), "CommandUninstall".Translate()
                };
                ctx.Assert(!portalBack.GetGizmos().OfType<Command>().Any(c => forbidden.Contains((string)c.Label)),
                    "it has a button to remove or take it");
            });
        }

        [When("the portal back is hit by a large explosion", TimeoutSeconds = 120)]
        public async Task Explosion(PickleContext ctx)
        {
            await OnMain(() =>
            {
                Building_PortalBack portalBack = TestState.Of(ctx).PortalBack(ctx);
                GenExplosion.DoExplosion(portalBack.Position, portalBack.Map, 6f, DamageDefOf.Bomb, null, 200);
            });
            await TickUntil(ctx, 120, () => false);
        }

        [Then("the player was told why the portal did not open")]
        public Task ToldWhy(PickleContext ctx)
        {
            return OnMain(() =>
            {
                string reason = "AW_OpenFailed_NoDestination".Translate();
                ctx.Assert(Find.Archive.ArchivablesListForReading.Any(a => a.ArchivedTooltip != null
                    && a.ArchivedTooltip.Contains(reason)), "no message gave the reason");
            });
        }

        [Then("the opening message names the far side's kind of land and temperature")]
        public Task OpeningMessage(PickleContext ctx)
        {
            return OnMain(() =>
            {
                string text = OpeningLetter(ctx).Text.Resolve();
                string biome = TestState.Of(ctx).Far(ctx).Biome.label;
                ctx.Assert(text.IndexOf(biome, StringComparison.OrdinalIgnoreCase) >= 0, "the kind of land is not named: " + text);
                // The unit as the game writes it, in the player's choice of scale.
                string unit = 0f.ToStringTemperature("F0").TrimStart("-0123456789".ToCharArray());
                ctx.Assert(Regex.IsMatch(text, "-?\\d+" + Regex.Escape(unit)), "no temperature is given: " + text);
            });
        }

        [When("I open the opening message")]
        public Task OpenOpeningMessage(PickleContext ctx)
        {
            return OnMain(() => OpeningLetter(ctx).OpenLetter());
        }

        private static ChoiceLetter OpeningLetter(PickleContext ctx)
        {
            string label = "AW_PortalOpenedLabel".Translate();
            ChoiceLetter letter = Find.LetterStack.LettersListForReading.OfType<ChoiceLetter>()
                .LastOrDefault(l => l.Label.Resolve() == label);
            ctx.Assert(letter != null, "there is no opening message");
            return letter;
        }

        [Then("no colonist is on the far side")]
        public Task NoColonistThere(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(!TestState.Of(ctx).Far(ctx).mapPawns.FreeColonists.Any(),
                "a colonist is on the far side"));
        }

        [Given("the view is on the home side with nothing selected")]
        public async Task ViewHome(PickleContext ctx)
        {
            await OnMain(() =>
            {
                Current.Game.CurrentMap = TestState.Of(ctx).Home(ctx);
                Find.Selector.ClearSelection();
                Find.CameraDriver.JumpToCurrentMapLoc(new IntVec3(20, 0, 20));
            });
            await ctx.WaitFrames(5);
        }

        [Then("the alert list shows the open portal", TimeoutSeconds = 120)]
        public async Task AlertShown(PickleContext ctx)
        {
            bool shown = await PollUntil(ctx, () => PortalAlert() != null, 30);
            await OnMain(() => ctx.Assert(shown, "the alert list does not show the open portal"));
        }

        [Then("the alert list does not show the open portal", TimeoutSeconds = 120)]
        public async Task AlertGone(PickleContext ctx)
        {
            bool gone = await PollUntil(ctx, () => PortalAlert() == null, 30);
            await OnMain(() => ctx.Assert(gone, "the alert list still shows the open portal"));
        }

        [When("I click the open portal's entry in the alert list")]
        public async Task ClickAlert(PickleContext ctx)
        {
            await OnMain(() =>
            {
                Alert alert = PortalAlert();
                ctx.Assert(alert != null, "the alert list does not show the open portal");
                AccessTools.Method(typeof(Alert), "OnClick").Invoke(alert, null);
            });
            await ctx.WaitFrames(10);
        }

        private static Alert PortalAlert()
        {
            return Traverse.Create(Find.UIRoot).Field("alerts").Field("activeAlerts").GetValue<List<Alert>>()
                ?.FirstOrDefault(a => a is Alert_PortalOpen);
        }

        [Then("the camera is on the portal back")]
        public Task CameraOnPortalBack(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_PortalBack portalBack = TestState.Of(ctx).PortalBack(ctx);
                ctx.Assert(Find.CurrentMap == portalBack.Map, "the view is not on the far side");
                IntVec3 at = Find.CameraDriver.MapPosition;
                ctx.Assert((at - portalBack.Position).LengthHorizontal <= 4f, $"the camera is at {at}, the portal back at {portalBack.Position}");
            });
        }
    }
}
