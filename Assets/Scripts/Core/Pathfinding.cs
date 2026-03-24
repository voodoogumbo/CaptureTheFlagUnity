using System.Collections.Generic;
using UnityEngine;

namespace CTF
{
    public struct TileCoord
    {
        public int row, col;
        public TileCoord(int r, int c) { row = r; col = c; }
        public override int GetHashCode() => row * 10000 + col;
        public override bool Equals(object obj) => obj is TileCoord t && t.row == row && t.col == col;
        public override string ToString() => $"({row},{col})";
    }

    public class MovementResult
    {
        public Dictionary<TileCoord, float> dist = new();
        public Dictionary<TileCoord, TileCoord?> prev = new();

        public bool CanReach(int r, int c) => dist.ContainsKey(new TileCoord(r, c));
        public float CostTo(int r, int c) => dist.TryGetValue(new TileCoord(r, c), out float d) ? d : float.MaxValue;
    }

    public static class Pathfinding
    {
        static readonly int[,] Dirs = { { -1, 0 }, { 1, 0 }, { 0, -1 }, { 0, 1 } };

        public static MovementResult GetMovementRange(Unit unit, TerrainType[,] map, int rows, int cols)
        {
            var result = new MovementResult();
            var start = new TileCoord(unit.row, unit.col);
            result.dist[start] = 0;
            result.prev[start] = null;

            // Simple priority queue (list-based Dijkstra)
            var queue = new List<(TileCoord pos, float cost)> { (start, 0) };

            while (queue.Count > 0)
            {
                // Find min cost
                int minIdx = 0;
                for (int i = 1; i < queue.Count; i++)
                    if (queue[i].cost < queue[minIdx].cost) minIdx = i;

                var (cur, curCost) = queue[minIdx];
                queue.RemoveAt(minIdx);

                if (curCost > result.CostTo(cur.row, cur.col)) continue;

                for (int d = 0; d < 4; d++)
                {
                    int nr = cur.row + Dirs[d, 0];
                    int nc = cur.col + Dirs[d, 1];
                    if (nr < 0 || nr >= rows || nc < 0 || nc >= cols) continue;

                    float moveCost = TerrainData.MoveCost[(int)map[nr, nc]];
                    if (moveCost >= float.MaxValue) continue;

                    float newCost = curCost + moveCost;
                    var next = new TileCoord(nr, nc);

                    if (newCost <= unit.mp && newCost < result.CostTo(nr, nc))
                    {
                        result.dist[next] = newCost;
                        result.prev[next] = cur;
                        queue.Add((next, newCost));
                    }
                }
            }

            return result;
        }

        public static List<TileCoord> ReconstructPath(MovementResult result, TileCoord start, TileCoord end)
        {
            var path = new List<TileCoord>();
            TileCoord? current = end;

            while (current.HasValue && !current.Value.Equals(start))
            {
                path.Insert(0, current.Value);
                if (result.prev.TryGetValue(current.Value, out var prev))
                    current = prev;
                else
                    break;
            }

            return path;
        }

        public static int ManhattanDist(int r1, int c1, int r2, int c2)
        {
            return Mathf.Abs(r1 - r2) + Mathf.Abs(c1 - c2);
        }
    }
}
