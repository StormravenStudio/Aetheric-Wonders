using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using RimWorld.Planet;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>
    /// Builds the master test map from <see cref="MasterMap"/>, and the checks shared with every
    /// load. As in the studio's other mods, the new game takes the game's own quick-test path, run
    /// directly on the main thread at the main menu, with a fixed seed.
    /// </summary>
    internal static class MasterBuild
    {
        private static volatile string setupError;

        private static CellRect Pen => CellRect.FromLimits(MasterMap.PenMin, MasterMap.PenMin, MasterMap.PenMax, MasterMap.PenMax);

        private static CellRect Field => CellRect.FromLimits(MasterMap.FieldMinX, MasterMap.FieldMinZ, MasterMap.FieldMaxX, MasterMap.FieldMaxZ);

        public static async Task Build(PickleContext ctx)
        {
            if (await OnMain(() => Current.ProgramState != ProgramState.Entry || Current.Game != null))
            {
                await OnMain(() => GenScene.GoToMainMenu());
            }
            bool atMenu = await PollUntil(ctx, () => Current.ProgramState == ProgramState.Entry
                && Current.Game == null && !LongEventHandler.AnyEventNowOrWaiting, 120);
            ctx.Require(atMenu, "building the master: the game did not get back to the main menu");

            setupError = null;
            await OnMain(SetUpGame);
            bool playing = await PollUntil(ctx, () => setupError != null
                || (Current.ProgramState == ProgramState.Playing && Find.CurrentMap != null
                    && !LongEventHandler.AnyEventNowOrWaiting), 300, 10);
            ctx.Require(setupError == null, "building the master: setting up the game failed: " + setupError);
            ctx.Require(playing, "building the master: the game did not start in time");

            // Let the scenario's intro dialog open, then tidy up.
            await ctx.WaitFrames(10);
            await OnMain(() =>
            {
                ctx.Require(Find.World.info.seedString == MasterMap.WorldSeedString,
                    "building the master: the world has another seed than the definition's");
                QuietTheGame();
            });

            // The colonists arrive in drop pods: run until they are down, and far enough for alerts.
            bool landed = await TickUntil(ctx, 8000, () => Find.TickManager.TicksGame >= MasterMap.MinTick
                && Find.CurrentMap.mapPawns.FreeColonistsSpawnedCount > 0
                && !Find.CurrentMap.listerThings.AllThings.Any(IsArriving));
            ctx.Require(landed, "building the master: the starting colonists did not land");

            await OnMain(() => ShapeMap(ctx, Find.CurrentMap));
            await ctx.WaitFrames(5);
            await OnMain(() =>
            {
                QuietTheGame();
                List<string> problems = CheckMap(Find.CurrentMap);
                ctx.Require(problems.Count == 0, "building the master: the map does not match the definition:\n" + string.Join("\n", problems));
            });
        }

        private static bool IsArriving(Thing thing)
        {
            string name = thing.def.thingClass?.Name ?? string.Empty;
            return thing is Skyfaller || name.Contains("DropPod") || name.Contains("ActiveTransporter");
        }

        /// <summary>RimWorld's own quick-test setup, with our seed, tile and map size. Never throws.</summary>
        private static void SetUpGame()
        {
            try
            {
                Rand.PushState(MasterMap.WorldSeed);
                try
                {
                    Current.ProgramState = ProgramState.Entry;
                    Game.ClearCaches();
                    Current.Game = new Game();
                    Current.Game.InitData = new GameInitData();
                    Current.Game.Scenario = ScenarioDefOf.Crashlanded.scenario;
                    Find.Scenario.PreConfigure();
                    Current.Game.storyteller = new Storyteller(StorytellerDefOf.Cassandra, DifficultyDefOf.Rough);
                    Current.Game.World = WorldGenerator.GenerateWorld(MasterMap.PlanetCoverage, MasterMap.WorldSeedString,
                        (OverallRainfall)3, (OverallTemperature)3, (OverallPopulation)3, (LandmarkDensity)3, null, 0f);
                    Find.GameInitData.ChooseRandomStartingTile();
                    Find.GameInitData.mapSize = MasterMap.MapSize;
                    Find.Scenario.PostIdeoChosen();
                    Find.GameInitData.startingSeason = Season.Summer;
                    Find.GameInitData.startingTile = FindHomeTile();
                }
                finally
                {
                    Rand.PopState();
                }
                PageUtility.InitGameStart();
            }
            catch (Exception ex)
            {
                setupError = ex.ToString();
                Log.Error("[Aetheric Wonders tests] setting up the test game failed: " + ex);
            }
        }

        private static PlanetTile FindHomeTile()
        {
            PlanetLayer surface = Find.WorldGrid.Surface;
            for (int i = 0; i < surface.TilesCount; i++)
            {
                PlanetTile tile = new PlanetTile(i, surface);
                Tile info = Find.WorldGrid[tile];
                if (info.PrimaryBiome != BiomeDefOf.TemperateForest
                    || (info.hilliness != Hilliness.Flat && info.hilliness != Hilliness.SmallHills)
                    || Find.World.CoastDirectionAt(tile).IsValid
                    || !TileFinder.IsValidTileForNewSettlement(tile))
                {
                    continue;
                }
                if (ReachesThreeBiomes(tile))
                {
                    return tile;
                }
            }
            throw new InvalidOperationException("the world has no tile that fits the definition");
        }

        private static bool ReachesThreeBiomes(PlanetTile home)
        {
            var biomes = new HashSet<BiomeDef>();
            PlanetLayer surface = home.Layer;
            for (int i = 0; i < surface.TilesCount && biomes.Count < 3; i++)
            {
                PlanetTile tile = new PlanetTile(i, surface);
                BiomeDef biome = Find.WorldGrid[tile].PrimaryBiome;
                if (!biomes.Contains(biome) && TileFinder.IsValidTileForNewSettlement(tile)
                    && Find.WorldReachability.CanReach(home, tile))
                {
                    biomes.Add(biome);
                }
            }
            return biomes.Count >= 3;
        }

        private static void ShapeMap(PickleContext ctx, Map map)
        {
            RemoveOtherPawns(map);

            TerrainDef terrain = DefDatabase<TerrainDef>.GetNamed(MasterMap.FieldTerrain);
            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned.ToList();
            ctx.Require(colonists.Count > 0, "building the master: no colonists");
            foreach (CellRect rect in new[] { Field, Pen })
            {
                foreach (IntVec3 cell in rect)
                {
                    ClearCell(map, cell);
                    map.zoneManager.ZoneAt(cell)?.RemoveCell(cell);
                    map.terrainGrid.SetTerrain(cell, terrain);
                    map.roofGrid.SetRoof(cell, null);
                    map.fogGrid.Unfog(cell);
                }
            }

            List<IntVec3> cells = Pen.Cells.Where(c => c.Standable(map)).ToList();
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn pawn = colonists[i];
                pawn.jobs.StopAll();
                pawn.Position = cells[i];
                pawn.Notify_Teleported();
                pawn.drafter.Drafted = true;
                TestPawns.RemoveMagic(pawn);
                TestPawns.FillNeeds(pawn);
            }

            // No items anywhere: what lies around, and what sits in containers such as caskets.
            foreach (Thing casket in map.listerThings.AllThings.Where(t => t is Building_Casket).ToList())
            {
                Remove(casket);
            }
            // Clearing can itself put pawns and things on the map (what a ruin or an ancient danger
            // held), so sweep again afterwards: a few passes, in case a removal drops more.
            for (int pass = 0; pass < 3; pass++)
            {
                RemoveOtherPawns(map);
                foreach (CellRect rect in new[] { Field, Pen })
                {
                    foreach (IntVec3 cell in rect)
                    {
                        ClearCell(map, cell);
                    }
                }
                foreach (Thing item in map.listerThings.AllThings.Where(t => t.def.category == ThingCategory.Item).ToList())
                {
                    if (!item.Destroyed)
                    {
                        Remove(item);
                    }
                }
            }
            TestPawns.SetAether(true);
        }

        /// <summary>Removes every spawned pawn that is not a free colonist, and logs which.</summary>
        private static void RemoveOtherPawns(Map map)
        {
            List<Pawn> others = map.mapPawns.AllPawnsSpawned.Where(p => !p.IsFreeColonist).ToList();
            if (others.Count == 0)
            {
                return;
            }
            Log.Message("[Aetheric Wonders tests] removing pawns: " + string.Join("; ", others.Select(Describe)));
            foreach (Pawn pawn in others)
            {
                if (!pawn.Destroyed)
                {
                    pawn.Destroy();
                }
            }
        }

        /// <summary>Removes everything in the cell but pawns.</summary>
        private static void ClearCell(Map map, IntVec3 cell)
        {
            foreach (Thing thing in cell.GetThingList(map).ToList())
            {
                if (!(thing is Pawn) && !thing.Destroyed)
                {
                    Remove(thing);
                }
            }
        }

        private static string Describe(Thing thing)
        {
            string text = $"{thing.def.defName} {thing.Position}";
            if (thing is Pawn pawn)
            {
                text += $" (kind {pawn.kindDef?.defName}, faction {pawn.Faction?.def.defName ?? "none"})";
            }
            return text;
        }

        private static void Remove(Thing thing)
        {
            if (thing.def.destroyable)
            {
                thing.Destroy();
            }
            else
            {
                thing.DeSpawn();
            }
        }

        /// <summary>Pauses, removes the storyteller's incident makers (rebuilt on every load) and
        /// closes dialogs.</summary>
        public static void QuietTheGame()
        {
            Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
            Find.Storyteller.storytellerComps.Clear();
            Find.Storyteller.incidentQueue.Clear();
            CloseDialogs();
        }

        public static void CloseDialogs()
        {
            foreach (Window window in Find.WindowStack.Windows.ToList())
            {
                string space = window.GetType().Namespace ?? string.Empty;
                if (!space.StartsWith("RimWorks", StringComparison.Ordinal)
                    && (window.layer == WindowLayer.Dialog || window is Dialog_NodeTree || window is Dialog_MessageBox))
                {
                    Find.WindowStack.TryRemove(window, false);
                }
            }
        }

        /// <summary>What the definition promises of the loaded map. Empty means it matches.</summary>
        public static List<string> CheckMap(Map map)
        {
            var problems = new List<string>();
            if (map == null)
            {
                problems.Add("there is no current map");
                return problems;
            }
            if (map.Size.x != MasterMap.MapSize || map.Size.z != MasterMap.MapSize)
            {
                problems.Add($"the map is {map.Size.x} by {map.Size.z}");
            }
            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned.ToList();
            if (colonists.Count == 0 || colonists.Any(p => !p.Drafted || !Pen.Contains(p.Position)))
            {
                problems.Add("the colonists are not drafted in the pen");
            }
            List<Pawn> others = map.mapPawns.AllPawnsSpawned.Where(p => !p.IsFreeColonist).ToList();
            if (others.Count > 0)
            {
                problems.Add($"{others.Count} pawn(s) besides the colonists: " + string.Join("; ", others.Take(10).Select(Describe)));
            }
            List<Thing> items = map.listerThings.AllThings.Where(t => t.def.category == ThingCategory.Item).ToList();
            if (items.Count > 0)
            {
                problems.Add("items on the map: " + string.Join(", ", items.Take(5).Select(Describe)));
            }
            List<IntVec3> bad = Field.Cells.Where(c => !c.Standable(map) || c.Roofed(map) || c.Fogged(map)
                || c.GetThingList(map).Count > 0).Take(5).ToList();
            if (bad.Count > 0)
            {
                problems.Add("the cleared field is not clear at " + string.Join("; ", bad.Select(c =>
                    $"{c} (standable {c.Standable(map)}, roofed {c.Roofed(map)}, fogged {c.Fogged(map)}, holds "
                    + string.Join("/", c.GetThingList(map).Select(t => t.def.defName)) + ")")));
            }
            foreach (string name in MasterMap.UnfinishedResearch)
            {
                if (DefDatabase<ResearchProjectDef>.GetNamed(name).IsFinished)
                {
                    problems.Add($"research {name} is finished");
                }
            }
            return problems;
        }
    }
}
