using System;
using System.Collections.Generic;
using Coop.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Coop.UI
{
    /// <summary>Cartes de pause et de fin, reconstruites quand l'écran change.</summary>
    public sealed class Dialogs : MonoBehaviour
    {
        private const float CardWidth = 400, WideCard = 680, Margin = 16, PadX = 22, PadY = 24, Gap = 10, LootHeight = 66, StarSize = 44;
        private const float FactHeight = 58;

        private RectTransform root, safe, content;
        private Action build;
        private Vector2 lastScreen;
        private Rect lastSafe;
        private float width, cursor;
        private bool wide;
        private Sounds sounds;
        private Music music;

        public bool Open => root.gameObject.activeSelf;

        public static Dialogs Create(Transform canvas, Sounds sounds, Music music)
        {
            Ui.EnsureInput(canvas);
            RectTransform rect = Ui.Stretch(Ui.Node("Dialogues", canvas));
            var dialogs = rect.gameObject.AddComponent<Dialogs>();
            dialogs.root = rect;
            dialogs.sounds = sounds;
            dialogs.music = music;
            rect.gameObject.SetActive(false);
            return dialogs;
        }

        public void ShowPause(Action onResume, Action onQuit)
        {
            build = () =>
            {
                Begin();
                Heading("Pause", Ui.Acid);
                Button resume = Plaque("Reprendre", false, onResume);
                Switches();
                Plaque("Quitter la partie", true, onQuit);
                End(resume);
            };
            Present();
        }

        /// <param name="daily">Écrous de la chasse du jour, ou 0.</param>
        /// <param name="trophies">Noms des succès atteints pendant la partie.</param>
        public void ShowEnd(EndCard card)
        {
            build = () =>
            {
                Begin();
                Heading(card.Title, card.Won ? Ui.Acid : Ui.Soft);
                if (card.Stars >= 0) StarRow(card.Stars);
                Paragraph(card.Text);
                cursor += 16;
                Spoils(card);
                if (card.Daily > 0) Fact("calendar", Ui.Sun, "Défi du jour réussi : " + card.Daily + " écrous en plus.");
                foreach (string trophy in card.Trophies) Fact("trophy", Ui.Acid, "Succès : " + trophy);
                bool more = card.OnNext != null;
                Button first = more ? Plaque(card.NextLabel, false, card.OnNext) : null;
                Button again = Plaque(card.AgainLabel, more, card.OnAgain);
                Pair(again, Plaque(card.QuitLabel, true, card.OnQuit));
                End(first ?? again);
            };
            Present();
        }

        private void StarRow(int stars)
        {
            for (int i = 0; i < 3; i++)
                Row(IconGraphic.Create(content, "star", StarSize, i < stars ? Ui.Sun : Ui.Night2).rectTransform, i * (StarSize + 6), StarSize, StarSize);
            cursor += StarSize + 4;
        }

        /// <summary>Range les pièces gagnées en tuiles, sans montrer celles qui manquent.</summary>
        private void Spoils(EndCard card)
        {
            var won = new List<(string Icon, string Label, int Count)>();
            if (card.Pieces)
            {
                if (card.Loot.Horns > 0) won.Add(("horn", "Pointes", card.Loot.Horns));
                if (card.Loot.Tail > 0) won.Add(("tail", "Panaches", card.Loot.Tail));
                if (card.Loot.Machine > 0) won.Add(("machine", "Machines", card.Loot.Machine));
                if (card.Loot.Scrap > 0) won.Add(("scrap", "Ferraille", card.Loot.Scrap));
            }
            if (card.Loot.Nuts > 0 || !card.Lesson) won.Add(("nut", "Écrous", card.Loot.Nuts));
            if (won.Count == 0) return;
            int columns = Mathf.Min(won.Count, wide ? 5 : 2);
            for (int i = 0; i < won.Count; i++)
            {
                bool alone = i == won.Count - 1 && i % columns == 0;
                float cell = alone ? width : (width - Gap * (columns - 1)) / columns;
                Item(i % columns, cell, won[i].Icon, won[i].Label, won[i].Count);
                if (i % columns == columns - 1 || i == won.Count - 1) cursor += LootHeight + Gap;
            }
            cursor += 4;
        }

        public void ShowSettings(Action onClose, Action onLesson)
        {
            build = () =>
            {
                Begin();
                Heading("Réglages", Ui.Acid);
                Switches();
                Paragraph("Version " + Application.version);
                Button lesson = Plaque("Jouer le tuto", true, onLesson);
                Button close = Plaque("Fermer", false, onClose);
                Pair(lesson, close);
                End(close);
            };
            Present();
        }

        public void Hide()
        {
            build = null;
            Clear();
            root.gameObject.SetActive(false);
        }

        private void Present()
        {
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            build();
        }

        private void Update()
        {
            if (build != null && (lastScreen != new Vector2(Ui.Display.x, Ui.Display.y) || lastSafe != Ui.Safe)) build();
        }

        /// <summary>Ajoute les boutons des bruitages et de la musique.</summary>
        private void Switches()
        {
            Button effects = Switch("Bruitages", () => sounds.Enabled, on => sounds.Enabled = on);
            Pair(effects, Switch("Musique", () => music.Enabled, on => music.Enabled = on));
        }

        private Button Switch(string name, Func<bool> read, Action<bool> write)
        {
            Text label = null;
            Button toggle = Plaque(SwitchLabel(name, read()), true, () =>
            {
                write(!read());
                sounds.Click();
                label.text = SwitchLabel(name, read());
            });
            label = toggle.GetComponentInChildren<Text>();
            return toggle;
        }

        private static string SwitchLabel(string name, bool on) => name + (on ? " : oui" : " : non");

        private void Clear()
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                GameObject child = root.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        private void Begin()
        {
            Clear();
            lastScreen = new Vector2(Ui.Display.x, Ui.Display.y);
            lastSafe = Ui.Safe;

            ShapeGraphic veil = Ui.Panel(root, "Voile", Ui.Fade(Ui.Night, 0.62f));
            veil.raycastTarget = true;
            Ui.Stretch(veil.rectTransform);

            safe = Ui.Node("Zone sure", root);
            safe.anchorMin = new Vector2(lastSafe.xMin / lastScreen.x, lastSafe.yMin / lastScreen.y);
            safe.anchorMax = new Vector2(lastSafe.xMax / lastScreen.x, lastSafe.yMax / lastScreen.y);
            safe.offsetMin = safe.offsetMax = Vector2.zero;

            content = Ui.Node("Contenu", safe);
            float scale = root.GetComponentInParent<Canvas>().scaleFactor;
            wide = lastSafe.width > lastSafe.height;
            width = Mathf.Min(wide ? WideCard : CardWidth, lastSafe.width / scale - Margin * 2) - PadX * 2;
            cursor = PadY;
        }

        /// <summary>Pose la carte, défilante si elle dépasse la hauteur disponible.</summary>
        private void End(Button focus)
        {
            float scale = root.GetComponentInParent<Canvas>().scaleFactor;
            float height = cursor + PadY;
            float shown = Mathf.Min(height, lastSafe.height / scale - Margin * 2);

            ShapeGraphic card = Ui.Panel(safe, "Carte", Ui.Night);
            card.raycastTarget = true;
            Ui.Place(card.rectTransform, 0.5f, 0.5f, 0, 0, width + PadX * 2, shown);
            card.gameObject.AddComponent<RectMask2D>();
            content.SetParent(card.transform, false);
            Ui.Place(content, 0.5f, 1, 0, 0, width + PadX * 2, height);

            var scroll = card.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = card.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(focus.gameObject);
        }

        private void Row(RectTransform rect, float x, float w, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(PadX + x, -cursor);
            rect.sizeDelta = new Vector2(w, height);
        }

        private void Heading(string value, Color color)
        {
            Text title = Ui.Label(content, Ui.Title, 30, color, TextAnchor.UpperLeft, value);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 20;
            title.resizeTextMaxSize = 30;
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            Row(title.rectTransform, 0, width, 40);
            cursor += 40;
        }

        private void Paragraph(string value)
        {
            Text text = Ui.Label(content, Ui.Body, 16, Ui.Light, TextAnchor.UpperLeft, value);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            cursor += 8;
            Row(text.rectTransform, 0, width, 0);
            float height = Mathf.Ceil(text.preferredHeight);
            text.rectTransform.sizeDelta = new Vector2(width, height);
            cursor += height;
        }

        private void Fact(string icon, Color tint, string value)
        {
            RectTransform picture = IconGraphic.Create(content, icon, 30, tint).rectTransform;
            Row(picture, 0, 30, 30);
            Text text = Ui.Label(content, Ui.Body, 16, Ui.Light, TextAnchor.UpperLeft, value);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            Row(text.rectTransform, 44, width - 44, FactHeight);
            cursor += Mathf.Max(36, Mathf.Ceil(text.preferredHeight)) + 12;
        }

        private Button Plaque(string label, bool soft, Action onClick)
        {
            cursor += 12;
            Button button = Ui.Plaque(content, label, soft ? Ui.Night2 : Ui.Acid, soft ? Ui.Light : Ui.Night, onClick);
            Row((RectTransform)button.transform, 0, width, Ui.PlaqueHeight);
            cursor += Ui.PlaqueHeight;
            return button;
        }

        /// <summary>Range les deux derniers boutons côte à côte quand l'écran est couché.</summary>
        private void Pair(Button first, Button second)
        {
            if (!wide) return;
            cursor -= Ui.PlaqueHeight * 2 + 12;
            float half = (width - Gap) / 2;
            Row((RectTransform)first.transform, 0, half, Ui.PlaqueHeight);
            Row((RectTransform)second.transform, half + Gap, half, Ui.PlaqueHeight);
            cursor += Ui.PlaqueHeight;
        }

        private void Item(int column, float cell, string icon, string label, int count)
        {
            ShapeGraphic box = Ui.Panel(content, label, Ui.Night2);
            Row(box.rectTransform, column * (cell + Gap), cell, LootHeight);
            IconGraphic graphic = IconGraphic.Create(box.transform, icon, 34, Ui.Sun);
            Ui.Place(graphic.rectTransform, 0, 0.5f, 10, 0, 34, 34);
            Text number = Ui.Label(box.transform, Ui.Title, 22, Ui.Light, TextAnchor.MiddleLeft, "×" + count);
            Ui.Place(number.rectTransform, 0, 0.5f, 54, 10, cell - 60, 26);
            Text name = Ui.Label(box.transform, Ui.Body, 16, Ui.Light, TextAnchor.MiddleLeft, label);
            Ui.Place(name.rectTransform, 0, 0.5f, 54, -13, cell - 60, 22);
            if (count == 0) box.gameObject.AddComponent<CanvasGroup>().alpha = 0.6f;
        }
    }
}
