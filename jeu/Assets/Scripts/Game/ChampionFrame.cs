using System;
using Coop.Sim;
using Coop.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Coop.Game
{
    /// <summary>Entête, flèches et panneau des pages qui montrent le champion en 3D (Camp, Boutique).</summary>
    internal sealed class ChampionFrame
    {
        private static readonly Vector2[] PanelCut = { new Vector2(0, 0.04f), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        private static readonly Vector2[] SideCut = { new Vector2(0.05f, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        private const float Margin = 20, WidePanel = 400, WideShare = 0.55f, Arrow = 48, Head = 62;

        public readonly PageHeader Header;
        public readonly RectTransform Panel;
        public readonly Button Next;
        private readonly RectTransform root, before, after;
        private readonly ShapeGraphic plate;
        private readonly Text name;
        private readonly float tallShare, tallMin, tallMax;
        private Edges placed;
        private Vector2 shift;

        /// <param name="share">Part de la hauteur prise par le panneau en portrait, bornée par min et max.</param>
        public ChampionFrame(RectTransform root, string title, float share, float min, float max, Action<int> onTurn, Action onBack)
        {
            this.root = root;
            tallShare = share;
            tallMin = min;
            tallMax = max;
            Header = new PageHeader(root, title, onBack);
            before = (RectTransform)Ui.Block(root, "", 0, Ui.Night2, Ui.Night, Ui.Light, () => onTurn(-1), "previous").transform;
            Next = Ui.Block(root, "", 0, Ui.Night2, Ui.Night, Ui.Light, () => onTurn(1), "next");
            after = (RectTransform)Next.transform;
            plate = Ui.Panel(root, "Panneau", Ui.Night, PanelCut);
            plate.raycastTarget = true;
            Panel = plate.rectTransform;
            name = Ui.Label(Panel, Ui.Title, 28, Ui.Light, TextAnchor.MiddleLeft);
        }

        /// <summary>Décalage de l'image, en fraction de demi-écran, pour centrer le champion hors du panneau.</summary>
        public Vector2 Shift => shift;

        public void Show(HeroId id) => name.text = Config.Hero(id).Name;

        /// <summary>Force le prochain <see cref="Layout"/>.</summary>
        public void Invalidate() => placed = default;

        /// <summary>Replace tout si l'écran a changé, et rend la zone libre du panneau.</summary>
        /// <param name="body">x, y depuis le haut du panneau, largeur et hauteur.</param>
        public bool Layout(out Rect body)
        {
            body = default;
            Edges e = Edges.Of(root);
            if (e.Same(placed)) return false;
            placed = e;
            bool wide = e.Wide;
            float width = wide ? Mathf.Min(WidePanel, e.Width * WideShare) : e.Width;
            float height = wide ? e.Height : Mathf.Clamp(e.Height * tallShare, tallMin, tallMax);
            shift = wide ? new Vector2(-width / e.Width, 0) : new Vector2(0, height / e.Height - 0.16f);
            plate.SetPolygon(wide ? SideCut : PanelCut);
            Ui.Place(Panel, wide ? 1 : 0, 0, 0, 0, width, height);
            Header.Layout(e, wide ? width : 0);
            float free = wide ? e.Width - width : e.Width, middle = wide ? e.Height * 0.4f : height + (e.Height - height) * 0.4f;
            Ui.Place(before, 0, 0, e.Left, middle, Arrow, Arrow);
            Ui.Place(after, 0, 0, free - (wide ? 8 : e.Left) - Arrow, middle, Arrow, Arrow);
            float x = wide ? width * 0.05f + 14 : e.Left;
            float top = wide ? e.Top : height * 0.04f + 6;
            Ui.Place(name.rectTransform, 0, 1, x, -top, 220, 44);
            body = new Rect(x, top + Head - 10, width - x - e.Right, height - top - Head + 10 - (wide ? e.Bottom : Mathf.Max(Margin / 2, e.Bottom - 6)));
            return true;
        }
    }
}
