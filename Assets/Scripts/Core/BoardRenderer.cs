using System.Collections.Generic;
using UnityEngine;

namespace CTF
{
    /// <summary>
    /// Renders the game board using Unity's immediate-mode drawing (OnGUI)
    /// as a starting point. Can be replaced with Tilemap/Sprite rendering later.
    /// </summary>
    public class BoardRenderer : MonoBehaviour
    {
        GameManager gm => GameManager.Instance;

        // Tile colors
        static readonly Color GrassColor = new(0.23f, 0.49f, 0.27f);
        static readonly Color ForestColor = new(0.15f, 0.33f, 0.15f);
        static readonly Color WaterColor = new(0.13f, 0.33f, 0.67f);
        static readonly Color RockColor = new(0.4f, 0.4f, 0.4f);
        static readonly Color PathColor = new(0.55f, 0.45f, 0.33f);
        static readonly Color MudColor = new(0.35f, 0.29f, 0.16f);
        static readonly Color BridgeColor = new(0.55f, 0.41f, 0.08f);
        static readonly Color FogColor = new(0.04f, 0.04f, 0.12f, 0.7f);
        static readonly Color BlueTint = new(0.27f, 0.53f, 1f, 0.05f);
        static readonly Color RedTint = new(1f, 0.27f, 0.27f, 0.05f);
        static readonly Color MoveHighlight = new(0.27f, 0.78f, 1f, 0.25f);
        static readonly Color MidlineColor = new(1f, 1f, 1f, 0.2f);

        Texture2D pixel;
        Camera cam;

        void Awake()
        {
            pixel = new Texture2D(1, 1);
            pixel.SetPixel(0, 0, Color.white);
            pixel.Apply();
        }

        void Start()
        {
            cam = Camera.main;
        }

        public void RenderBoard()
        {
            // Triggers OnGUI redraw
        }

        void OnGUI()
        {
            if (gm == null || gm.map == null) return;

            int S = gm.tileSize;

            // Draw terrain
            for (int r = 0; r < gm.rows; r++)
            {
                for (int c = 0; c < gm.cols; c++)
                {
                    float x = c * S;
                    float y = r * S;
                    var terrain = gm.map[r, c];
                    bool visible = gm.visibility[r, c];

                    // Terrain color
                    Color tileColor = terrain switch
                    {
                        TerrainType.Grass => GrassColor,
                        TerrainType.Forest => ForestColor,
                        TerrainType.Water => WaterColor,
                        TerrainType.Rock => RockColor,
                        TerrainType.Path => PathColor,
                        TerrainType.Mud => MudColor,
                        TerrainType.Bridge => BridgeColor,
                        _ => GrassColor
                    };

                    DrawRect(x, y, S, S, tileColor);

                    // Fog
                    if (!visible)
                        DrawRect(x, y, S, S, FogColor);

                    // Territory tint
                    DrawRect(x, y, S, S, c < gm.mid ? BlueTint : RedTint);
                }
            }

            // Setup highlight
            if (gm.state == GameState.SetupFlag || gm.state == GameState.SetupChars)
            {
                int limit = gm.GetPlacementLimit();
                for (int r = 0; r < gm.rows; r++)
                    for (int c = 0; c < limit; c++)
                        if (TerrainData.IsWalkable(gm.map[r, c]))
                            DrawRect(c * S, r * S, S, S, new Color(0.27f, 0.78f, 1f, 0.12f));
            }

            // Movement range
            if (gm.movementRange != null && gm.selectedUnit != null && gm.state == GameState.PlayerTurn)
            {
                foreach (var kvp in gm.movementRange.dist)
                {
                    if (kvp.Key.Equals(new TileCoord(gm.selectedUnit.row, gm.selectedUnit.col))) continue;
                    DrawRect(kvp.Key.col * S, kvp.Key.row * S, S, S, MoveHighlight);
                }
            }

            // Midline
            float mx = gm.mid * S;
            DrawRect(mx - 1, 0, 2, gm.rows * S, MidlineColor);

            // Flags
            for (int t = 0; t < 2; t++)
            {
                if (gm.flagPos[t] == default && gm.state != GameState.SetupFlag) continue;
                if (gm.flagPickedUp[t]) continue;

                var fp = gm.flagDropped[t] ?? gm.flagPos[t];
                if (fp.y >= 0 && fp.y < gm.rows && fp.x >= 0 && fp.x < gm.cols &&
                    gm.visibility[fp.y, fp.x])
                {
                    Color fc = t == 0 ? Color.blue : Color.red;
                    // Flag pole
                    DrawRect(fp.x * S + 6, fp.y * S + 4, 3, 26, new Color(0.55f, 0.41f, 0.08f));
                    // Flag
                    DrawRect(fp.x * S + 9, fp.y * S + 4, 16, 10, fc);
                }
            }

            // Jail indicators
            for (int t = 0; t < 2; t++)
            {
                var jp = gm.jailPos[t];
                if (gm.visibility[jp.y, jp.x])
                {
                    // Bars
                    for (int bx = 4; bx < S; bx += 6)
                        DrawRect(jp.x * S + bx, jp.y * S + 2, 2, S - 4, new Color(0.4f, 0.4f, 0.4f));
                }
            }

            // Captured characters in jail
            for (int t = 0; t < 2; t++)
            {
                var jp = gm.jailPos[t];
                var jailed = gm.characters.FindAll(ch => ch.captured && ch.team != (Team)t);
                for (int j = 0; j < jailed.Count; j++)
                {
                    int offC = (j % 3) - 1;
                    int offR = j / 3;
                    int jr = jp.y + 1 + offR;
                    int jc = jp.x + offC;
                    if (jr >= 0 && jr < gm.rows && jc >= 0 && jc < gm.cols && gm.visibility[jr, jc])
                    {
                        DrawUnit(jailed[j], jc * S, jr * S, S, 0.4f);
                    }
                }
            }

            // Active characters
            foreach (var ch in gm.characters)
            {
                if (ch.captured) continue;
                if (ch.team == Team.Red && !gm.visibility[ch.row, ch.col]) continue;
                bool selected = gm.selectedUnit == ch;
                DrawUnit(ch, ch.col * S, ch.row * S, S, 1f, selected);
            }

            // HUD overlay
            DrawHUD(S);
        }

