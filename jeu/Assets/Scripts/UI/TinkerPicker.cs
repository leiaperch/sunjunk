using System;
using Coop.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Coop.UI
{
    /// <summary>Choix d'un bricolage parmi trois, au doigt, à la souris ou aux touches 1, 2 et 3.</summary>
    internal sealed class TinkerPicker
    {
        private const float Gap = 10, Margin = 16, RowHeight = 88, ColumnHeight = 150, WidestRow = 420, WidestColumn = 250, Icon = 44, TitleHeight = 40, BarHeight = 6;
        private const float TallTop = 118, WideTop = 84;
        /// <summary>Délai avant d'accepter un choix, contre l'appui déjà en cours.</summary>
        private const float Guard = 0.35f, PopTime = 0.26f, Stagger = 0.06f;
        private static readonly Key[] Digits = { Key.Digit1, Key.Digit2, Key.Digit3 }, Pads = { Key.Numpad1, Key.Numpad2, Key.Numpad3 };

        private struct Card
        {
            public RectTransform Box, Badge;
            public Button Button;
            public IconGraphic Icon;
            public Text Name, Effect, More, Digit;
        }

        private readonly Card[] cards = new Card[Tinkers.PerHero];
        private readonly RectTransform root, bar;
        private readonly ShapeGraphic veil, back;
        private readonly Text title;
        private Hero hero;
        private float age, width;
        /// <summary>Bricolages du champion au moment du choix : ils changent quand le choix est appliqué.</summary>
        private int before;
        private int pick;
        private bool sent, timed;

        public TinkerPicker(Transform full, Transform safe)
        {
            veil = Ui.Panel(full, "Voile du choix", Ui.Fade(Ui.Night, 0.55f));
            Ui.Stretch(veil.rectTransform);
            veil.raycastTarget = false;
            root = Ui.Node("Bricolages", safe);
            title = Ui.Label(root, Ui.Title, 24, Ui.Sun, TextAnchor.MiddleCenter, "Choisis un bricolage");
            Ui.Contour(title, Ui.Night, 2.5f);
            back = Ui.Panel(root, "Temps", Ui.Night);
            bar = Ui.Stretch(Ui.Panel(back.transform, "Reste", Ui.Sun).rectTransform);
            for (int i = 0; i < cards.Length; i++) cards[i] = Build(i);
            Hide();
        }

        public bool Open => root.gameObject.activeSelf;

        /// <summary>Zone que les manches tactiles laissent libre.</summary>
        public RectTransform Area => root;

        private Card Build(int slot)
        {
            ShapeGraphic edge = Ui.Panel(root, "Bricolage " + (slot + 1), Ui.Sun, Ui.PauseCut);
            var card = new Card { Box = edge.rectTransform, Button = Ui.Clickable(edge, () => Pick(slot)) };
            RectTransform face = Ui.Stretch(Ui.Panel(edge.transform, "Face", Ui.Night2, Ui.PauseCut).rectTransform, 3);
            ShapeGraphic badge = Ui.Panel(face, "Pastille", Ui.Sun, Ui.PlaqueCut);
            card.Badge = badge.rectTransform;
            card.Icon = IconGraphic.Create(badge.transform, "gear", Icon - 14, Ui.Night);
            Ui.Place(card.Icon.rectTransform, 0.5f, 0.5f, 0, 0, Icon - 14, Icon - 14);
            card.Name = Ui.Label(face, Ui.Title, 18, Ui.Light, TextAnchor.UpperLeft);
            card.More = Ui.Label(face, Ui.Strong, 13, Ui.Acid, TextAnchor.UpperRight, "Plus fort");
            card.Effect = Ui.Label(face, Ui.Body, 14, Ui.Light, TextAnchor.UpperLeft);
            card.Effect.horizontalOverflow = HorizontalWrapMode.Wrap;
            card.Digit = Ui.Label(badge.transform, Ui.Strong, 12, Ui.Light, TextAnchor.MiddleCenter, (slot + 1).ToString());
            Ui.Contour(card.Digit, Ui.Night, 1.5f);
            Ui.Place(card.Digit.rectTransform, 1, 0, 4, -6, 14, 16);
            Ui.Ring(card.Button, Ui.PauseCut);
            return card;
        }

        /// <summary>Rang choisi de 1 à 3, à consommer une fois, ou 0.</summary>
        public int Take()
        {
            int taken = pick;
            pick = 0;
            return taken;
        }

        /// <param name="clock">Vrai si la partie continue pendant le choix.</param>
        public void Tick(Hero player, bool over, bool clock, bool keyboard, float dt)
        {
            bool offered = player != null && !over && player.Offer > 0;
            if (!offered || player.Tricks != before) sent = false;
            if (!offered || sent)
            {
                if (Open) Hide();
                return;
            }
            if (!Open) Show(player, clock, keyboard);
            age += dt;
            if (timed) bar.anchorMax = new Vector2(Mathf.Clamp01((float)(player.Offer / Tinkers.Patience)), 1);
            Pop();
            if (keyboard) ReadKeys();
        }

        private void Show(Hero player, bool clock, bool keyboard)
        {
            hero = player;
            timed = clock;
            age = 0;
            pick = 0;
            back.gameObject.SetActive(clock);
            veil.gameObject.SetActive(!clock);
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            for (int i = 0; i < cards.Length; i++)
            {
                TinkerSpec spec = Tinkers.Of(player.Id, i);
                bool again = player.Trick(i) > 0;
                cards[i].Icon.SetIcon(spec.Icon);
                cards[i].Name.text = spec.Name;
                cards[i].Effect.text = again ? spec.Stronger : spec.Effect;
                cards[i].More.gameObject.SetActive(again);
                cards[i].Digit.gameObject.SetActive(keyboard);
                cards[i].Button.interactable = player.Trick(i) < Tinkers.Top;
            }
        }

        public void Hide()
        {
            root.gameObject.SetActive(false);
            veil.gameObject.SetActive(false);
        }

        private void Pick(int slot)
        {
            if (sent || age < Guard || hero == null || hero.Trick(slot) >= Tinkers.Top) return;
            pick = slot + 1;
            before = hero.Tricks;
            sent = true;
        }

        private void ReadKeys()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null) return;
            for (int i = 0; i < cards.Length; i++)
                if (keys[Digits[i]].wasPressedThisFrame || keys[Pads[i]].wasPressedThisFrame) Pick(i);
            EventSystem events = EventSystem.current;
            bool moved = keys.tabKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame;
            if (moved && events != null && (events.currentSelectedGameObject == null || !events.currentSelectedGameObject.transform.IsChildOf(root)))
                events.SetSelectedGameObject(cards[0].Button.gameObject);
        }

        /// <summary>Les cartes arrivent l'une après l'autre avec un léger dépassement.</summary>
        private void Pop()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                float k = Ui.ReduceMotion ? 1 : Mathf.Clamp01((age - i * Stagger) / PopTime);
                cards[i].Box.localScale = Vector3.one * (k >= 1 ? 1 : Mathf.Sin(k * Mathf.PI * 0.62f) / Mathf.Sin(Mathf.PI * 0.62f));
            }
        }

        /// <summary>Trois lignes en portrait, trois colonnes en paysage.</summary>
        public void Layout(Vector2 full, float safeWidth)
        {
            bool wide = full.x > full.y;
            width = Mathf.Min(safeWidth - Margin * 2, wide ? WidestColumn * 3 + Gap * 2 : WidestRow);
            float cell = wide ? (width - Gap * 2) / 3 : width, tall = wide ? ColumnHeight : RowHeight, top = TitleHeight + BarHeight + Gap;
            float height = top + (wide ? tall : tall * 3 + Gap * 2);
            Ui.Place(root, 0.5f, 1, 0, -(wide ? WideTop : TallTop), width, height);
            Ui.Place(title.rectTransform, 0.5f, 1, 0, 0, width, TitleHeight);
            Ui.Place(back.rectTransform, 0.5f, 1, 0, -TitleHeight, width * 0.6f, BarHeight);
            for (int i = 0; i < cards.Length; i++)
            {
                RectTransform box = cards[i].Box;
                Ui.Place(box, 0, 1, 0, 0, cell, tall);
                box.pivot = new Vector2(0.5f, 0.5f);
                box.anchoredPosition = new Vector2(wide ? i * (cell + Gap) + cell / 2 : cell / 2, -(top + (wide ? 0 : i * (tall + Gap)) + tall / 2));
                float edge = wide ? 11 : 20, left = Icon + edge + 11, inner = cell - 6;
                Ui.Place(cards[i].Badge, 0, 1, edge, -11, Icon, Icon);
                Ui.Place(cards[i].Name.rectTransform, 0, 1, left, wide ? -14 : -8, inner - left - 8, 24);
                Ui.Place(cards[i].More.rectTransform, wide ? 0 : 1, 1, wide ? left : -14, wide ? -37 : -11, 80, 18);
                cards[i].More.alignment = wide ? TextAnchor.UpperLeft : TextAnchor.UpperRight;
                Ui.Place(cards[i].Effect.rectTransform, 0, 1, wide ? 16 : left, wide ? -64 : -32, wide ? inner - 28 : inner - left - 12, wide ? 78 : 50);
            }
        }
    }

    /// <summary>Bricolages déjà pris, sous le chronomètre.</summary>
    internal sealed class TinkerBadges
    {
        private const float Size = 30, Pitch = 35;
        private readonly RectTransform[] boxes = new RectTransform[Tinkers.PerHero];
        private readonly IconGraphic[] icons = new IconGraphic[Tinkers.PerHero];
        private readonly Text[] marks = new Text[Tinkers.PerHero];
        private int shown = -1;

        public TinkerBadges(Transform safe)
        {
            for (int i = 0; i < boxes.Length; i++)
            {
                ShapeGraphic face = Ui.Panel(safe, "Bricolage pris", Ui.Sun, Ui.PlaqueCut);
                boxes[i] = face.rectTransform;
                icons[i] = IconGraphic.Create(face.transform, "gear", 20, Ui.Night);
                Ui.Place(icons[i].rectTransform, 0.5f, 0.5f, 0, 0, 20, 20);
                marks[i] = Ui.Label(face.transform, Ui.Title, 15, Ui.Light, TextAnchor.MiddleCenter, "+");
                Ui.Contour(marks[i], Ui.Night, 1.5f);
                Ui.Place(marks[i].rectTransform, 1, 0, 5, -5, 14, 16);
                face.gameObject.SetActive(false);
            }
        }

        public void Tick(Hero player)
        {
            int tricks = player?.Tricks ?? 0;
            if (tricks == shown) return;
            shown = tricks;
            float x = 8;
            for (int i = 0; i < boxes.Length; i++)
            {
                int level = Tinkers.Level(tricks, i);
                boxes[i].gameObject.SetActive(level > 0);
                if (level == 0) continue;
                icons[i].SetIcon(Tinkers.Of(player.Id, i).Icon);
                marks[i].gameObject.SetActive(level >= Tinkers.Top);
                Ui.Place(boxes[i], 0, 1, x, -48, Size, Size);
                x += Pitch;
            }
        }
    }
}
