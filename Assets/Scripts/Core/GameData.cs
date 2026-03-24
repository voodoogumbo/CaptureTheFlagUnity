using UnityEngine;

namespace CTF
{
    // Terrain types
    public enum TerrainType
    {
        Grass = 0,
        Forest = 1,
        Water = 2,
        Rock = 3,
        Path = 4,
        Mud = 5,
        Bridge = 6
    }

    // Team identifiers
    public enum Team
    {
        Blue = 0,
        Red = 1
    }

    // Game phases
    public enum GameState
    {
        SetupFlag,
        SetupChars,
        PlayerTurn,
        AITurn,
        Animating,
        GameOver
    }

    // Role definitions
    [System.Serializable]
    public class RoleDef
    {
        public string id;
        public string displayName;
        public char icon;
        public int mp;
        public int vision;
        public float evasion;
        public bool canCaptureAnywhere;
        public Color spriteColor;

        public RoleDef(string id, string name, char icon, int mp, int vision,
                       float evasion, bool canCaptureAnywhere = false)
        {
            this.id = id;
            this.displayName = name;
            this.icon = icon;
            this.mp = mp;
            this.vision = vision;
            this.evasion = evasion;
            this.canCaptureAnywhere = canCaptureAnywhere;
            this.spriteColor = Color.white;
        }
    }

    // Terrain properties
    public static class TerrainData
    {
        public static readonly float[] MoveCost = {
            1f,             // Grass
            2f,             // Forest
            2f,             // Water (crossable at 2x)
            float.MaxValue, // Rock (impassable)
            0.5f,           // Path
            1.5f,           // Mud
            1f              // Bridge
        };

        public static readonly bool[] SeeThrough = {
            true,  // Grass
            false, // Forest
            true,  // Water
            false, // Rock
            true,  // Path
            true,  // Mud
            true   // Bridge
        };

        public static readonly string[] Names = {
            "Grass", "Forest", "Water", "Rock", "Path", "Mud", "Bridge"
        };

        public static bool IsWalkable(TerrainType t)
        {
            return MoveCost[(int)t] < float.MaxValue;
        }
    }

    // Static role registry
    public static class Roles
    {
        public static readonly RoleDef[] All = {
            new RoleDef("scout",    "Scout",    'S', 8,  7, 0.15f),
            new RoleDef("runner",   "Runner",   'R', 10, 4, 0.35f),
            new RoleDef("guard",    "Guard",    'G', 5,  6, 0.05f),
            new RoleDef("sneaker",  "Sneaker",  'K', 7,  3, 0.50f),
            new RoleDef("captain",  "Captain",  'C', 7,  5, 0.20f),
            new RoleDef("medic",    "Medic",    'M', 6,  4, 0.25f),
            new RoleDef("tracker",  "Tracker",  'T', 6,  9, 0.10f),
            new RoleDef("brute",    "Brute",    'B', 4,  3, 0.00f),
            new RoleDef("assassin", "Assassin", 'A', 5,  3, 0.10f, true),
        };

        public static int Count => All.Length;
    }
}
