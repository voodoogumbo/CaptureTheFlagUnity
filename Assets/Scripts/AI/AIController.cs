using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CTF
{
    public class AIController : MonoBehaviour
    {
        GameManager gm => GameManager.Instance;

        // --- Placement ---
        public Vector2Int ChooseFlagPosition()
        {
            int limit = gm.GetPlacementLimit();
            int zoneStart = gm.cols - limit;
            int bestR = gm.rows / 2;
            int bestC = (zoneStart + gm.cols) / 2;

            for (int i = 0; i < 50; i++)
            {
                int r = bestR + Random.Range(-3, 4);
                int c = bestC + Random.Range(-2, 3);
                if (r >= 0 && r < gm.rows && c >= zoneStart && c < gm.cols)
                    if (TerrainData.IsWalkable(gm.map[r, c]))
                        return new Vector2Int(c, r);
            }
            return new Vector2Int(bestC, bestR);
        }

        public List<Vector2Int> ChooseCharacterPositions()
        {
            var positions = new List<Vector2Int>();
            int limit = gm.GetPlacementLimit();
            int zoneStart = gm.cols - limit;
            var flagP = gm.flagPos[(int)Team.Red];

            for (int i = 0; i < Roles.Count; i++)
            {
                var role = Roles.All[i];
                bool placed = false;

                for (int attempt = 0; attempt < 100 && !placed; attempt++)
                {
                    int r, c;
                    switch (role.id)
                    {
                        case "guard":
                        case "brute":
                            r = flagP.y + Random.Range(-2, 3);
                            c = flagP.x + Random.Range(-2, 3);
                            break;
                        case "runner":
                        case "scout":
                        case "assassin":
                            r = Random.Range(0, gm.rows);
                            c = zoneStart + Random.Range(0, Mathf.Min(4, limit));
                            break;
                        case "sneaker":
                            r = Random.value < 0.5f ? Random.Range(0, 4) : gm.rows - 1 - Random.Range(0, 4);
                            c = zoneStart + Random.Range(0, limit);
                            break;
                        default:
                            r = Random.Range(0, gm.rows);
                            c = zoneStart + Random.Range(0, limit);
                            break;
                    }

                    if (r < 0 || r >= gm.rows || c < zoneStart || c >= gm.cols) continue;
                    if (!TerrainData.IsWalkable(gm.map[r, c])) continue;
                    if (c == flagP.x && r == flagP.y) continue;

                    bool occupied = false;
                    foreach (var p in positions)
                        if (p.x == c && p.y == r) { occupied = true; break; }
                    if (occupied) continue;

                    positions.Add(new Vector2Int(c, r));
                    placed = true;
                }

                if (!placed)
                {
                    // Fallback
                    for (int r = 0; r < gm.rows && !placed; r++)
                        for (int c = zoneStart; c < gm.cols && !placed; c++)
                        {
                            if (!TerrainData.IsWalkable(gm.map[r, c])) continue;
                            if (c == flagP.x && r == flagP.y) continue;
                            bool occ = false;
                            foreach (var p in positions)
                                if (p.x == c && p.y == r) { occ = true; break; }
                            if (!occ) { positions.Add(new Vector2Int(c, r)); placed = true; }
                        }
                }
            }
            return positions;
        }

        // --- AI Turn ---
        public IEnumerator ExecuteAITurn()
        {
            yield return new WaitForSeconds(0.3f);

            var units = gm.characters.FindAll(ch => ch.team == Team.Red && !ch.captured && ch.mp > 0);
            units.Sort((a, b) =>
            {
                if (a.hasFlag && !b.hasFlag) return -1;
                if (b.hasFlag && !a.hasFlag) return 1;
                var p = new Dictionary<string, int> {
                    {"runner",0},{"scout",1},{"sneaker",2},{"assassin",3},
                    {"captain",4},{"medic",5},{"tracker",6},{"guard",7},{"brute",8}
                };
                int pa = p.ContainsKey(a.role.id) ? p[a.role.id] : 5;
                int pb = p.ContainsKey(b.role.id) ? p[b.role.id] : 5;
                return pa.CompareTo(pb);
            });

            foreach (var unit in units)
            {
                if (unit.captured || unit.mp <= 0) continue;

                var move = DecideMove(unit);
                if (move.HasValue)
                {
                    gm.MoveUnit(unit, move.Value.y, move.Value.x);
                    // Wait for animation to complete
                    yield return new WaitUntil(() => gm.state != GameState.Animating);
                    if (gm.state == GameState.GameOver) yield break;
                }

                yield return new WaitForSeconds(0.2f);
            }

            gm.EndAITurn();
        }

        // --- Decision Making ---
        Vector2Int? DecideMove(Unit unit)
        {
            var range = Pathfinding.GetMovementRange(unit, gm.map, gm.rows, gm.cols);
            var candidates = new List<TileCoord>();
            foreach (var kvp in range.dist)
                if (!kvp.Key.Equals(new TileCoord(unit.row, unit.col)))
                    candidates.Add(kvp.Key);

            if (candidates.Count == 0) return null;

            if (unit.hasFlag)
                return WithFlag(unit, candidates);

            string role = unit.role.id;
            int agTurn = gm.turn;
            bool guardsGoOffense = agTurn >= 6;
            bool allOut = agTurn >= 12;

            // Check if our flag is taken
            bool ourFlagTaken = gm.characters.Exists(ch => ch.team != unit.team && ch.hasFlag);
            if (ourFlagTaken && (role == "guard" || role == "captain" || role == "brute" || role == "assassin"))
                return Intercept(unit, candidates);

            return role switch
            {
                "runner" or "scout" => Offensive(unit, candidates),
                "guard" => allOut ? Offensive(unit, candidates)
                         : guardsGoOffense ? Balanced(unit, candidates)
                         : Defensive(unit, candidates),
                "brute" => allOut ? Balanced(unit, candidates) : Defensive(unit, candidates),
                "sneaker" => Sneaky(unit, candidates),
                "assassin" => Assassin(unit, candidates),
                "captain" => Offensive(unit, candidates),
                "medic" => Balanced(unit, candidates),
                "tracker" => guardsGoOffense ? Offensive(unit, candidates) : Tracker(unit, candidates),
                _ => Offensive(unit, candidates),
            };
        }

        Vector2Int? BestCandidate(List<TileCoord> candidates, System.Func<TileCoord, float> scorer)
        {
            TileCoord? best = null;
            float bestScore = float.MinValue;
            foreach (var c in candidates)
            {
                float s = scorer(c);
                if (s > bestScore) { bestScore = s; best = c; }
            }
            return best.HasValue ? new Vector2Int(best.Value.col, best.Value.row) : null;
        }

        // --- Strategies ---
        Vector2Int? WithFlag(Unit unit, List<TileCoord> candidates)
        {
            var home = gm.flagPos[(int)Team.Red];
            return BestCandidate(candidates, c =>
            {
                float s = 0;
                if (CountNearbyEnemies(c.row, c.col, unit.team, 2) > 0) s -= 50;
                s -= Pathfinding.ManhattanDist(c.row, c.col, home.y, home.x) * 10;
                return s;
            });
        }

        Vector2Int? Offensive(Unit unit, List<TileCoord> candidates)
        {
            var fp = gm.flagPos[(int)Team.Blue];
            return BestCandidate(candidates, c =>
            {
                float s = -Pathfinding.ManhattanDist(c.row, c.col, fp.y, fp.x) * 10f;
                if (c.col < gm.mid) s += 20;
                if (GetEnemyAt(c.row, c.col, unit.team) != null) s += 100;
                if (c.col < gm.mid) s -= CountNearbyEnemies(c.row, c.col, unit.team, 2) * 15;
                if (gm.map[c.row, c.col] == TerrainType.Forest) s += 5;
                if (c.row == fp.y && c.col == fp.x && !gm.flagPickedUp[(int)Team.Blue]) s += 500;
                return s;
            });
        }

        Vector2Int? Defensive(Unit unit, List<TileCoord> candidates)
        {
            var fp = gm.flagPos[(int)Team.Red];
            int patrol = 3 + gm.turn / 4;
            return BestCandidate(candidates, c =>
            {
                float s = 0;
                int d = Pathfinding.ManhattanDist(c.row, c.col, fp.y, fp.x);
                if (d <= patrol) { s += 20; if (d >= 2 && d <= 4) s += 10; }
                else s -= (d - patrol) * 5;
                if (GetEnemyAt(c.row, c.col, unit.team) != null) s += 300;
                var enemy = ClosestEnemy(c.row, c.col, unit.team);
                if (enemy != null && enemy.col >= gm.mid)
                    s -= Pathfinding.ManhattanDist(c.row, c.col, enemy.row, enemy.col) * 12 - 50;
                if (c.col >= gm.mid) s += 10;
                if (gm.map[c.row, c.col] == TerrainType.Forest) s += 8;
                s += Random.value * 6;
                return s;
            });
        }

        Vector2Int? Sneaky(Unit unit, List<TileCoord> candidates)
        {
            var fp = gm.flagPos[(int)Team.Blue];
            return BestCandidate(candidates, c =>
            {
                float s = -Pathfinding.ManhattanDist(c.row, c.col, fp.y, fp.x) * 8;
                if (gm.map[c.row, c.col] == TerrainType.Forest) s += 35;
                if (gm.map[c.row, c.col] == TerrainType.Grass) s -= 5;
                if (gm.map[c.row, c.col] == TerrainType.Path) s -= 8;
                // Direction bias
                if (fp.x < unit.col && c.col < unit.col) s += 10;
                if (fp.x > unit.col && c.col > unit.col) s += 10;
                if (fp.x < unit.col && c.col > unit.col) s -= 15;
                if (fp.x > unit.col && c.col < unit.col) s -= 15;
                s -= CountNearbyEnemies(c.row, c.col, unit.team, 3) * 25;
                if (c.row == fp.y && c.col == fp.x && !gm.flagPickedUp[(int)Team.Blue]) s += 500;
                s += Random.value * 4;
                return s;
            });
        }

        Vector2Int? Assassin(Unit unit, List<TileCoord> candidates)
        {
            var fp = gm.flagPos[(int)Team.Blue];
            return BestCandidate(candidates, c =>
            {
                float s = 0;
                if (GetEnemyAt(c.row, c.col, unit.team) != null) s += 400;
                var enemy = ClosestEnemy(c.row, c.col, unit.team);
                if (enemy != null) s -= Pathfinding.ManhattanDist(c.row, c.col, enemy.row, enemy.col) * 12;
                if (c.col < gm.mid) s += 30;
                if (gm.map[c.row, c.col] == TerrainType.Forest) s += 15;
                s -= CountNearbyEnemies(c.row, c.col, unit.team, 2) * 20;
                s -= Pathfinding.ManhattanDist(c.row, c.col, fp.y, fp.x) * 3;
                return s;
            });
        }

        Vector2Int? Balanced(Unit unit, List<TileCoord> candidates)
        {
            int captured = gm.characters.FindAll(ch => ch.team == unit.team && ch.captured).Count;
            if (captured >= 2) return FreeAllies(unit, candidates);
            return Offensive(unit, candidates);
        }

        Vector2Int? Tracker(Unit unit, List<TileCoord> candidates)
        {
            int midRow = gm.rows / 2;
            return BestCandidate(candidates, c =>
            {
                float s = -Mathf.Abs(c.col - gm.mid) * 3 - Mathf.Abs(c.row - midRow) * 2;
                if (gm.map[c.row, c.col] == TerrainType.Grass || gm.map[c.row, c.col] == TerrainType.Path) s += 10;
                if (GetEnemyAt(c.row, c.col, unit.team) != null) s += 150;
                return s;
            });
        }

        Vector2Int? Intercept(Unit unit, List<TileCoord> candidates)
        {
            Unit carrier = gm.characters.Find(ch => ch.team != unit.team && ch.hasFlag);
            if (carrier == null) return Defensive(unit, candidates);
            return BestCandidate(candidates, c =>
            {
                if (c.row == carrier.row && c.col == carrier.col) return 10000;
                return -Pathfinding.ManhattanDist(c.row, c.col, carrier.row, carrier.col) * 10;
            });
        }

        Vector2Int? FreeAllies(Unit unit, List<TileCoord> candidates)
        {
            var jail = gm.jailPos[(int)(unit.team == Team.Blue ? Team.Red : Team.Blue)];
            return BestCandidate(candidates, c =>
                -Pathfinding.ManhattanDist(c.row, c.col, jail.y, jail.x) * 10);
        }

        // --- Helpers ---
        Unit GetEnemyAt(int r, int c, Team myTeam)
        {
            foreach (var ch in gm.characters)
                if (ch.team != myTeam && !ch.captured && ch.row == r && ch.col == c)
                    return ch;
            return null;
        }

        int CountNearbyEnemies(int r, int c, Team myTeam, int range)
        {
            int count = 0;
            foreach (var ch in gm.characters)
                if (ch.team != myTeam && !ch.captured && Pathfinding.ManhattanDist(r, c, ch.row, ch.col) <= range)
                    count++;
            return count;
        }

        Unit ClosestEnemy(int r, int c, Team myTeam)
        {
            Unit closest = null;
            int best = int.MaxValue;
            foreach (var ch in gm.characters)
            {
                if (ch.team == myTeam || ch.captured) continue;
                int d = Pathfinding.ManhattanDist(r, c, ch.row, ch.col);
                if (d < best) { best = d; closest = ch; }
            }
            return closest;
        }
    }
}
