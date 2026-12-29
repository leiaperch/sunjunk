using System;
using Coop.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Coop.Game
{
    /// <summary>Taille d'une page et marges de zone sûre, en unités du canvas.</summary>
    internal readonly struct Edges
    {
        private const float Margin = 20, SafeTop = 14, SafeBottom = 18;

        public readonly float Width, Height, Top, Bottom, Left, Right;

        private Edges(float width, float height, float top, float bottom, float left, float right)
        {
            Width = width;
            Height = height;
            Top = top;
            Bottom = bottom;
            Left = left;
            Right = right;
        }

        public bool Wide => Width > Height;

        public static Edges Of(RectTransform root)
        {
            Rect safe = Ui.Safe;
            float unit = root.rect.height / Mathf.Max(1, Ui.Display.y);
            return new Edges(root.rect.width, root.rect.height,
                Mathf.Max(SafeTop, (Ui.Display.y - safe.yMax) * unit + 6), Mathf.Max(SafeBottom, safe.yMin * unit + 8),
                Mathf.Max(Margin, safe.xMin * unit + 8), Mathf.Max(Margin, (Ui.Display.x - safe.xMax) * unit + 8));
        }

        public bool Same(in Edges o) => Width == o.Width && Height == o.Height && Top == o.Top && Bottom == o.Bottom && Left == o.Left && Right == o.Right;
    }

    /// <summary>Entête des pages : retour à gauche, titre, solde d'écrous à droite.</summary>
    internal sealed class PageHeader
    {
        private const float Back = 48, Row = 54, ChipWidth = 96, ChipHeight = 44, Narrow = 360, SlashTint = 0.38f;
        private static readonly Vector2[] Slash = { new Vector2(0, 0.42f), new Vector2(1, 0.2f), new Vector2(1, 0.78f), new Vector2(0, 1) };

        private readonly RectTransform exit, chip;
        private readonly Text title, count;
        private int shown = -1;

        public PageHeader(RectTransform root, string name, Action onBack)
        {
            exit = (RectTransform)Ui.Block(root, "", 0, Ui.Night2, Ui.Night, Ui.Light, onBack, "back").transform;
            title = Ui.Label(root, Ui.Title, 24, Ui.Light, TextAnchor.MiddleLeft, name);
            Ui.Contour(title, Ui.Night, 2);
            ShapeGraphic face = Ui.Panel(root, "Écrous", Ui.Night, Ui.PauseCut);
            chip = face.rectTransform;
            Ui.Place(IconGraphic.Create(chip, "nut", 22, Ui.Sun).rectTransform, 0, 0.5f, 9, 0, 22, 22);
            count = Ui.Label(chip, Ui.Title, 16, Ui.Light, TextAnchor.MiddleLeft);
            Ui.Place(count.rectTransform, 0, 0.5f, 38, 0, 54, 24);
        }

        public void SetNuts(int nuts)
        {
            if (shown == nuts) return;
            shown = nuts;
            count.text = nuts.ToString();
        }

        /// <summary>Place l'entête et rend la hauteur qu'il occupe.</summary>
        /// <param name="reserved">Largeur prise à droite par un panneau.</param>
        public float Layout(in Edges e, float reserved = 0)
        {
            bool narrow = e.Width - reserved < Narrow;
            float edge = reserved > 0 ? reserved + 8 : e.Right;
            Ui.Place(exit, 0, 1, e.Left, -e.Top, Back, Back);
            Ui.Place(title.rectTransform, 0, 1, e.Left + Back + 14, -e.Top, 180, Back);
            if (narrow) Ui.Place(chip, 0, 1, e.Left, -e.Top - Row - 2, ChipWidth, ChipHeight);
            else Ui.Place(chip, 1, 1, -edge, -e.Top - 2, ChipWidth, ChipHeight);
            return e.Top + (narrow ? Row * 2 : Row + 6);
        }

        /// <summary>Fond plein des pages sans plateau.</summary>
        public static void Wall(RectTransform root)
        {
            ShapeGraphic wall = Ui.Panel(root, "Fond", Ui.Night);
            wall.raycastTarget = true;
            Ui.Stretch(wall.rectTransform);
            Ui.Stretch(Ui.Panel(root, "Bande", Color.Lerp(Ui.Night, Ui.Night2, SlashTint), Slash).rectTransform);
        }
    }
}