        void DrawUnit(Unit unit, float x, float y, int S, float alpha, bool selected = false)
        {
            Color teamColor = unit.team == Team.Blue
                ? new Color(0.27f, 0.53f, 1f, alpha)
                : new Color(1f, 0.27f, 0.27f, alpha);
            Color darkTeam = unit.team == Team.Blue
                ? new Color(0.13f, 0.27f, 0.53f, alpha)
                : new Color(0.53f, 0.13f, 0.13f, alpha);

            // Shadow
            DrawRect(x + 8, y + 26, 16, 4, new Color(0, 0, 0, 0.3f * alpha));
            // Body
            DrawRect(x + 11, y + 12, 10, 12, teamColor);
            // Head
            DrawRect(x + 12, y + 4, 8, 8, new Color(0.87f, 0.72f, 0.53f, alpha));
            // Eyes
            DrawRect(x + 13, y + 6, 2, 2, new Color(0.13f, 0.13f, 0.13f, alpha));
            DrawRect(x + 17, y + 6, 2, 2, new Color(0.13f, 0.13f, 0.13f, alpha));
            // Legs
            DrawRect(x + 11, y + 24, 4, 4, darkTeam);
            DrawRect(x + 17, y + 24, 4, 4, darkTeam);

            // Role letter
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 8,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1, 1, 1, alpha) }
            };
            GUI.Label(new Rect(x + 13, y + 13, 10, 12), unit.role.icon.ToString(), style);

            // Flag carrier indicator
            if (unit.hasFlag)
            {
                Color flagColor = unit.team == Team.Blue ? Color.red : Color.blue;
                DrawRect(x + 24, y + 2, 2, 14, new Color(0.55f, 0.41f, 0.08f, alpha));
                DrawRect(x + 26, y + 2, 6, 5, new Color(flagColor.r, flagColor.g, flagColor.b, alpha));
            }

            // Selection highlight
            if (selected)
            {
                DrawRectOutline(x + 1, y + 1, S - 2, S - 2, Color.white, 2);
            }

            // MP bar
            if (unit.mp > 0 || selected)
            {
                float barW = (unit.mp / unit.maxMp) * 16;
                DrawRect(x + 8, y + 29, 16, 2, new Color(0.2f, 0.2f, 0.2f, alpha));
                Color mpColor = unit.mp > unit.maxMp * 0.3f ? Color.green : new Color(1f, 0.5f, 0f);
                DrawRect(x + 8, y + 29, barW, 2, new Color(mpColor.r, mpColor.g, mpColor.b, alpha));
            }
        }

        void DrawHUD(int S)
        {
            // Top bar
            DrawRect(0, 0, Screen.width, 36, new Color(0.06f, 0.2f, 0.37f));

            var headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };

            string turnText;
            Color turnColor;
            switch (gm.state)
            {
                case GameState.SetupFlag:
                case GameState.SetupChars:
                    turnText = "SETUP PHASE";
                    turnColor = new Color(0.91f, 0.27f, 0.37f);
                    break;
                case GameState.PlayerTurn:
                    turnText = $"TURN {gm.turn} - BLUE TEAM";
                    turnColor = new Color(0.27f, 0.53f, 1f);
                    break;
                case GameState.AITurn:
                    turnText = $"TURN {gm.turn} - RED TEAM";
                    turnColor = new Color(1f, 0.27f, 0.27f);
                    break;
                case GameState.GameOver:
                    turnText = gm.winner.HasValue
                        ? $"{(gm.winner.Value == Team.Blue ? "BLUE" : "RED")} WINS!"
                        : "GAME OVER";
                    turnColor = new Color(0.91f, 0.27f, 0.37f);
                    break;
                default:
                    turnText = "CAPTURE THE FLAG";
                    turnColor = Color.white;
                    break;
            }

            headerStyle.normal.textColor = turnColor;
            GUI.Label(new Rect(16, 0, 400, 36), turnText, headerStyle);

            // Buttons
            if (GUI.Button(new Rect(Screen.width - 220, 6, 100, 24), "End Turn (E)"))
                gm.EndPlayerTurn();
            if (GUI.Button(new Rect(Screen.width - 110, 6, 100, 24), "New Game"))
                gm.NewGame();

            // Setup banner
            if (gm.state == GameState.SetupFlag)
            {
                DrawBanner("Click your territory to place your FLAG");
            }
            else if (gm.state == GameState.SetupChars && gm.setupCharIndex < Roles.Count)
            {
                var role = Roles.All[gm.setupCharIndex];
                DrawBanner($"Place your {role.displayName} ({gm.setupCharIndex + 1}/{Roles.Count})");
            }

            // Selected unit info
            if (gm.selectedUnit != null)
            {
                var u = gm.selectedUnit;
                float px = Screen.width - 200;
                float py = 50;
                DrawRect(px, py, 190, 100, new Color(0.1f, 0.1f, 0.18f, 0.9f));
                var infoStyle = new GUIStyle(GUI.skin.label) { fontSize = 11 };
                infoStyle.normal.textColor = Color.white;
                GUI.Label(new Rect(px + 8, py + 4, 180, 18), $"{u.role.displayName} [{u.role.icon}]", infoStyle);
                GUI.Label(new Rect(px + 8, py + 22, 180, 18), $"MP: {u.mp:F0}/{u.maxMp:F0}", infoStyle);
                GUI.Label(new Rect(px + 8, py + 38, 180, 18), $"Vision: {u.vision}", infoStyle);
                GUI.Label(new Rect(px + 8, py + 54, 180, 18), $"Evasion: {u.evasion * 100:F0}%", infoStyle);
                GUI.Label(new Rect(px + 8, py + 70, 180, 18), $"Territory: {u.TerritoryLabel(gm.mid)}", infoStyle);
                if (u.hasFlag)
                {
                    infoStyle.normal.textColor = Color.yellow;
                    GUI.Label(new Rect(px + 8, py + 86, 180, 18), "CARRYING FLAG!", infoStyle);
                }
            }
        }

        void DrawBanner(string text)
        {
            float bw = 400;
            float bh = 36;
            float bx = (Screen.width - bw) / 2;
            float by = 44;
            DrawRect(bx, by, bw, bh, new Color(0.06f, 0.2f, 0.37f, 0.95f));
            DrawRectOutline(bx, by, bw, bh, new Color(0.91f, 0.27f, 0.37f), 2);

            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            style.normal.textColor = Color.white;
            GUI.Label(new Rect(bx, by, bw, bh), text, style);
        }

        // --- Drawing helpers ---
        void DrawRect(float x, float y, float w, float h, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(x, y, w, h), pixel);
            GUI.color = Color.white;
        }

        void DrawRectOutline(float x, float y, float w, float h, Color color, int thickness)
        {
            DrawRect(x, y, w, thickness, color);
            DrawRect(x, y + h - thickness, w, thickness, color);
            DrawRect(x, y, thickness, h, color);
            DrawRect(x + w - thickness, y, thickness, h, color);
        }
    }
}
