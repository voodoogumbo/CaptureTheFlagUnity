using System.Collections.Generic;
using UnityEngine;

namespace CTF
{
    /// <summary>
    /// Manages game log and UI state updates.
    /// The main HUD is drawn by BoardRenderer.OnGUI for now.
    /// Replace with proper Unity UI (Canvas) for production.
    /// </summary>
    public class UIController : MonoBehaviour
    {
        GameManager gm => GameManager.Instance;
        List<(string msg, string type)> log = new();

        void OnEnable()
        {
            if (gm != null)
            {
                gm.OnLogMessage += AddLog;
                gm.OnStateChanged += OnStateChanged;
            }
        }

        void OnDisable()
        {
            if (gm != null)
            {
                gm.OnLogMessage -= AddLog;
                gm.OnStateChanged -= OnStateChanged;
            }
        }

        void Start()
        {
            if (gm != null)
            {
                gm.OnLogMessage += AddLog;
                gm.OnStateChanged += OnStateChanged;
            }
        }

        void AddLog(string msg, string type)
        {
            log.Add((msg, type));
            if (log.Count > 50) log.RemoveAt(0);
        }

        void OnStateChanged()
        {
            // Placeholder for Canvas UI updates
        }

        // Draw game log via OnGUI
        void OnGUI()
        {
            if (gm == null) return;

            // Log panel - bottom right
            float panelW = 300;
            float panelH = 200;
            float px = Screen.width - panelW - 10;
            float py = Screen.height - panelH - 10;

            GUI.color = new Color(0.1f, 0.1f, 0.18f, 0.85f);
            GUI.DrawTexture(new Rect(px, py, panelW, panelH), Texture2D.whiteTexture);
            GUI.color = Color.white;

            var style = new GUIStyle(GUI.skin.label) { fontSize = 10, wordWrap = true };

            int startIdx = Mathf.Max(0, log.Count - 12);
            float lineY = py + 4;
            for (int i = startIdx; i < log.Count; i++)
            {
                style.normal.textColor = log[i].type switch
                {
                    "blue" => new Color(0.27f, 0.53f, 1f),
                    "red" => new Color(1f, 0.27f, 0.27f),
                    "system" => new Color(0.91f, 0.27f, 0.37f),
                    _ => Color.gray
                };
                GUI.Label(new Rect(px + 6, lineY, panelW - 12, 16), log[i].msg, style);
                lineY += 15;
            }
        }
    }
}
