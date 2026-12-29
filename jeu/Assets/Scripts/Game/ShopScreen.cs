using System;
using Coop.Sim;
using Coop.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Coop.Game
{
    /// <summary>Boutique : les tenues du champion montré sur le plateau, à essayer puis acheter en écrous.</summary>
    internal sealed class ShopScreen
    {
        private sealed class Swatch
        {
            public RectTransform Box;
            public Button Button;
            public readonly ShapeGraphic[] Quarters = new ShapeGraphic[4];
            public Text Name, State;
            public GameObject Nut;
            public GameObject Chosen;
        }

        private const float Share = 0.4f, Shortest = 340, Tallest = 362, SwatchHeight = 64, Disc = 28, Side = 40, Gap = 8, ButtonHeight = 60;
        /// <summary>Couleurs sur la première rangée, costumes sur la seconde.</summary>
        private const int Colours = 3, Rows = 2;

        private readonly RectTransform root;
        private readonly ChampionFrame frame;
        private readonly Swatch[] swatches = new Swatch[Skins.PerHero];
        private readonly ActionButton action;
        private readonly Text missing, later;
        private readonly Progress progress;
        private readonly Action click;
        private readonly Action<HeroId, int> onTry;
        private HeroId hero;
        private int tried;

        public ShopScreen(Transform canvas, Progress progress, Action click, Action<HeroId, int> onTry, Action<int> onTurn, Action onBack)
        {
            this.progress = progress;
            this.click = click;
            this.onTry = onTry;
            root = Ui.Stretch(Ui.Node("Boutique", canvas));
            frame = new ChampionFrame(root, "Boutique", Share, Shortest, Tallest, onTurn, onBack);
            for (int i = 0; i < swatches.Length; i++) swatches[i] = MakeSwatch(i);
            action = new ActionButton(frame.Panel, "Porter", 20, Use);
            missing = Ui.Label(frame.Panel, Ui.Strong, 13, Ui.Sun);
            later = Ui.Label(frame.Panel, Ui.Body, 13, Ui.Light, TextAnchor.MiddleCenter, "Tes parties te rapportent des écrous.");
        }

        public bool Visible
        {
            get => root.gameObject.activeSelf;
            set => root.gameObject.SetActive(value);
        }

        public Vector2 Shift => frame.Shift;

        public void Show(HeroId id)
        {
            hero = id;
            tried = progress.Skin(id);
            frame.Show(id);
            frame.Invalidate();
            for (int i = 0; i < swatches.Length; i++)
            {
                swatches[i].Box.gameObject.SetActive(i < Skins.Count(id));
                if (i >= Skins.Count(id)) continue;
                Skin skin = Skins.Of(id, i);
                Color[] colours = skin.To.Length > 0 ? skin.To : skin.From;
                for (int c = 0; c < colours.Length; c++) swatches[i].Quarters[c].color = colours[c];
                swatches[i].Name.text = skin.Name;
            }
            Refresh();
        }

        public void Focus() => swatches[tried].Button.Select();

        public void Tick()
        {
            if (!frame.Layout(out Rect body)) return;
            float y = body.y + (Skins.Count(hero) > Colours ? Rows : 1) * (SwatchHeight + Gap);
            for (int i = 0; i < swatches.Length; i++)
            {
                int row = i < Colours ? 0 : 1, first = row * Colours, count = row == 0 ? Colours : swatches.Length - Colours;
                float width = (body.width - Gap * (count - 1)) / count;
                Ui.Place(swatches[i].Box, 0, 1, body.x + (i - first) * (width + Gap), -body.y - row * (SwatchHeight + Gap), width, SwatchHeight);
            }
            Ui.Place(action.Box, 0, 1, body.x, -y, body.width, ButtonHeight);
            Ui.Place(missing.rectTransform, 0, 1, body.x, -y - ButtonHeight - 2, body.width, 20);
            Ui.Place(later.rectTransform, 0, 1, body.x, -y - ButtonHeight - 24, body.width, 20);
        }

        private void Refresh()
        {
            frame.Header.SetNuts(progress.Nuts);
            int worn = progress.Skin(hero);
            for (int i = 0; i < Skins.Count(hero); i++)
            {
                swatches[i].State.text = i == worn ? "Portée" : progress.OwnsSkin(hero, i) ? "À toi" : Skins.Of(hero, i).Cost.ToString();
                bool sold = i != worn && !progress.OwnsSkin(hero, i);
                swatches[i].Nut.SetActive(sold);
                Ui.Place(swatches[i].State.rectTransform, 0, 0.5f, sold ? Side + 19 : Side, -15, 66, 17);
                swatches[i].Chosen.SetActive(i == tried);
            }
            int cost = Skins.Of(hero, tried).Cost, lack = cost - progress.Nuts;
            bool owned = progress.OwnsSkin(hero, tried);
            if (owned) action.Set(tried == worn ? "Portée" : "Porter", tried != worn);
            else action.Set(cost + " écrous", lack <= 0);
            later.text = Skins.Of(hero, tried).Costume ? "Collection « " + Skins.Collection(Skins.Of(hero, tried)) + " »" : "Tes parties te rapportent des écrous.";
            missing.text = !owned && lack > 0 ? "Il te manque " + lack + (lack > 1 ? " écrous" : " écrou") : "";
        }

        private void Try(int skin)
        {
            click();
            tried = skin;
            onTry(hero, skin);
            Refresh();
        }

        private void Use()
        {
            click();
            if (progress.OwnsSkin(hero, tried)) progress.WearSkin(hero, tried);
            else progress.BuySkin(hero, tried);
            onTry(hero, tried);
            Refresh();
        }

        private Swatch MakeSwatch(int index)
        {
            ShapeGraphic face = Ui.Panel(frame.Panel, "Tenue", Ui.Night2, Ui.PauseCut);
            var swatch = new Swatch { Box = face.rectTransform, Button = Ui.Clickable(face, () => Try(index)) };
            for (int c = 0; c < swatch.Quarters.Length; c++)
            {
                // Disques superposés : chaque secteur recouvre le précédent.
                ShapeGraphic quarter = Ui.Disc(face.transform, "Couleur", Ui.Light, Disc);
                Ui.Place(quarter.rectTransform, 0, 0.5f, 6, 0, Disc, Disc);
                quarter.Fill = 1 - c / (float)swatch.Quarters.Length;
                swatch.Quarters[c] = quarter;
            }
            swatch.Name = Ui.Label(face.transform, Ui.Title, index < Colours ? 10 : 11, Ui.Light, TextAnchor.LowerLeft);
            swatch.Name.horizontalOverflow = HorizontalWrapMode.Wrap;
            swatch.Name.lineSpacing = 0.85f;
            Ui.Place(swatch.Name.rectTransform, 0, 0.5f, Side, 11, index < Colours ? 76 : 130, 32);
            swatch.State = Ui.Label(face.transform, Ui.Strong, 12, Ui.Sun, TextAnchor.MiddleLeft);
            RectTransform nut = IconGraphic.Create(face.transform, "nut", 15, Ui.Sun).rectTransform;
            Ui.Place(nut, 0, 0.5f, Side, -15, 15, 15);
            swatch.Nut = nut.gameObject;
            ShapeGraphic chosen = Ui.Shape(face.transform, "Essayée", Ui.Acid);
            chosen.SetPolygon(Ui.PauseCut, 3);
            Ui.Stretch(chosen.rectTransform);
            Ui.Place(IconGraphic.Create(chosen.transform, "check", 18, Ui.Acid).rectTransform, 1, 0, -6, 6, 18, 18);
            swatch.Chosen = chosen.gameObject;
            Ui.Ring(swatch.Button, Ui.PauseCut);
            return swatch;
        }
    }
}
