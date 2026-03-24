using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CTF
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Board Settings")]
        public int tileSize = 32;

        // Dynamic sizing
        public int cols { get; private set; }
        public int rows { get; private set; }
        public int mid { get; private set; }

        // Game state
        public GameState state { get; set; }
        public int turn { get; set; }
        public TerrainType[,] map { get; private set; }
        public List<Unit> characters { get; private set; } = new();
        public bool[,] visibility { get; set; }
        public Vector2Int[] flagPos { get; set; } = new Vector2Int[2]; // per team
        public bool[] flagPickedUp { get; set; } = new bool[2];
        public Vector2Int?[] flagDropped { get; set; } = new Vector2Int?[2];
        public Vector2Int[] jailPos { get; set; } = new Vector2Int[2];
        public Unit selectedUnit { get; set; }
        public MovementResult movementRange { get; set; }
        public Team? winner { get; set; }
        public int setupCharIndex { get; set; }

        // References to other components (assigned in Inspector or found at runtime)
        public BoardRenderer boardRenderer;
        public UIController uiController;
        public AIController aiController;
        public AudioManager audioManager;

        // Events
        public System.Action<string, string> OnLogMessage;
        public System.Action OnStateChanged;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            NewGame();
        }

        public int GetPlacementLimit()
        {
            return Mathf.Max(5, mid / 3);
        }

        public void NewGame()
        {
            // Compute board size from screen
            cols = Screen.width / tileSize;
            rows = Screen.height / tileSize;
            if (cols % 2 != 0) cols--;
            mid = cols / 2;
            if (cols < 20) cols = 20;
            if (rows < 12) rows = 12;
            mid = cols / 2;

            // Generate map
            map = MapGenerator.Generate(cols, rows, mid);

            // Reset state
            characters.Clear();
            selectedUnit = null;
            movementRange = null;
            state = GameState.SetupFlag;
            setupCharIndex = 0;
            turn = 1;
            flagPos = new Vector2Int[2];
            flagPickedUp = new[] { false, false };
            flagDropped = new Vector2Int?[2];
            winner = null;

            jailPos[0] = new Vector2Int(1, 1);
            jailPos[1] = new Vector2Int(cols - 2, 1);

            // Initial visibility (blue side visible)
            visibility = new bool[rows, cols];
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    visibility[r, c] = c < mid;

            Log("Place your FLAG on Blue territory.", "system");
            OnStateChanged?.Invoke();
            boardRenderer?.RenderBoard();
        }

        // --- Turn Management ---
        public void EndPlayerTurn()
        {
            if (state != GameState.PlayerTurn) return;

            state = GameState.AITurn;
            audioManager?.PlayTurnChange();
            Log("Red team's turn...", "red");
            OnStateChanged?.Invoke();

            StartCoroutine(aiController.ExecuteAITurn());
        }

        public void EndAITurn()
        {
            turn++;
            state = GameState.PlayerTurn;

            foreach (var ch in characters)
                ch.ResetMp();

            visibility = FogOfWar.ComputeVisibility(Team.Blue, characters, map, rows, cols, mid);

            audioManager?.PlayTurnChange();
            Log($"Turn {turn} - Blue team's turn.", "blue");
            selectedUnit = null;
            movementRange = null;
            OnStateChanged?.Invoke();
            boardRenderer?.RenderBoard();
        }

        // --- Setup Phase ---
        public void PlaceFlag(int row, int col)
        {
            flagPos[(int)Team.Blue] = new Vector2Int(col, row);
            Log("Blue flag placed!", "blue");

            state = GameState.SetupChars;
            setupCharIndex = 0;
            Log($"Place your {Roles.All[0].displayName}.", "blue");
            OnStateChanged?.Invoke();
            boardRenderer?.RenderBoard();
        }

        public void PlaceCharacter(int row, int col)
        {
            var unit = new Unit(Team.Blue, setupCharIndex, row, col);
            characters.Add(unit);
            Log($"Placed {unit.role.displayName} at ({col}, {row}).", "blue");

            setupCharIndex++;

            if (setupCharIndex < Roles.Count)
            {
                Log($"Place your {Roles.All[setupCharIndex].displayName}.", "blue");
                OnStateChanged?.Invoke();
            }
            else
            {
                FinishSetup();
            }
            boardRenderer?.RenderBoard();
        }

        void FinishSetup()
        {
            // AI places flag and characters
            var aiFlag = aiController.ChooseFlagPosition();
            flagPos[(int)Team.Red] = aiFlag;
            Log("Red team placed their flag.", "red");

            var aiPositions = aiController.ChooseCharacterPositions();
            for (int i = 0; i < Roles.Count; i++)
            {
                var pos = aiPositions[i];
                characters.Add(new Unit(Team.Red, i, pos.y, pos.x));
            }
            Log("Red team deployed their forces.", "red");

            state = GameState.PlayerTurn;
            visibility = FogOfWar.ComputeVisibility(Team.Blue, characters, map, rows, cols, mid);

            Log("GAME ON! Capture the enemy flag and bring it to your side!", "system");
            Log("Turn 1 - Blue team's turn.", "blue");
            OnStateChanged?.Invoke();
            boardRenderer?.RenderBoard();
        }

        // --- Movement ---
        public void MoveUnit(Unit unit, int destRow, int destCol)
        {
            var range = Pathfinding.GetMovementRange(unit, map, rows, cols);
            var dest = new TileCoord(destRow, destCol);

            if (!range.CanReach(destRow, destCol)) return;

            var path = Pathfinding.ReconstructPath(range,
                new TileCoord(unit.row, unit.col), dest);
            float cost = range.CostTo(destRow, destCol);

            if (path.Count == 0) return;

            StartCoroutine(AnimateMovement(unit, path, cost));
        }

        IEnumerator AnimateMovement(Unit unit, List<TileCoord> path, float cost)
        {
            state = GameState.Animating;

            foreach (var step in path)
            {
                unit.row = step.row;
                unit.col = step.col;
                audioManager?.PlayMove();

                if (unit.team == Team.Blue)
                    visibility = FogOfWar.ComputeVisibility(Team.Blue, characters, map, rows, cols, mid);

                boardRenderer?.RenderBoard();
                yield return new WaitForSeconds(0.06f);
            }

            unit.mp -= cost;
            if (unit.mp < 0) unit.mp = 0;

            // Game events
            CheckCapture(unit);
            CheckFlagPickup(unit);
            CheckFlagScore(unit);
            CheckJailBreak(unit);

            visibility = FogOfWar.ComputeVisibility(Team.Blue, characters, map, rows, cols, mid);

            if (state != GameState.GameOver)
            {
                // Restore turn state
                state = turn > 0 && characters.Exists(c => c.team == Team.Red && !c.captured)
                    ? (unit.team == Team.Blue ? GameState.PlayerTurn : GameState.AITurn)
                    : GameState.PlayerTurn;
            }

            if (selectedUnit == unit && unit.mp > 0)
                movementRange = Pathfinding.GetMovementRange(unit, map, rows, cols);
            else
            {
                movementRange = null;
                if (unit.mp <= 0) selectedUnit = null;
            }

            OnStateChanged?.Invoke();
            boardRenderer?.RenderBoard();
        }

        // --- Capture ---
        void CheckCapture(Unit mover)
        {
            for (int i = characters.Count - 1; i >= 0; i--)
            {
                var other = characters[i];
                if (other.team == mover.team || other.captured) continue;
                if (other.row != mover.row || other.col != mover.col) continue;

                if (mover.IsOnOwnSide(mid) || mover.role.canCaptureAnywhere)
                {
                    if (Random.value < other.evasion)
                    {
                        Log($"{other.role.displayName} evaded capture!", other.team == Team.Blue ? "blue" : "red");
                        audioManager?.PlayEvasion();
                        PushAway(other, mover);
                    }
                    else
                    {
                        CaptureUnit(other, mover);
                    }
                }
            }
        }

        void CaptureUnit(Unit victim, Unit captor)
        {
            audioManager?.PlayCapture();
            victim.captured = true;

            if (victim.hasFlag)
            {
                victim.hasFlag = false;
                Team flagTeam = victim.team == Team.Blue ? Team.Red : Team.Blue;
                flagDropped[(int)flagTeam] = new Vector2Int(victim.col, victim.row);
                Log($"{victim.role.displayName} dropped the flag!", "system");
            }

            var jail = jailPos[(int)captor.team];
            victim.row = jail.y;
            victim.col = jail.x;

            string teamName = captor.team == Team.Blue ? "Blue" : "Red";
            string victimTeam = victim.team == Team.Blue ? "Blue" : "Red";
            Log($"{teamName} {captor.role.displayName} captured {victimTeam} {victim.role.displayName}!", "system");
        }

        void PushAway(Unit unit, Unit threat)
        {
            int[,] dirs = { { -1, 0 }, { 1, 0 }, { 0, -1 }, { 0, 1 } };
            int bestR = -1, bestC = -1;
            int bestDist = 0;

            for (int d = 0; d < 4; d++)
            {
                int nr = unit.row + dirs[d, 0];
                int nc = unit.col + dirs[d, 1];
                if (nr < 0 || nr >= rows || nc < 0 || nc >= cols) continue;
                if (!TerrainData.IsWalkable(map[nr, nc])) continue;

                int dist = Pathfinding.ManhattanDist(nr, nc, threat.row, threat.col);
                if (dist > bestDist) { bestDist = dist; bestR = nr; bestC = nc; }
            }

            if (bestR >= 0) { unit.row = bestR; unit.col = bestC; }
        }

        // --- Flags ---
        void CheckFlagPickup(Unit mover)
        {
            Team enemyTeam = mover.team == Team.Blue ? Team.Red : Team.Blue;
            var fp = flagPos[(int)enemyTeam];

            if (!flagPickedUp[(int)enemyTeam] && flagDropped[(int)enemyTeam] == null &&
                mover.row == fp.y && mover.col == fp.x)
            {
                mover.hasFlag = true;
                flagPickedUp[(int)enemyTeam] = true;
                audioManager?.PlayFlagPickup();
                string eName = enemyTeam == Team.Blue ? "Blue" : "Red";
                string mName = mover.team == Team.Blue ? "Blue" : "Red";
                Log($"{mName} {mover.role.displayName} grabbed the {eName} flag!", "system");
            }

            if (flagDropped[(int)enemyTeam] is Vector2Int dropped &&
                mover.row == dropped.y && mover.col == dropped.x)
            {
                mover.hasFlag = true;
                flagDropped[(int)enemyTeam] = null;
                audioManager?.PlayFlagPickup();
                Log($"{mover.role.displayName} picked up the dropped flag!", "system");
            }

            Team ownTeam = mover.team;
            if (flagDropped[(int)ownTeam] is Vector2Int ownDropped &&
                mover.row == ownDropped.y && mover.col == ownDropped.x)
            {
                flagDropped[(int)ownTeam] = null;
                flagPickedUp[(int)ownTeam] = false;
                Log($"{mover.role.displayName} returned their flag!", "system");
            }
        }

        void CheckFlagScore(Unit mover)
        {
            if (!mover.hasFlag) return;
            if (!mover.IsOnOwnSide(mid)) return;

            mover.hasFlag = false;
            Team enemyTeam = mover.team == Team.Blue ? Team.Red : Team.Blue;
            flagPickedUp[(int)enemyTeam] = false;

            winner = mover.team;
            state = GameState.GameOver;
            audioManager?.PlayFlagScore();
            string teamName = mover.team == Team.Blue ? "Blue" : "Red";
            Log($"{teamName} WINS! {mover.role.displayName} captured the flag!", "system");
        }

        void CheckJailBreak(Unit mover)
        {
            Team enemyJailTeam = mover.team == Team.Blue ? Team.Red : Team.Blue;
            var jail = jailPos[(int)enemyJailTeam];

            if (Pathfinding.ManhattanDist(mover.row, mover.col, jail.y, jail.x) <= 1)
            {
                bool anyFreed = false;
                foreach (var ch in characters)
                {
                    if (ch.team == mover.team && ch.captured)
                    {
                        ch.captured = false;
                        ch.mp = 0;
                        ch.row = mover.row;
                        ch.col = mover.col;
                        anyFreed = true;
                        string tName = mover.team == Team.Blue ? "blue" : "red";
                        Log($"{mover.role.displayName} freed {ch.role.displayName}!", tName);
                    }
                }
                if (anyFreed) audioManager?.PlayJailbreak();
            }
        }

        // --- Helpers ---
        public Unit GetUnitAt(int row, int col, Team? team = null)
        {
            foreach (var ch in characters)
            {
                if (ch.captured) continue;
                if (ch.row == row && ch.col == col)
                    if (team == null || ch.team == team.Value)
                        return ch;
            }
            return null;
        }

        public void Log(string msg, string type)
        {
            OnLogMessage?.Invoke(msg, type);
        }
    }
}
