using System;
using Coop.Sim;
using Coop.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Coop.Game
{
    /// <summary>Camp : réserves et gadgets du champion montré sur le plateau.</summary>
    internal sealed class CampScreen
    {
        private sealed class Card
        {
            public Gear Gear;
            public RectTransform Box;
            public IconGraphic Icon;
            public Text Name, Effect, Note;
            public ActionButton Action;
        }

        private const float Share = 0.55f, Shortest = 300, Tallest = 450, Stock = 44, CardHeight = 136, Gap = 10, ButtonWidth = 108, ButtonHeight = 52;
        private static readonly string[] StockIcons = { "horn", "tail", "machine", "scrap" };
        private static readonly string[] StockNames = { "Pointes", "Panaches", "Machines", "Ferraille" };

        private readonly RectTransform root;
        private readonly ChampionFrame frame;
        private readonly ScrollList list;
        private readonly Card[] cards = new Card[Gears.Count - 1];
        private readonly RectTransform[] stocks = new RectTransform[4];
        private readonly Text[] counts = new Text[4];
        private readonly Progress progress;
        private readonly Action click;
        private HeroId hero;

        public CampScreen(Transform canvas, Progress progress, Action click, Action<int> onTurn, Action onBack)
        {
            this.progress = progress;
            this.click = click;
            root = Ui.Stretch(Ui.Node("Camp", canvas));
            frame = new ChampionFrame(root, "Camp", Share, Shortest, Tallest, onTurn, onBack);
            for (int i = 0; i < stocks.Length; i++) MakeStock(i);
            list = new ScrollList(frame.Panel);
            for (int i = 0; i < cards.Length; i++) cards[i] = MakeCard((Gear)(i + 1));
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
            frame.Show(id);
            frame.Invalidate();
            list.Rewind();
            Refresh();
        }

        public void Focus() => frame.Next.Select();

        public void Tick()
        {
            if (frame.Layout(out Rect body)) Arrange(body);
            list.Follow();
        }

        private void Arrange(Rect body)
        {
            float cell = (body.width - Gap * 3 / 2) / stocks.Length;
            for (int i = 0; i < stocks.Length; i++) Ui.Place(stocks[i], 0, 1, body.x + i * (cell + Gap / 2), -body.y, cell, Stock);
            list.Place(body.x, body.y + Stock + 4, body.width, body.height - Stock - 4);
            float width = list.Width;
            for (int i = 0; i < cards.Length; i++)
            {
                Card card = cards[i];
                ScrollList.Put(card.Box, 0, i * (CardHeight + Gap), width, CardHeight);
                Ui.Place(card.Name.rectTransform, 0, 1, 56, -10, width - 66, 24);
                Ui.Place(card.Effect.rectTransform, 0, 1, 56, -36, width - 66, 54);
                Ui.Place(card.Note.rectTransform, 0, 0, 14, 6, width - ButtonWidth - 36, 60);
                Ui.Place(card.Action.Box, 1, 0, -10, 10, ButtonWidth, ButtonHeight);
            }
            list.Fit(cards.Length * (CardHeight + Gap) - Gap);
        }

        private void Refresh()
        {
            Loot stock = progress.Stock;
            frame.Header.SetNuts(progress.Nuts);
            counts[0].text = stock.Horns.ToString();
            counts[1].text = stock.Tail.ToString();
            counts[2].text = stock.Machine.ToString();
            counts[3].text = stock.Scrap.ToString();
            foreach (Card card in cards) Fill(card, stock);
        }

        private void Fill(Card card, Loot stock)
        {
            GearSpec item = Gears.Of(hero, card.Gear);
            card.Icon.SetIcon(item.Icon);
            card.Name.text = item.Name;
            card.Effect.text = item.Effect;
            bool owned = progress.Owns(hero, card.Gear), worn = progress.Worn(hero) == card.Gear;
            if (owned)
            {
                card.Note.text = worn ? "Porté en ce moment." : "Fabriqué, pas encore porté.";
                card.Action.Set(worn ? "Enlever" : "Porter", true);
                return;
            }
            Loot cost = item.Cost;
            string missing = Wording.Parts(cost.Horns - stock.Horns, cost.Tail - stock.Tail, cost.Machine - stock.Machine, cost.Scrap - stock.Scrap);
            card.Note.text = "Coût : " + Wording.Parts(cost.Horns, cost.Tail, cost.Machine, cost.Scrap) + (missing.Length > 0 ? "\nIl te manque " + missing : "");
            card.Action.Set("Fabriquer", progress.CanCraft(hero, card.Gear));
        }

        private void Use(Gear gear)
        {
            click();
            if (!progress.Owns(hero, gear)) progress.Craft(hero, gear);
            else progress.Wear(hero, progress.Worn(hero) == gear ? Gear.None : gear);
            Refresh();
        }

        private void MakeStock(int i)
        {
            ShapeGraphic back = Ui.Panel(frame.Panel, StockNames[i], Ui.Night2, Ui.PauseCut);
            stocks[i] = back.rectTransform;
            Ui.Place(IconGraphic.Create(back.transform, StockIcons[i], 20, Ui.Sun).rectTransform, 0.5f, 1, -13, -5, 20, 20);
            counts[i] = Ui.Label(back.transform, Ui.Title, 15, Ui.Light, TextAnchor.MiddleLeft);
            Ui.Place(counts[i].rectTransform, 0.5f, 1, 20, -5, 38, 20);
            Ui.Place(Ui.Label(back.transform, Ui.Body, 12, Ui.Light, TextAnchor.MiddleCenter, StockNames[i]).rectTransform, 0.5f, 0, 0, 3, 70, 16);
        }

        private Card MakeCard(Gear gear)
        {
            ShapeGraphic face = Ui.Panel(list.Content, "Gadget", Ui.Night2, Ui.PauseCut);
            ScrollList.Reachable(face, Ui.PauseCut);
            var card = new Card { Gear = gear, Box = face.rectTransform };
            card.Icon = IconGraphic.Create(face.transform, "gear", 34, Ui.Sun);
            Ui.Place(card.Icon.rectTransform, 0, 1, 14, -14, 34, 34);
            card.Name = Ui.Label(face.transform, Ui.Title, 16, Ui.Light, TextAnchor.UpperLeft);
            card.Effect = Ui.Label(face.transform, Ui.Body, 13, Ui.Light, TextAnchor.UpperLeft);
            card.Effect.horizontalOverflow = HorizontalWrapMode.Wrap;
            card.Note = Ui.Label(face.transform, Ui.Strong, 13, Ui.Sun, TextAnchor.MiddleLeft);
            card.Note.horizontalOverflow = HorizontalWrapMode.Wrap;
            card.Action = new ActionButton(face.transform, "Fabriquer", 12, () => Use(gear));
            return card;
        }
    }
}
