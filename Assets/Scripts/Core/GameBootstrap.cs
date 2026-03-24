using UnityEngine;

namespace CTF
{
    /// <summary>
    /// Attach this to an empty GameObject in the scene.
    /// It creates and wires all required game components at runtime.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        void Awake()
        {
            // Set up camera
            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.backgroundColor = new Color(0.1f, 0.1f, 0.18f);
                cam.orthographicSize = Screen.height / 2f;
                cam.transform.position = new Vector3(Screen.width / 2f, Screen.height / 2f, -10);
            }

            // Create GameManager
            var gmObj = new GameObject("GameManager");
            var gm = gmObj.AddComponent<GameManager>();

            // Create components
            var rendererObj = new GameObject("BoardRenderer");
            gm.boardRenderer = rendererObj.AddComponent<BoardRenderer>();

            var aiObj = new GameObject("AIController");
            gm.aiController = aiObj.AddComponent<AIController>();

            var audioObj = new GameObject("AudioManager");
            gm.audioManager = audioObj.AddComponent<AudioManager>();

            var uiObj = new GameObject("UIController");
            gm.uiController = uiObj.AddComponent<UIController>();

            var inputObj = new GameObject("InputHandler");
            inputObj.AddComponent<InputHandler>();

            Debug.Log("CTF: Game bootstrapped successfully!");
        }
    }
}
