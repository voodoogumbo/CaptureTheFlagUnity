using System.Collections.Generic;
using UnityEngine;

namespace CTF
{
    public static class FogOfWar
    {
        public static bool[,] ComputeVisibility(Team team, List<Unit> characters,
                                                  TerrainType[,] map, int rows, int cols, int mid)
        {
            var visible = new bool[rows, cols];

            // Own territory always visible
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    if (team == Team.Blue && c < mid)
                        visible[r, c] = true;
                    else if (team == Team.Red && c >= mid)
                        visible[r, c] = true;
                }

            // Characters reveal tiles within vision range
            foreach (var ch in characters)
            {
                if (ch.team != team || ch.captured) continue;

                int v = ch.vision;
                for (int dr = -v; dr <= v; dr++)
                    for (int dc = -v; dc <= v; dc++)
                    {
                        int nr = ch.row + dr;
                        int nc = ch.col + dc;
                        if (nr < 0 || nr >= rows || nc < 0 || nc >= cols) continue;
                        if (Mathf.Sqrt(dr * dr + dc * dc) > v) continue;
                        if (HasLineOfSight(ch.row, ch.col, nr, nc, map, rows, cols))
                            visible[nr, nc] = true;
                    }
            }

            return visible;
        }

        public static bool HasLineOfSight(int r1, int c1, int r2, int c2,
                                            TerrainType[,] map, int rows, int cols)
        {
            int dr = Mathf.Abs(r2 - r1);
            int dc = Mathf.Abs(c2 - c1);
            int sr = r1 < r2 ? 1 : -1;
            int sc = c1 < c2 ? 1 : -1;
            int err = dr - dc;
            int r = r1, c = c1;

            while (true)
            {
                if ((r != r1 || c != c1) && (r != r2 || c != c2))
                {
                    if (r >= 0 && r < rows && c >= 0 && c < cols)
                        if (!TerrainData.SeeThrough[(int)map[r, c]])
                            return false;
                }
                if (r == r2 && c == c2) break;
                int e2 = 2 * err;
                if (e2 > -dc) { err -= dc; r += sr; }
                if (e2 < dr) { err += dr; c += sc; }
            }
            return true;
        }
    }
}
