using System.Collections.Generic;
using System.Linq;
using RimWorld.Planet;
using Verse;

namespace AethericWonders
{
    /// <summary>Where a portal leads: the tile on the planet, and the spot on its map
    /// (specs/001-aether-portal/research.md, R3).</summary>
    public static class DestinationFinder
    {
        private const int RandomTries = 2000;
        private const int MinRoomCells = 600;

        /// <summary>Test seam: acts out a planet with nowhere to go.</summary>
        public static bool RejectEveryTile;

        /// <summary>A place on land where the game would let a colony settle, with nothing on it,
        /// from which a caravan can walk to the colony. The game also allows settling on sea ice,
        /// which floats on water.</summary>
        public static bool IsValid(PlanetTile home, PlanetTile tile)
        {
            return !RejectEveryTile
                && tile.Valid
                && tile != home
                && !Find.WorldObjects.AnyWorldObjectAt(tile)
                && !Find.WorldGrid[tile].WaterCovered
                && TileFinder.IsValidTileForNewSettlement(tile)
                && Find.WorldReachability.CanReach(home, tile);
        }

        /// <summary>A random destination on the colony's own planet layer. False if the whole layer
        /// has none.</summary>
        public static bool TryFindTile(PlanetTile home, out PlanetTile tile)
        {
            PlanetLayer layer = home.Layer;
            for (int i = 0; i < RandomTries; i++)
            {
                tile = layer[Rand.Range(0, layer.TilesCount)].tile;
                if (IsValid(home, tile))
                {
                    return true;
                }
            }
            List<PlanetTile> valid = new List<PlanetTile>();
            for (int i = 0; i < layer.TilesCount; i++)
            {
                PlanetTile candidate = layer[i].tile;
                if (IsValid(home, candidate))
                {
                    valid.Add(candidate);
                }
            }
            if (valid.TryRandomElement(out tile))
            {
                return true;
            }
            tile = PlanetTile.Invalid;
            return false;
        }

        /// <summary>Picks many destinations the way an opening does, without opening anything. The
        /// same seed gives the same tiles. Used by the tests.</summary>
        public static List<PlanetTile> Sample(PlanetTile home, int count, int seed)
        {
            List<PlanetTile> tiles = new List<PlanetTile>(count);
            Rand.PushState(seed);
            try
            {
                for (int i = 0; i < count; i++)
                {
                    if (TryFindTile(home, out PlanetTile tile))
                    {
                        tiles.Add(tile);
                    }
                }
            }
            finally
            {
                Rand.PopState();
            }
            return tiles;
        }

        /// <summary>The south-west cell of a free 2x2 area for the portal back, as near the middle
        /// of the map as there is one: standable, dry, unroofed, and in open land that reaches the
        /// map's edge.</summary>
        public static bool TryFindArrivalSpot(Map map, out IntVec3 spot)
        {
            foreach (IntVec3 cell in map.AllCells.OrderBy(c => c.DistanceToSquared(map.Center)))
            {
                if (IsArrivalSpot(cell, map))
                {
                    spot = cell;
                    return true;
                }
            }
            spot = IntVec3.Invalid;
            return false;
        }

        private static bool IsArrivalSpot(IntVec3 corner, Map map)
        {
            foreach (IntVec3 cell in new CellRect(corner.x, corner.z, 2, 2))
            {
                if (!cell.InBounds(map) || !cell.Standable(map) || cell.Roofed(map))
                {
                    return false;
                }
                TerrainDef terrain = cell.GetTerrain(map);
                if (terrain.IsWater || terrain.dangerous)
                {
                    return false;
                }
            }
            Room room = corner.GetRoom(map);
            return room != null && room.TouchesMapEdge && room.CellCount >= MinRoomCells;
        }
    }
}
