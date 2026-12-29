using UnityEngine;

namespace Coop.UI
{
    internal struct Shot
    {
        public bool Moved;
        public double Angle, Reach, Held;
    }

    /// <summary>Manche flottant ou ancré : X et Y entre -1 et 1, Y vers le bas de l'écran.</summary>
    internal sealed class Stick
    {
        public const float Travel = 52, Dead = 0.16f, TapMax = 12;
        private const float IdleAlpha = 0.75f;

        public RectTransform View, Knob;
        public CanvasGroup Group;
        /// <summary>Ancré : la vue reste en place et le geste part du point touché.</summary>
        public bool Anchored;
        /// <summary>Position de repos d'un manche flottant, en unités du canvas depuis le coin bas gauche.</summary>
        public Vector2 Home;

        public int Id = -1;
        public float X, Y, Held;
        public bool Moved, Down;
        private Vector2 origin;

        public bool Aiming => Down && Moved && X * X + Y * Y > Dead * Dead;

        public void Start(int id, Vector2 screen, float scale)
        {
            Id = id;
            Down = true;
            origin = screen;
            if (!Anchored) View.anchoredPosition = screen / scale;
            if (Group != null) Group.alpha = 1;
        }

        public void Drag(Vector2 screen, float scale)
        {
            float x = (screen.x - origin.x) / scale;
            float y = (origin.y - screen.y) / scale;
            float d = Mathf.Sqrt(x * x + y * y);
            if (d > TapMax) Moved = true;
            float k = d > Travel ? Travel / d : 1;
            X = x * k / Travel;
            Y = y * k / Travel;
            Knob.anchoredPosition = new Vector2(x * k, -y * k);
        }

        public Shot Release()
        {
            var shot = new Shot { Moved = Moved, Angle = Mathf.Atan2(Y, X), Reach = Mathf.Sqrt(X * X + Y * Y), Held = Held };
            Reset();
            return shot;
        }

        public void Reset()
        {
            Id = -1;
            X = Y = Held = 0;
            Moved = Down = false;
            if (View == null) return;
            Knob.anchoredPosition = Vector2.zero;
            if (Group != null) Group.alpha = IdleAlpha;
            if (!Anchored) View.anchoredPosition = Home;
        }
    }
}
