using System;
using Coop.Sim;
using Coop.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Coop.Game
{
    /// <summary>Grille des champions, pour voir leur fiche ou remplir une place d'allié.</summary>
    internal sealed class RosterScreen
    {
        private sealed class Card
        {
            public RectTransform Box;
            public Button Button;
            public Text Wins;
            public GameObject Won, Mark;
            public PictureGraphic Picture;
            public ShapeGraphic Strip;
            public float Height;
            public Text MarkText;
        }

        private const float Margin = 20, Gap = 12, Head = 60, Strip = 62, SafeTop = 14, SafeBottom = 20, MaxCard = 300;
        private static readonly Vector2[] Slash = { new Vector2(0, 0.42f), new Vector2(1, 0.2f), new Vector2(1, 0.78f), new Vector2(0, 1) };

        private readonly RectTransform root, back;
        private readonly Text title;
        private readonly Card[] cards = new Card[Profile.Count];
        private readonly Texture[] pictures;
        private readonly Progress progress;

        public RosterScreen(Transform canvas, Library look, Progress progress, Action<HeroId> onPick, Action onBack)
        {
            this.progress = progress;
            pictures = look.portraits;
            root = Ui.Stretch(Ui.Node("Champions", canvas));
            ShapeGraphic wall = Ui.Panel(root, "Fond", Ui.Night);
            wall.raycastTarget = true;
            Ui.Stretch(wall.rectTransform);
            Ui.Stretch(Ui.Panel(root, "Bande", Ui.Night2, Slash).rectTransform);
            back = (RectTransform)Ui.Block(root, "", 0, Ui.Night2, Ui.Hex(0x1a0d36), Ui.Light, onBack, "back").transform;
            title = Ui.Label(root, Ui.Title, 24, Ui.Light, TextAnchor.MiddleLeft);
            for (int i = 0; i < cards.Length; i++) cards[i] = MakeCard((HeroId)i, onPick);
        }

        public bool Visible
        {
            get => root.gameObject.activeSelf;
            set => root.gameObject.SetActive(value);
        }

        /// <param name="slot">Place à remplir, ou -1 pour parcourir les champions.</param>
        public void Refresh(int slot)
        {
            title.text = slot > 0 ? "Choisis un allié" : "Champions";
            for (int i = 0; i < cards.Length; i++)
            {
                int wins = progress.Wins((HeroId)i), place = progress.SlotOf((HeroId)i);
                cards[i].Won.SetActive(wins > 0);
                cards[i].Wins.text = wins.ToString();
                cards[i].Mark.SetActive(place >= 0);
                cards[i].MarkText.text = place == 0 ? "Toi" : "Allié";
            }
        }

        public void Focus() => cards[(int)progress.Team(0)].Button.Select();

        public void Layout()
        {
            Rect safe = Ui.Safe;
            float unit = root.rect.height / Mathf.Max(1, Ui.Display.y);
            float top = Mathf.Max(SafeTop, (Ui.Display.y - safe.yMax) * unit + 6), bottom = Mathf.Max(SafeBottom, safe.yMin * unit + 8);
            float left = Mathf.Max(Margin, safe.xMin * unit + 8);
            Ui.Place(back, 0, 1, left, -top, 48, 48);
            Ui.Place(title.rectTransform, 0, 1, left + 62, -top, 260, 48);
            int columns = root.rect.width > root.rect.height ? 4 : 2, rows = cards.Length / columns;
            float width = (root.rect.width - left * 2 - Gap * (columns - 1)) / columns;
            float height = Mathf.Min(MaxCard, (root.rect.height - top - Head - bottom - Gap * (rows - 1)) / rows);
            for (int i = 0; i < cards.Length; i++)
            {
                Card card = cards[i];
                Ui.Place(card.Box, 0, 1, left + i % columns * (width + Gap), -top - Head - i / columns * (height + Gap), width, height);
                if (Mathf.Approximately(card.Height, height)) continue;
                card.Height = height;
                float foot = 1 - Strip / height;
                card.Picture.Set(pictures[i], Ui.PauseHead(foot), foot);
                card.Strip.SetPolygon(Ui.PauseFoot(foot));
            }
        }

        private Card MakeCard(HeroId id, Action<HeroId> onPick)
        {
            Profile profile = Profile.Of(id);
            string name = Config.Hero(id).Name;
            ShapeGraphic face = Ui.Panel(root, name, profile.Tint, Ui.PauseCut);
            var card = new Card { Box = face.rectTransform, Button = Ui.Clickable(face, () => onPick(id)) };
            var picture = Ui.Node("Portrait", face.transform).gameObject.AddComponent<PictureGraphic>();
            picture.raycastTarget = false;
            Ui.Stretch(picture.rectTransform, 4);
            ShapeGraphic strip = Ui.Panel(face.transform, "Bandeau", Ui.Night, Ui.PauseCut);
            Ui.Stretch(strip.rectTransform, 4);
            card.Picture = picture;
            card.Strip = strip;
            Ui.Place(Ui.Label(strip.transform, Ui.Title, 21, Ui.Light, TextAnchor.UpperLeft, name).rectTransform, 0, 0, 14, 27, 140, 26);
            Ui.Place(Ui.Label(strip.transform, Ui.Strong, 14, profile.Tint, TextAnchor.LowerLeft, profile.Role).rectTransform, 0, 0, 15, 8, 90, 18);
            RectTransform won = Ui.Node("Victoires", strip.transform);
            Ui.Place(won, 1, 0, -12, 13, 48, 20);
            Ui.Place(IconGraphic.Create(won, "trophy", 16, Ui.Sun).rectTransform, 1, 0.5f, 0, 0, 16, 16);
            card.Wins = Ui.Label(won, Ui.Strong, 14, Ui.Sun, TextAnchor.MiddleRight);
            Ui.Place(card.Wins.rectTransform, 1, 0.5f, -20, 0, 28, 20);
            card.Won = won.gameObject;
            ShapeGraphic mark = Ui.Panel(face.transform, "Dans l'équipe", Ui.Sun, Ui.PlaqueCut);
            Ui.Place(mark.rectTransform, 1, 1, -10, -10, 58, 26);
            card.Mark = mark.gameObject;
            card.MarkText = Ui.Label(mark.transform, Ui.Strong, 14, Ui.Night);
            Ui.Stretch(card.MarkText.rectTransform);
            Ui.Ring(card.Button, Ui.PauseCut);
            return card;
        }
    }
}
