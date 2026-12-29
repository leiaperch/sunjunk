using Coop.Sim;
using UnityEngine;

namespace Coop.Game
{
    /// <summary>Passage du repère de la simulation (x devant, z à droite) à celui d'Unity.</summary>
    public static class Space3
    {
        public static Vector3 At(double x, double y, double z) => new Vector3((float)z, (float)y, (float)x);
        public static Vector3 At(Vec p, float y = 0) => new Vector3((float)p.Z, y, (float)p.X);
        public static Quaternion Facing(double angle) => Quaternion.Euler(0, (float)angle * Mathf.Rad2Deg, 0);
        public static Vector3 Direction(double angle) => new Vector3((float)System.Math.Sin(angle), 0, (float)System.Math.Cos(angle));
        public static float Damp(float rate, float dt) => 1 - Mathf.Exp(-rate * dt);

        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
    }
}
