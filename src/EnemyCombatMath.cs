using System;

namespace WSMenuMod
{
    internal static class EnemyCombatMath
    {
        public static int ResizeHealth(int hp, int oldMax, int newMax)
        {
            if (hp <= 0) return 0;
            if (hp >= oldMax) return newMax;
            return Math.Clamp((int)Math.Round((double)hp * newMax / oldMax), 1, newMax);
        }
    }
}
