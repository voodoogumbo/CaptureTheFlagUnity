using UnityEngine;

namespace CTF
{
    public class InputHandler : MonoBehaviour
    {
        GameManager gm => GameManager.Instance;

        void Update()
        {
            HandleKeyboard();
            HandleMouse();
        }

        void HandleMouse()
        {
            if (!Input.GetMouseButtonDown(0)) return;

            int S = gm.tileSize;
            Vector3 mouse = Input.mousePosition;
            // Convert screen coords (origin bottom-left) to tile coords (origin top-left)
            int col = (int)(mouse.x / S);
            int row = (int)((Screen.height - mouse.y) / S);

            if (row < 0 || row >= gm.rows || col < 0 || col >= gm.cols) return;

            // Ignore clicks on HUD area (top 36px)
            if (mouse.y > Screen.height - 36) return;

            // Setup phase
            if (gm.state == GameState.SetupFlag)
            {
                int limit = gm.GetPlacementLimit();
                if (col >= limit)
                {
                    gm.Log("Place in the deployment zone!", "system");
                    return;
                }
                if (!TerrainData.IsWalkable(gm.map[row, col]))
                {
                    gm.Log("Can't place on impassable terrain!", "system");
                    return;
                }
                gm.PlaceFlag(row, col);
                return;
            }

            if (gm.state == GameState.SetupChars)
            {
                int limit = gm.GetPlacementLimit();
                if (col >= limit)
                {
                    gm.Log("Place in the deployment zone!", "system");
                    return;
                }
                if (!TerrainData.IsWalkable(gm.map[row, col]))
                {
                    gm.Log("Can't place on impassable terrain!", "system");
                    return;
                }
                // Check not on flag
                var fp = gm.flagPos[(int)Team.Blue];
                if (row == fp.y && col == fp.x)
                {
                    gm.Log("Can't place on your flag!", "system");
                    return;
                }
                // Check not occupied
                if (gm.GetUnitAt(row, col) != null)
                {
                    gm.Log("Tile already occupied!", "system");
                    return;
                }
                gm.PlaceCharacter(row, col);
                return;
            }

            if (gm.state != GameState.PlayerTurn) return;

            // Select blue character
            var clicked = gm.GetUnitAt(row, col, Team.Blue);
            if (clicked != null && !clicked.captured)
            {
                gm.selectedUnit = clicked;
                if (clicked.mp > 0)
                    gm.movementRange = Pathfinding.GetMovementRange(clicked, gm.map, gm.rows, gm.cols);
                else
                    gm.movementRange = null;
                gm.OnStateChanged?.Invoke();
                gm.boardRenderer?.RenderBoard();
                return;
            }

            // Move selected character
            if (gm.selectedUnit != null && gm.movementRange != null)
            {
                if (gm.movementRange.CanReach(row, col))
                {
                    gm.MoveUnit(gm.selectedUnit, row, col);
                }
            }
        }

        void HandleKeyboard()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                gm.selectedUnit = null;
                gm.movementRange = null;
                gm.OnStateChanged?.Invoke();
            }

            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return))
            {
                if (gm.state == GameState.PlayerTurn)
                    gm.EndPlayerTurn();
            }

            // Number keys 1-9 to select characters
            for (int i = 0; i < 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    if (gm.state != GameState.PlayerTurn) break;
                    var blues = gm.characters.FindAll(ch => ch.team == Team.Blue && !ch.captured);
                    if (i < blues.Count)
                    {
                        gm.selectedUnit = blues[i];
                        if (blues[i].mp > 0)
                            gm.movementRange = Pathfinding.GetMovementRange(blues[i], gm.map, gm.rows, gm.cols);
                        else
                            gm.movementRange = null;
                        gm.OnStateChanged?.Invoke();
                    }
                    break;
                }
            }
        }
    }
}
