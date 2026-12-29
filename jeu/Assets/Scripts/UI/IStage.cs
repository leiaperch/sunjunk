using Coop.Sim;
using UnityEngine;

namespace Coop.UI
{
    /// <summary>Ce que l'interface demande à la vue 3D.</summary>
    public interface IStage
    {
        /// <summary>Rotation de la caméra en radians : 0 en paysage, un quart de tour en portrait.</summary>
        float Turn { get; }

        /// <summary>Point du sol sous un point de l'écran, en pixels.</summary>
        bool Ground(Vector2 screen, out Vec at);

        /// <summary>Position écran, en pixels, d'un point du monde. Faux s'il est hors champ.</summary>
        bool Project(double x, double y, double z, out Vector2 screen);
    }

    /// <summary>Visée en cours du joueur, à dessiner au sol.</summary>
    public struct Aim
    {
        public bool Special;
        public double Angle, Reach;
    }
}
