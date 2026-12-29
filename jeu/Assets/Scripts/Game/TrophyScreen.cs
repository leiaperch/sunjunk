using System;
using Coop.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Coop.Game
{
    /// <summary>Succès : progression de chacun et écrous à encaisser, ceux-ci en tête.</summary>
    internal sealed class TrophyScreen
    {
        private sealed class Card
        {
            public RectTransform Box, Name, Story, Bar, Fill, Reward;
            public Text Count;
            public GameObject Done;
            public ActionButton Action;
        }

        private const float CardHeight = 118, Gap = 10, ButtonWidth = 112, ButtonHeight = 44, TextLeft = 56, BarHeight = 10;

        private readonly RectTransform root;
        private readonly PageHeader header;
        private readonly ScrollList list;
        private readonly Card[] cards = new Card[Trophies.All.Length];
        private readonly int[] order = new int[Trophies.All.Length];
        private readonly Progress progress;
        private readonly Action click;
        private Edges placed;

        public TrophyScreen(Transform canvas, Progress progress, Action click, Action onBack)
        {
            this.progress = progress;
            this.click = click;
            root = Ui.Stretch(Ui.Node("Succès", canvas));
            PageHeader.Wall(root);
            header = new PageHeader(root, "Succès", onBack);
            list = new ScrollList(root);
            for (int i = 0; i < cards.Length; i++) cards[i] = MakeCard(i);
        }

        public bool Visible
        {
            get => root.gameObject.activeSelf;
            set => root.gameObject.SetActive(value);
        }

        public void Show()
        {
            Sort();
            placed = default;
            list.Rewind();
            Refresh();
        }

        public void Focus()
        {
            Card first = cards[order[0]];
            if (first.Action.Button.interactable) first.Action.Button.Select();
            else first.Box.GetComponent<Selectable>().Select();
        }

        public void Tick()
        {
            Edges e = Edges.Of(root);
            if (!e.Same(placed)) Arrange(e);
            list.Follow();
        }

        private void Sort()
        {
            int at = 0;
            for (int i = 0; i < cards.Length; i++)
                if (progress.Done(i) && !progress.Claimed(i)) order[at++] = i;
            for (int i = 0; i < cards.Length; i++)
                if (!progress.Done(i) || progress.Claimed(i)) order[at++] = i;
        }

        private void Arrange(in Edges e)
        {
            placed = e;
            float top = header.Layout(e);
            list.Place(e.Left, top, e.Width - e.Left - e.Right, e.Height - top - e.Bottom);
            int columns = e.Wide ? 2 : 1;
            float width = (list.Width - Gap * (columns - 1)) / columns;
            for (int i = 0; i < order.Length; i++)
            {
                Card card = cards[order[i]];
                ScrollList.Put(card.Box, i % columns * (width + Gap), i / columns * (CardHeight + Gap), width, CardHeight);
                Ui.Place(card.Name, 0, 1, TextLeft, -10, width - TextLeft - 10, 20);
                Ui.Place(card.Story, 0, 1, TextLeft, -32, width - TextLeft - 10, 32);
                Ui.Place(card.Bar, 0, 0, TextLeft, 16, width - TextLeft - ButtonWidth - 30, BarHeight);
            }
            int rows = (order.Length + columns - 1) / columns;
            list.Fit(rows * (CardHeight + Gap) - Gap);
        }

        private void Refresh()
        {
            header.SetNuts(progress.Nuts);
            for (int i = 0; i < cards.Length; i++)
            {
                Card card = cards[i];
                int reached = progress.Reached(i), goal = Trophies.All[i].Goal;
                bool claimed = progress.Claimed(i);
                card.Count.text = reached + " / " + goal;
                card.Fill.anchorMax = new Vector2(Mathf.Clamp01(reached / (float)goal), 1);
                card.Action.Button.gameObject.SetActive(!claimed);
                card.Reward.gameObject.SetActive(!claimed);
                card.Done.SetActive(claimed);
                if (!claimed) card.Action.Set("Encaisser", progress.Done(i));
            }
        }

        private void Claim(int trophy)
        {
            click();
            if (!progress.Claim(trophy)) return;
            Refresh();
            cards[trophy].Box.GetComponent<Selectable>().Select();
        }

        private Card MakeCard(int index)
        {
            Trophy trophy = Trophies.All[index];
            ShapeGraphic face = Ui.Panel(list.Content, trophy.Name, Ui.Night2, Ui.PauseCut);
            var card = new Card { Box = face.rectTransform };
            Ui.Place(IconGraphic.Create(face.transform, trophy.Icon, 34, Ui.Sun).rectTransform, 0, 1, 12, -14, 34, 34);
            card.Name = Ui.Label(face.transform, Ui.Title, 14, Ui.Light, TextAnchor.UpperLeft, trophy.Name).rectTransform;
            Text story = Ui.Label(face.transform, Ui.Body, 13, Ui.Light, TextAnchor.UpperLeft, trophy.Text);
            story.horizontalOverflow = HorizontalWrapMode.Wrap;
            card.Story = story.rectTransform;
            ShapeGraphic bar = Ui.Panel(face.transform, "Barre", Ui.Night);
            card.Bar = bar.rectTransform;
            card.Fill = Ui.Stretch(Ui.Panel(bar.transform, "Acquis", Ui.Mint).rectTransform);
            card.Count = Ui.Label(face.transform, Ui.Strong, 13, Ui.Light, TextAnchor.MiddleLeft);
            Ui.Place(card.Count.rectTransform, 0, 0, TextLeft, 29, 80, 18);
            card.Reward = Ui.Node("Récompense", face.transform);
            Ui.Place(card.Reward, 1, 0, -ButtonWidth - 16, 29, 56, 18);
            Ui.Place(IconGraphic.Create(card.Reward, "nut", 16, Ui.Sun).rectTransform, 0, 0.5f, 0, 0, 16, 16);
            Ui.Place(Ui.Label(card.Reward, Ui.Strong, 13, Ui.Sun, TextAnchor.MiddleLeft, "+" + trophy.Nuts).rectTransform, 0, 0.5f, 20, 0, 36, 18);
            card.Action = new ActionButton(face.transform, "Encaisser", 11, () => Claim(index));
            Ui.Place(card.Action.Box, 1, 0, -10, 7, ButtonWidth, ButtonHeight);
            RectTransform done = Ui.Node("Encaissé", face.transform);
            Ui.Place(done, 1, 0, -10, 12, ButtonWidth, 24);
            Ui.Place(IconGraphic.Create(done, "check", 20, Ui.Mint).rectTransform, 0, 0.5f, 6, 0, 20, 20);
            Ui.Place(Ui.Label(done, Ui.Strong, 14, Ui.Mint, TextAnchor.MiddleLeft, "Encaissé").rectTransform, 0, 0.5f, 32, 0, 80, 22);
            card.Done = done.gameObject;
            ScrollList.Reachable(face, Ui.PauseCut);
            return card;
        }
    }
}
