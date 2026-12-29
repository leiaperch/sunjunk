using System;
using System.Collections.Generic;
using Coop.Sim;
using Coop.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Coop.Game
{
    /// <summary>Accueil : l'équipe au centre, les pages de chaque côté, la partie choisie et « Jouer » en bas.</summary>
    internal sealed class HomeScreen
    {
        /// <summary>Compteur de butin qui monte jusqu'à sa valeur.</summary>
        private sealed class Counter
        {
            public RectTransform Box;
            public Text Count;
            public float Shown = -1;
        }

        private sealed class Tag
        {
            public RectTransform Box;
            public ShapeGraphic Face;
            public Text Name;
        }

        private const float Margin = 20, Row = 40, Gear = 48, PlayHeight = 72, CardHeight = 84, SideWidth = 84, SideHeight = 72, WideWidth = 230, Gap = 10, CountTime = 0.9f, SafeTop = 14, SafeBottom = 18, Purse = 88;
        private static readonly string[] Icons = { "nut", "scrap" };

        private readonly RectTransform root, settings, match, play, name, stage;
        private readonly RectTransform[] left, right;
        private readonly GameObject campBadge, chestBadge, awardBadge;
        private readonly Counter[] purses = new Counter[2];
        private readonly Tag[] allies = new Tag[2];
        private readonly ShapeGraphic band, mission;
        private readonly IconGraphic missionIcon;
        private readonly Text title, role, arena, mode, best;
        private readonly Button start;
        private readonly Progress progress;

        public HomeScreen(Transform canvas, Progress progress, Action onPlay, Action<Menu.Page> onOpen, Action onOnline, Action onSheet, Action<int> onAlly, Action onSettings)
        {
            this.progress = progress;
            root = Ui.Stretch(Ui.Node("Accueil", canvas));

            Image touch = Ui.Node("Voir le champion", root).gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            Ui.Clickable(touch, onSheet);
            stage = touch.rectTransform;

            for (int i = 0; i < purses.Length; i++) purses[i] = MakePurse(Icons[i]);
            settings = (RectTransform)Ui.Block(root, "", 0, Ui.Night2, Ui.Night, Ui.Light, onSettings, "gear").transform;

            name = Ui.Node("Champion", root);
            title = Ui.Label(name, Ui.Title, 30, Ui.Light);
            Ui.Contour(title, Ui.Night, 2);
            Ui.Place(title.rectTransform, 0.5f, 1, 0, 0, 240, 36);
            band = Ui.Panel(name, "Classe", Ui.Light, Ui.PlaqueCut);
            Ui.Place(band.rectTransform, 0.5f, 0, 0, 0, 112, 26);
            role = Ui.Label(band.transform, Ui.Strong, 14, Ui.Night);
            Ui.Stretch(role.rectTransform);
            for (int i = 0; i < allies.Length; i++)
            {
                int slot = i + 1;
                allies[i] = MakeTag(() => onAlly(slot));
            }

            left = new[]
            {
                Side("Champions", "team", Ui.Mint, () => onOpen(Menu.Page.Roster)),
                Side("Boutique", "shop", Ui.Mint, () => onOpen(Menu.Page.Shop)),
                Side("Succès", "trophy", Ui.Mint, () => onOpen(Menu.Page.Awards)),
            };
            var others = new List<RectTransform>
            {
                Side("Camp", "camp", Ui.Light, () => onOpen(Menu.Page.Camp)),
                Side("Classes", "shield", Ui.Light, () => onOpen(Menu.Page.Classes)),
            };
            if (onOnline != null) others.Add(Side("En ligne", "online", Ui.Light, onOnline));
            right = others.ToArray();
            awardBadge = Badge(left[2]);
            campBadge = Badge(right[0]);

            match = MakeMatch(() => onOpen(Menu.Page.Events), out mission, out missionIcon, out mode, out arena, out best);
            chestBadge = Badge(match);
            start = Ui.Block(root, "Jouer", 34, Ui.Sun, Ui.SunCell, Ui.Night, onPlay);
            play = (RectTransform)start.transform;
        }

        public bool Visible
        {
            get => root.gameObject.activeSelf;
            set => root.gameObject.SetActive(value);
        }

        private bool Wide => root.rect.width > root.rect.height;

        /// <summary>Décalage de l'image, en fraction de demi-écran, pour dégager le bas.</summary>
        public Vector2 Shift => Wide ? new Vector2(-0.07f, -0.04f) : new Vector2(0, 0.12f);

        public void Refresh()
        {
            HeroId id = progress.Team(0);
            Profile profile = Profile.Of(id);
            title.text = Config.Hero(id).Name;
            role.text = profile.Role;
            band.color = profile.Tint;
            for (int i = 0; i < allies.Length; i++)
            {
                HeroId ally = progress.Team(i + 1);
                allies[i].Name.text = Config.Hero(ally).Name;
                allies[i].Face.color = Profile.Of(ally).Tint;
            }
            Rules rules = progress.Rules;
            mode.text = rules.Level > 0 ? Wording.Name(rules.Level) : Wording.Mode(rules.Mode);
            mission.color = Wording.Tint(rules.Mode);
            missionIcon.SetIcon(Wording.ModeIcon(rules.Mode));
            arena.text = (rules.Level > 0 ? "Niveau " + rules.Level + " · " : "") + Map.Of(rules.Arena).Name;
            best.text = rules.Level > 0 ? Wording.Stars(progress.Stars(rules.Level)) : Wording.Record(progress, rules.Arena, rules.Mode);
            awardBadge.SetActive(progress.AnyClaim());
            campBadge.SetActive(progress.AnyCraft());
            chestBadge.SetActive(progress.AnyChest());
        }

        public void Focus() => start.Select();

        /// <summary>Place chaque bloc, puis les noms au-dessus des têtes.</summary>
        public void Tick(float dt, Showcase showcase)
        {
            Count(dt);
            Rect safe = Ui.Safe;
            float unit = root.rect.height / Mathf.Max(1, Ui.Display.y);
            float top = Mathf.Max(SafeTop, (Ui.Display.y - safe.yMax) * unit + 6), bottom = Mathf.Max(SafeBottom, safe.yMin * unit + 8);
            float left = Mathf.Max(Margin, safe.xMin * unit + 8), right = Mathf.Max(Margin, (Ui.Display.x - safe.xMax) * unit + 8);
            float width = root.rect.width - left - right;
            bool wide = Wide;
            Ui.Place(settings, 1, 1, -right, -top, Gear, Gear);
            float cell = Mathf.Min(Purse, (width - Gear - Gap - 8) / purses.Length);
            for (int i = 0; i < purses.Length; i++) Ui.Place(purses[i].Box, 0, 1, left + i * (cell + 8), -top - 4, cell, Row);
            ArrangeFoot(wide, left, right, bottom, width);
            Vector2 centre = Follow(showcase.Crown(0), wide ? 46 : 64);
            Ui.Place(name, 0, 0, centre.x - 120, centre.y, 240, 66);
            Vector2 near = Follow(showcase.Crown(1), 10), far = Follow(showcase.Crown(2), 10);
            float line = Mathf.Max(near.y, far.y);
            for (int i = 0; i < allies.Length; i++) Ui.Place(allies[i].Box, 0, 0, Mathf.Clamp((i == 0 ? near : far).x - 54, 6, root.rect.width - 114), line, 108, 44);
            Ui.Place(stage, 0, 0, centre.x - 70, centre.y - (wide ? 240 : 270), 140, 230);
        }

        /// <summary>Bas de l'écran et colonnes de boutons ; en paysage, ceux de droite passent en rang au-dessus de la carte.</summary>
        private void ArrangeFoot(bool wide, float edge, float other, float bottom, float width)
        {
            float foot = wide ? WideWidth : width;
            float above = bottom + PlayHeight + Gap;
            Ui.Place(play, wide ? 1 : 0, 0, wide ? -other : edge, bottom, foot, PlayHeight);
            Ui.Place(match, wide ? 1 : 0, 0, wide ? -other : edge, above, foot, CardHeight);
            float stack = wide ? bottom : above + CardHeight + Gap;
            for (int i = 0; i < left.Length; i++) Ui.Place(left[i], 0, 0, edge, stack + (left.Length - 1 - i) * (SideHeight + Gap), SideWidth, SideHeight);
            float cell = (WideWidth - Gap * (right.Length - 1)) / right.Length;
            for (int i = 0; i < right.Length; i++)
            {
                if (wide) Ui.Place(right[i], 1, 0, -other - (right.Length - 1 - i) * (cell + Gap), above + CardHeight + Gap, cell, SideHeight);
                else Ui.Place(right[i], 1, 0, -other, stack + (left.Length - 1 - i) * (SideHeight + Gap), SideWidth, SideHeight);
            }
        }

        private Vector2 Follow(Vector2 view, float above) => new Vector2(view.x * root.rect.width, view.y * root.rect.height + above);

        private void Count(float dt)
        {
            Loot stock = progress.Stock;
            for (int i = 0; i < purses.Length; i++)
            {
                int goal = i == 0 ? stock.Nuts : stock.Scrap;
                Counter purse = purses[i];
                if (purse.Shown == goal) continue;
                int before = Mathf.FloorToInt(purse.Shown);
                bool still = purse.Shown < 0 || Ui.ReduceMotion;
                purse.Shown = still ? goal : Mathf.MoveTowards(purse.Shown, goal, Mathf.Max(3, goal - purse.Shown) * dt / CountTime * 2);
                purse.Box.localScale = Vector3.one * (purse.Shown == goal ? 1 : 1.05f);
                if (still || Mathf.FloorToInt(purse.Shown) != before) purse.Count.text = Mathf.FloorToInt(purse.Shown).ToString();
            }
        }

        private Counter MakePurse(string icon)
        {
            ShapeGraphic back = Ui.Panel(root, icon, Ui.Fade(Ui.Night, 0.86f), Ui.PauseCut);
            Ui.Place(IconGraphic.Create(back.transform, icon, 22, Ui.Sun).rectTransform, 0, 0.5f, 8, 0, 22, 22);
            Text count = Ui.Label(back.transform, Ui.Title, 16, Ui.Light, TextAnchor.MiddleLeft);
            Ui.Place(count.rectTransform, 0, 0.5f, 34, 0, 52, 24);
            return new Counter { Box = back.rectTransform, Count = count };
        }

        private Tag MakeTag(Action onClick)
        {
            Image touch = Ui.Node("Changer d'allié", root).gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            Button button = Ui.Clickable(touch, onClick);
            ShapeGraphic face = Ui.Panel(touch.transform, "Plaque", Ui.Light, Ui.PlaqueCut);
            Ui.Place(face.rectTransform, 0.5f, 0.5f, 0, 0, 108, 32);
            Text label = Ui.Label(face.transform, Ui.Title, 14, Ui.Night);
            Ui.Place(label.rectTransform, 0, 0.5f, 6, 0, 72, 24);
            Ui.Place(IconGraphic.Create(face.transform, "swap", 18, Ui.Night).rectTransform, 1, 0.5f, -9, 0, 18, 18);
            Ui.Ring(button, Ui.PlaqueCut);
            return new Tag { Box = touch.rectTransform, Face = face, Name = label };
        }

        private RectTransform Side(string label, string icon, Color face, Action onClick) =>
            (RectTransform)Ui.Block(root, label, 11, face, face == Ui.Mint ? Ui.Hex(0x13936b) : Ui.Armored, Ui.Night, onClick, icon).transform;

        /// <summary>Pastille à point central : signale une action possible.</summary>
        private static GameObject Badge(RectTransform on)
        {
            ShapeGraphic disc = Ui.Disc(on, "Pastille", Ui.Pink, 22);
            Ui.Place(disc.rectTransform, 1, 1, 6, 6, 22, 22);
            Ui.Disc(disc.transform, "Point", Ui.Light, 8);
            return disc.gameObject;
        }

        /// <summary>Carte de la partie choisie.</summary>
        private RectTransform MakeMatch(Action onClick, out ShapeGraphic tile, out IconGraphic icon, out Text name, out Text place, out Text record)
        {
            ShapeGraphic back = Ui.Panel(root, "Parties", Ui.Night, Ui.PauseCut);
            Button button = Ui.Clickable(back, onClick);
            tile = Ui.Panel(back.transform, "Mission", Ui.Sun, Ui.PauseCut);
            Ui.Place(tile.rectTransform, 0, 0.5f, 8, 0, 56, 68);
            icon = IconGraphic.Create(tile.transform, "star", 36, Ui.Night);
            Ui.Place(icon.rectTransform, 0.5f, 0.5f, 0, 0, 36, 36);
            name = CardLine(back.transform, Ui.Title, 16, Ui.Light, 22);
            place = CardLine(back.transform, Ui.Strong, 14, Ui.Sun, 0);
            record = CardLine(back.transform, Ui.Strong, 13, Ui.Light, -20);
            Ui.Place(IconGraphic.Create(back.transform, "next", 18, Ui.Sun).rectTransform, 1, 0.5f, -10, 0, 18, 18);
            Ui.Ring(button, Ui.PauseCut);
            return back.rectTransform;
        }

        private static Text CardLine(Transform card, Font font, int size, Color color, float y)
        {
            Text line = Ui.Label(card, font, size, color, TextAnchor.MiddleLeft);
            RectTransform rect = line.rectTransform;
            rect.anchorMin = new Vector2(0, 0.5f);
            rect.anchorMax = new Vector2(1, 0.5f);
            rect.offsetMin = new Vector2(72, y - 11);
            rect.offsetMax = new Vector2(-30, y + 11);
            return line;
        }
    }
}
