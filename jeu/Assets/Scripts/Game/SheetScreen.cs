using System;
using Coop.Sim;
using Coop.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Coop.Game
{
    /// <summary>Fiche d'un champion : classe, coup, super à essayer, et le choix.</summary>
    internal sealed class SheetScreen
    {
        private static readonly Vector2[] PanelCut = { new Vector2(0, 0.04f), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        private static readonly Vector2[] SideCut = { new Vector2(0.05f, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        private const float Margin = 20, TallPanel = 326, WidePanel = 400, Go = 64, SafeTop = 14, Arrow = 48;

        private readonly RectTransform root, panel, exit, before, after;
        private readonly ShapeGraphic plate, band;
        private readonly Text name, role, hit, superName, superText, goText;
        private readonly Button go, demo;

        public SheetScreen(Transform canvas, Action onSuper, Action<int> onTurn, Action onChoose, Action onBack)
        {
            root = Ui.Stretch(Ui.Node("Fiche", canvas));
            exit = Square("back", onBack);
            before = Square("previous", () => onTurn(-1));
            after = Square("next", () => onTurn(1));
            plate = Ui.Panel(root, "Panneau", Ui.Night, PanelCut);
            plate.raycastTarget = true;
            panel = plate.rectTransform;
            name = Ui.Label(panel, Ui.Title, 38, Ui.Light, TextAnchor.UpperLeft);
            band = Ui.Panel(panel, "Classe", Ui.Light, Ui.PlaqueCut);
            role = Ui.Label(band.transform, Ui.Strong, 15, Ui.Night);
            Ui.Stretch(role.rectTransform);
            hit = Paragraph();
            superName = Ui.Label(panel, Ui.Strong, 17, Ui.Sun, TextAnchor.UpperLeft);
            superText = Paragraph();
            demo = Ui.Block(panel, "Essayer", 14, Ui.Night2, Ui.Hex(0x1a0d36), Ui.Light, onSuper);
            go = Ui.Block(panel, "Choisir", 24, Ui.Sun, Ui.SunCell, Ui.Night, onChoose);
            goText = go.GetComponentInChildren<Text>();
        }

        public bool Visible
        {
            get => root.gameObject.activeSelf;
            set => root.gameObject.SetActive(value);
        }

        private bool Wide => root.rect.width > root.rect.height;

        /// <summary>Décalage de l'image, en fraction de demi-écran, pour centrer le champion hors du panneau.</summary>
        public Vector2 Shift => Wide ? new Vector2(-WidePanel / root.rect.width, 0) : new Vector2(0, TallPanel / root.rect.height - 0.05f);

        public void Show(HeroId id, bool mine)
        {
            Profile profile = Profile.Of(id);
            HeroSpec spec = Config.Hero(id);
            name.text = spec.Name;
            role.text = profile.Role;
            band.color = profile.Tint;
            hit.text = profile.Hit;
            superName.text = "Super : " + spec.Super.Name;
            superText.text = profile.Super;
            goText.text = mine ? "Garder" : "Choisir";
        }

        public void Focus() => go.Select();

        /// <summary>Panneau en bas de l'écran, ou à droite quand il est large.</summary>
        public void Layout()
        {
            bool wide = Wide;
            Rect safe = Ui.Safe;
            float unit = root.rect.height / Mathf.Max(1, Ui.Display.y);
            float top = Mathf.Max(SafeTop, (Ui.Display.y - safe.yMax) * unit + 6), left = Mathf.Max(Margin, safe.xMin * unit + 8);
            float right = Mathf.Max(Margin, (Ui.Display.x - safe.xMax) * unit + 8), low = Mathf.Max(20, safe.yMin * unit + 8);
            plate.SetPolygon(wide ? SideCut : PanelCut);
            float width = wide ? WidePanel : root.rect.width, height = wide ? root.rect.height : TallPanel;
            Ui.Place(panel, wide ? 1 : 0, 0, 0, 0, width, height);
            float free = wide ? root.rect.width - WidePanel : root.rect.width, middle = wide ? root.rect.height * 0.45f : height + (root.rect.height - height) * 0.42f;
            Ui.Place(exit, 0, 1, left, -top, Arrow, Arrow);
            Ui.Place(before, 0, 0, left, middle, Arrow, Arrow);
            Ui.Place(after, 0, 0, free - (wide ? 28 : left) - Arrow, middle, Arrow, Arrow);
            float x = wide ? 42 : Margin, edge = wide ? right : Margin, inner = width - x - edge, y = wide ? 26 : 28;
            Ui.Place(name.rectTransform, 0, 1, x, -y, 220, 44);
            Ui.Place(band.rectTransform, 1, 1, -edge, -y - 6, 118, 32);
            y += 52;
            Ui.Place(hit.rectTransform, 0, 1, x, -y, inner, 42);
            y += 52;
            Ui.Place(superName.rectTransform, 0, 1, x, -y, inner - 116, 24);
            Ui.Place((RectTransform)demo.transform, 1, 1, -edge, -y, 104, 52);
            Ui.Place(superText.rectTransform, 0, 1, x, -y - 25, inner - 120, 62);
            Ui.Place((RectTransform)go.transform, 0, 0, x, low, inner, Go);
        }

        private RectTransform Square(string icon, Action onClick) =>
            (RectTransform)Ui.Block(root, "", 0, Ui.Night2, Ui.Night, Ui.Light, onClick, icon).transform;

        private Text Paragraph()
        {
            Text text = Ui.Label(panel, Ui.Body, 15, Ui.Light, TextAnchor.UpperLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            return text;
        }
    }
}
