using UnityEngine;

namespace CTF
{
    public static class MapGenerator
    {
        public static TerrainType[,] Generate(int cols, int rows, int mid)
        {
            var map = new TerrainType[rows, cols];
            int half = mid;

            // Fill with grass
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    map[r, c] = TerrainType.Grass;

            // River at center (2 tiles wide on left side of midline)
            for (int r = 0; r < rows; r++)
            {
                if (half - 1 >= 0) map[r, half - 1] = TerrainType.Water;
                if (half - 2 >= 0) map[r, half - 2] = TerrainType.Water;
            }

            // Bridges - evenly spaced
            int numBridges = Mathf.Max(3, rows / 5);
            float bridgeSpacing = (float)rows / (numBridges + 1);
            for (int i = 1; i <= numBridges; i++)
            {
                int br = Mathf.FloorToInt(i * bridgeSpacing);
                if (br >= 0 && br < rows)
                {
                    if (half - 1 >= 0) map[br, half - 1] = TerrainType.Bridge;
                    if (half - 2 >= 0) map[br, half - 2] = TerrainType.Bridge;
                }
            }

            // Randomly remove one bridge
            if (numBridges > 1)
            {
                int removeBridge = 1 + Random.Range(0, numBridges);
                int removeRow = Mathf.FloorToInt(removeBridge * bridgeSpacing);
                if (removeRow >= 0 && removeRow < rows)
                {
                    if (half - 1 >= 0) map[removeRow, half - 1] = TerrainType.Water;
                    if (half - 2 >= 0) map[removeRow, half - 2] = TerrainType.Water;
                }
            }

            // Generate left half procedurally, then mirror
            int area = half * rows;

            // Forest clusters
            int numForests = area / 28;
            for (int i = 0; i < numForests; i++)
            {
                int fr = Random.Range(0, rows);
                int fc = Random.Range(0, half - 3);
                int fw = 1 + Random.Range(0, 3);
                int fh = 1 + Random.Range(0, 3);
                for (int dr = 0; dr < fh; dr++)
                    for (int dc = 0; dc < fw; dc++)
                    {
                        int rr = fr + dr, cc = fc + dc;
                        if (rr >= 0 && rr < rows && cc >= 0 && cc < half - 2)
                            if (map[rr, cc] == TerrainType.Grass)
                                map[rr, cc] = TerrainType.Forest;
                    }
            }

            // Rock formations
            int numRocks = area / 45;
            for (int i = 0; i < numRocks; i++)
            {
                int rr = Random.Range(0, rows);
                int rc = Random.Range(0, half - 3);
                if (map[rr, rc] == TerrainType.Grass)
                    map[rr, rc] = TerrainType.Rock;
                if (Random.value < 0.4f)
                {
                    int adjR = rr + (Random.value < 0.5f ? 0 : 1);
                    int adjC = rc + (Random.value < 0.5f ? 0 : 1);
                    if (adjR < rows && adjC < half - 2 && map[adjR, adjC] == TerrainType.Grass)
                        map[adjR, adjC] = TerrainType.Rock;
                }
            }

            // Horizontal paths
            int numHPaths = Mathf.Max(1, rows / 8);
            for (int i = 0; i < numHPaths; i++)
            {
                int pr = rows * (i + 1) / (numHPaths + 1);
                for (int c = 0; c < half - 2; c++)
                    if (map[pr, c] == TerrainType.Grass || map[pr, c] == TerrainType.Mud)
                        map[pr, c] = TerrainType.Path;
            }

            // Vertical paths
            int numVPaths = Mathf.Max(1, half / 7);
            for (int i = 0; i < numVPaths; i++)
            {
                int pc = half * (i + 1) / (numVPaths + 1);
                for (int r = 2; r < rows - 2; r++)
                    if (map[r, pc] == TerrainType.Grass || map[r, pc] == TerrainType.Mud)
                        map[r, pc] = TerrainType.Path;
            }

            // Mud patches
            int numMud = area / 55;
            for (int i = 0; i < numMud; i++)
            {
                int mr = Random.Range(0, rows);
                int mc = Random.Range(0, half - 3);
                if (map[mr, mc] == TerrainType.Grass) map[mr, mc] = TerrainType.Mud;
                if (mc + 1 < half - 2 && map[mr, mc + 1] == TerrainType.Grass)
                    map[mr, mc + 1] = TerrainType.Mud;
            }

            // Mirror left to right
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < half; c++)
                    map[r, cols - 1 - c] = map[r, c];

            return map;
        }
    }
}
