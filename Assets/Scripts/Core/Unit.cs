using UnityEngine;

namespace CTF
{
    public class Unit
    {
        public Team team;
        public RoleDef role;
        public int roleIndex;
        public int row;
        public int col;
        public float mp;
        public float maxMp;
        public int vision;
        public float evasion;
        public bool captured;
        public bool hasFlag;

        public Unit(Team team, int roleIndex, int row, int col)
        {
            this.team = team;
            this.roleIndex = roleIndex;
            this.role = Roles.All[roleIndex];
            this.row = row;
            this.col = col;
            this.mp = role.mp;
            this.maxMp = role.mp;
            this.vision = role.vision;
            this.evasion = role.evasion;
            this.captured = false;
            this.hasFlag = false;
        }

        public void ResetMp()
        {
            mp = maxMp;
        }

        public bool IsOnOwnSide(int midCol)
        {
            if (team == Team.Blue) return col < midCol;
            return col >= midCol;
        }

        public string TerritoryLabel(int midCol)
        {
            return IsOnOwnSide(midCol) ? "Home" : "Enemy";
        }
    }
}
