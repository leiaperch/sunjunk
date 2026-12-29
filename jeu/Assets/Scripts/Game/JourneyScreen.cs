using System;
using Coop.Sim;
using Coop.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Coop.Game
{
    /// <summary>La Traversée : les niveaux le long d'une piste, et la fiche du niveau choisi.</summary>
    internal sealed class JourneyScreen
    {
        private sealed class Node
        {
            public RectTransform Box;
            public Button Button;
            public ShapeGraphic Face, Halo, Tag, Lock, Twist;
            public IconGraphic Icon;
            public Text Number;
            public readonly IconGraphic[] Stars = new IconGraphic[StarCount];
        }

        private sealed class Chest
        {
            public RectTransform Box;
            public Button Button;
            public ShapeGraphic Face;
            public IconGraphic Icon;
            public Text Label;
        }

        private sealed class Banner
        {
            public ShapeGraphic Face, Lock;
            public Text Name, Stars, Rule;
        }

        private const int StarCount = 3;
        private const float NodeSize = 66, HaloGrow = 10, Step = 104, BannerHeight = 80, BannerGap = 18, SheetHeight = 262, TwistRow = 26, ChestSize = 58, ChestSide = 0.17f, WideShare = 0.42f, TrackWidth = 14, Swing = 0.3f, Lead = 120;
        private static readonly Vector2[] NodeCut = { new Vector2(0.2f, 0.02f), new Vector2(0.84f, 0), new Vector2(1, 0.24f), new Vector2(0.96f, 0.82f), new Vector2(0.76f, 1), new Vector2(0.14f, 0.96f), new Vector2(0, 0.74f), new Vector2(0.03f, 0.2f) };
        private static readonly Color Dim = new Color(1, 1, 1, 0.22f);

        private readonly RectTransform root;
        private readonly PageHeader header;
        private readonly ScrollList list;
        private readonly Progress progress;
        private readonly Action click;
        private readonly Node[] nodes = new Node[Levels.Count];
        private readonly ShapeGraphic[] track = new ShapeGraphic[Levels.Count];
        private readonly Chest[] chests = new Chest[Progress.Chests];
        private readonly Banner[] banners = new Banner[Rules.ArenaCount];
        private readonly ShapeGraphic sheet, badge;
        private readonly IconGraphic badgeIcon, twistIcon;
        private readonly Text sheetName, sheetStory, twistText;
        private readonly IconGraphic[] feats = new IconGraphic[StarCount];
        private readonly Text[] featTexts = new Text[StarCount];
        private readonly Button play;
        private Edges placed;
        private int chosen = 1;
        private float sheetWidth;

        public JourneyScreen(Transform canvas, Progress progress, Action click, Action onPlay, Action onBack)
        {
            this.progress = progress;
            this.click = click;
            root = Ui.Stretch(Ui.Node("Traversée", canvas));
            PageHeader.Wall(root);
            header = new PageHeader(root, "La Traversée", onBack);
            list = new ScrollList(root);
            for (int i = 0; i < banners.Length; i++) banners[i] = MakeBanner((ArenaId)i);
            for (int i = 1; i < track.Length; i++)
                if (i % Levels.PerArena != 0) track[i] = Ui.Panel(list.Content, "Piste", Ui.Night2, Ui.PlaqueCut);
            for (int i = 0; i < nodes.Length; i++) nodes[i] = MakeNode(i + 1);
            for (int i = 0; i < chests.Length; i++) chests[i] = MakeChest(i);

            sheet = Ui.Panel(root, "Niveau", Ui.Night2, Ui.PauseCut);
            badge = Ui.Panel(sheet.transform, "Mission", Ui.Sun, NodeCut);
            badgeIcon = IconGraphic.Create(badge.transform, "star", 32, Ui.Night);
            Ui.Place(badgeIcon.rectTransform, 0.5f, 0.5f, 0, 0, 32, 32);
            sheetName = Ui.Label(sheet.transform, Ui.Title, 19, Ui.Light, TextAnchor.UpperLeft);
            sheetStory = Ui.Label(sheet.transform, Ui.Strong, 14, Ui.Light, TextAnchor.UpperLeft);
            sheetStory.horizontalOverflow = HorizontalWrapMode.Wrap;
            twistIcon = IconGraphic.Create(sheet.transform, "moon", 20, Ui.Acid);
            twistText = Ui.Label(sheet.transform, Ui.Strong, 14, Ui.Acid, TextAnchor.MiddleLeft);
            for (int i = 0; i < StarCount; i++)
            {
                feats[i] = IconGraphic.Create(sheet.transform, "star", 20, Ui.Sun);
                featTexts[i] = Ui.Label(sheet.transform, Ui.Strong, 14, Ui.Light, TextAnchor.MiddleLeft);
            }
            play = Ui.Block(sheet.transform, "Jouer", 26, Ui.Sun, Ui.SunCell, Ui.Night, onPlay);
        }

        public bool Visible
        {
            get => root.gameObject.activeSelf;
            set => root.gameObject.SetActive(value);
        }

        public void Show()
        {
            placed = default;
            header.SetNuts(progress.Nuts);
            chosen = progress.Level > 0 ? progress.Level : progress.Next;
            progress.Choose(chosen);
            Refresh();
        }

        public void Focus() => play.Select();

        public void Tick()
        {
            Edges e = Edges.Of(root);
            if (!e.Same(placed))
            {
                Arrange(e);
                Center();
            }
            float beat = Ui.ReduceMotion ? 1 : 1 + 0.05f * Mathf.Sin(Time.unscaledTime * 4);
            nodes[chosen - 1].Box.localScale = new Vector3(beat, beat, 1);
            for (int i = 0; i < chests.Length; i++)
                if (progress.ChestReady(i)) chests[i].Box.localRotation = Quaternion.Euler(0, 0, Ui.ReduceMotion ? 0 : 5 * Mathf.Sin(Time.unscaledTime * 9 + i) * Mathf.Max(0, Mathf.Sin(Time.unscaledTime * 2 + i)));
            list.Follow();
        }

        private void Choose(int level)
        {
            click();
            nodes[chosen - 1].Box.localScale = Vector3.one;
            chosen = level;
            progress.Choose(level);
            Refresh();
        }

        private void Open(int chest)
        {
            if (!progress.OpenChest(chest)) return;
            click();
            chests[chest].Box.localRotation = Quaternion.identity;
            header.SetNuts(progress.Nuts);
            Paint(chests[chest], chest);
        }

        private void Paint(Chest view, int chest)
        {
            bool ready = progress.ChestReady(chest), opened = progress.ChestOpened(chest);
            Loot loot = Progress.ChestLoot(chest);
            view.Button.interactable = ready;
            view.Face.color = ready ? Ui.Sun : Ui.Night2;
            view.Icon.SetIcon(opened ? "check" : "chest");
            view.Icon.color = ready ? Ui.Night : opened ? Ui.Acid : Ui.Armored;
            view.Label.text = opened ? "+" + loot.Nuts + " écrous" : ready ? "Ouvre-moi" : "Niveau " + (chest + 1) * Progress.ChestEvery;
            view.Label.color = ready ? Ui.Sun : opened ? Ui.Acid : Ui.Light;
        }

        private void Refresh()
        {
            for (int i = 0; i < nodes.Length; i++) Paint(i + 1);
            for (int i = 0; i < chests.Length; i++) Paint(chests[i], i);
            for (int i = 0; i < banners.Length; i++)
            {
                bool open = progress.Reachable(i * Levels.PerArena + 1);
                banners[i].Stars.text = progress.StarsIn((ArenaId)i) + " / " + Levels.PerArena * StarCount;
                banners[i].Lock.gameObject.SetActive(!open);
                banners[i].Rule.text = open ? Map.Of((ArenaId)i).Twist : Levels.StarsToOpen + " étoiles dans " + Map.Of((ArenaId)(i - 1)).Name + " pour l’ouvrir";
            }
            Level at = Levels.At(chosen);
            int won = progress.Stars(chosen);
            sheetName.text = "Niveau " + chosen + " · " + Wording.Name(chosen);
            sheetStory.text = Wording.Story(chosen);
            bool twisted = at.Hazard != Hazard.None;
            twistIcon.gameObject.SetActive(twisted);
            twistText.gameObject.SetActive(twisted);
            if (twisted)
            {
                twistIcon.SetIcon(Twists.Icon(at.Hazard));
                twistText.text = Twists.Name(at.Hazard) + " : " + char.ToLowerInvariant(Twists.Story(at.Hazard)[0]) + Twists.Story(at.Hazard).Substring(1);
            }
            Rows(twisted);
            badge.color = Wording.Tint(at.Mode);
            badgeIcon.SetIcon(Wording.ModeIcon(at.Mode));
            featTexts[0].text = "Gagne";
            featTexts[1].text = Levels.CalmDowns + " chutes au plus dans l’équipe";
            featTexts[2].text = Wording.Feat(chosen);
            for (int i = 0; i < StarCount; i++) feats[i].color = i < won ? Ui.Sun : Dim;
        }

        private void Paint(int level)
        {
            Node node = nodes[level - 1];
            ModeId mode = Levels.At(level).Mode;
            bool open = progress.Reachable(level);
            int stars = progress.Stars(level);
            node.Button.interactable = open;
            node.Face.color = open ? Wording.Tint(mode) : Ui.Night2;
            node.Lock.gameObject.SetActive(!open);
            node.Icon.color = open ? Ui.Night : Ui.Armored;
            node.Halo.gameObject.SetActive(level == chosen);
            if (node.Twist != null) node.Twist.gameObject.SetActive(open);
            for (int i = 0; i < StarCount; i++)
            {
                node.Stars[i].gameObject.SetActive(open);
                node.Stars[i].color = i < stars ? Ui.Sun : Dim;
            }
            if (track[level - 1] != null) track[level - 1].color = open ? Wording.Tint(Levels.At(level).Arena) : Ui.Night2;
        }

        private void Arrange(in Edges e)
        {
            placed = e;
            float top = header.Layout(e), width = e.Width - e.Left - e.Right, room = e.Height - top - e.Bottom;
            float aside = e.Wide ? width * WideShare : width;
            if (e.Wide)
            {
                Ui.Place(sheet.rectTransform, 1, 1, -e.Right, -top, aside, room);
                list.Place(e.Left, top, width - aside - BannerGap, room);
            }
            else
            {
                Ui.Place(sheet.rectTransform, 0, 0, e.Left, e.Bottom, aside, SheetHeight);
                list.Place(e.Left, top, width, room - SheetHeight - 10);
            }
            Fill(aside);
            Trace();
        }

        private void Fill(float width)
        {
            Ui.Place(badge.rectTransform, 0, 1, 12, -12, 52, 52);
            Ui.Place(sheetName.rectTransform, 0, 1, 76, -13, width - 88, 24);
            Ui.Place(sheetStory.rectTransform, 0, 1, 76, -37, width - 88, 38);
            Ui.Place(twistIcon.rectTransform, 0, 1, 16, -80, 20, 20);
            Ui.Place(twistText.rectTransform, 0, 1, 44, -79, width - 56, 22);
            sheetWidth = width;
            Rows(Levels.At(chosen).Hazard != Hazard.None);
            Ui.Place((RectTransform)play.transform, 0.5f, 0, 0, 12, width - 24, 56);
        }

        /// <summary>Pose les trois étoiles à gagner, sous l'aléa quand il y en a un.</summary>
        private void Rows(bool twisted)
        {
            float top = twisted ? 80 + TwistRow : 80;
            for (int i = 0; i < StarCount; i++)
            {
                Ui.Place(feats[i].rectTransform, 0, 1, 16, -top - i * 26, 20, 20);
                Ui.Place(featTexts[i].rectTransform, 0, 1, 44, 1 - top - i * 26, sheetWidth - 56, 22);
            }
        }

        /// <summary>Pose les bandeaux, les niveaux en lacets et les tronçons de piste.</summary>
        private void Trace()
        {
            float y = 0, width = list.Width;
            Vector2 last = default;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (i % Levels.PerArena == 0)
                {
                    Banner banner = banners[i / Levels.PerArena];
                    ScrollList.Put(banner.Face.rectTransform, 0, y, width, BannerHeight);
                    Ui.Place(banner.Name.rectTransform, 0, 1, 14, -9, width - 130, 24);
                    Ui.Place(banner.Rule.rectTransform, 0, 1, 18, -34, width - 62, 40);
                    y += BannerHeight + BannerGap;
                }
                var center = new Vector2(width * (0.5f + Swing * Mathf.Sin((i % Levels.PerArena + 0.5f) * Mathf.PI / 2)), y + NodeSize / 2);
                ScrollList.Put(nodes[i].Box, center.x - NodeSize / 2, y, NodeSize, NodeSize);
                if (track[i] != null) Lay(track[i].rectTransform, last, center);
                if ((i + 1) % Progress.ChestEvery == 0)
                {
                    Chest chest = chests[(i + 1) / Progress.ChestEvery - 1];
                    ScrollList.Put(chest.Box, width * ChestSide - ChestSize / 2, y, ChestSize, ChestSize);
                }
                last = center;
                y += Step;
                if (i % Levels.PerArena == Levels.PerArena - 1) y += BannerGap;
            }
            list.Fit(y);
        }

        private static void Lay(RectTransform strip, Vector2 from, Vector2 to)
        {
            Vector2 way = to - from, mid = (from + to) / 2;
            strip.anchorMin = strip.anchorMax = new Vector2(0, 1);
            strip.pivot = new Vector2(0.5f, 0.5f);
            strip.anchoredPosition = new Vector2(ScrollList.Pad + mid.x, -ScrollList.Pad - mid.y);
            strip.sizeDelta = new Vector2(way.magnitude, TrackWidth);
            strip.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
        }

        /// <summary>Fait défiler la piste jusqu'au niveau choisi.</summary>
        private void Center()
        {
            float y = -nodes[chosen - 1].Box.anchoredPosition.y - Lead, most = Mathf.Max(0, list.Content.sizeDelta.y - list.View.sizeDelta.y);
            list.Content.anchoredPosition = new Vector2(list.Content.anchoredPosition.x, Mathf.Clamp(y, 0, most));
        }

        private Banner MakeBanner(ArenaId arena)
        {
            var banner = new Banner { Face = Ui.Panel(list.Content, "Arène", Wording.Tint(arena), Ui.PauseCut) };
            Transform at = banner.Face.transform;
            banner.Name = Ui.Label(at, Ui.Title, 18, Ui.Night, TextAnchor.UpperLeft, Map.Of(arena).Name);
            banner.Rule = Ui.Label(at, Ui.Strong, 14, Ui.Night, TextAnchor.UpperLeft);
            banner.Rule.horizontalOverflow = HorizontalWrapMode.Wrap;
            banner.Stars = Ui.Label(at, Ui.Strong, 16, Ui.Night, TextAnchor.MiddleRight);
            Ui.Place(banner.Stars.rectTransform, 1, 1, -38, -8, 70, 24);
            Ui.Place(IconGraphic.Create(at, "star", 20, Ui.Night).rectTransform, 1, 1, -13, -9, 20, 20);
            banner.Lock = Ui.Disc(at, "Fermée", Ui.Night, 26);
            Ui.Place(banner.Lock.rectTransform, 1, 0, -13, 5, 26, 26);
            Ui.Place(IconGraphic.Create(banner.Lock.transform, "lock", 15, Ui.Light).rectTransform, 0.5f, 0.5f, 0, 0, 15, 15);
            return banner;
        }

        private Chest MakeChest(int chest)
        {
            var view = new Chest { Box = Ui.Node("Coffre " + (chest + 1), list.Content) };
            view.Face = Ui.Panel(view.Box, "Bouton", Ui.Night2, NodeCut);
            Ui.Stretch(view.Face.rectTransform);
            view.Button = Ui.Clickable(view.Face, () => Open(chest));
            view.Icon = IconGraphic.Create(view.Face.transform, "chest", 34, Ui.Night);
            Ui.Place(view.Icon.rectTransform, 0.5f, 0.5f, 0, 0, 34, 34);
            view.Label = Ui.Label(view.Box, Ui.Strong, 14, Ui.Light);
            Ui.Contour(view.Label, Ui.Night, 1.5f);
            Ui.Place(view.Label.rectTransform, 0.5f, 0, 0, -22, 110, 20);
            Ui.Ring(view.Button, NodeCut);
            return view;
        }

        /// <summary>Pastille en haut à droite d'un niveau : son aléa, ou le second monstre d'un duo.</summary>
        private static ShapeGraphic MakeTwist(Transform face, Level at)
        {
            if (at.Hazard == Hazard.None && at.Guest == null) return null;
            ShapeGraphic twist = Ui.Disc(face, "Aléa", Ui.Night, 28);
            Ui.Place(twist.rectTransform, 1, 1, 8, 8, 28, 28);
            string icon = at.Guest is ModeId guest ? Wording.ModeIcon(guest) : Twists.Icon(at.Hazard);
            Ui.Place(IconGraphic.Create(twist.transform, icon, 19, Ui.Acid).rectTransform, 0.5f, 0.5f, 0, 0, 19, 19);
            return twist;
        }

        private Node MakeNode(int level)
        {
            var node = new Node { Box = Ui.Node("Niveau " + level, list.Content) };
            node.Halo = Ui.Panel(node.Box, "Choisi", Ui.Light, NodeCut);
            node.Halo.raycastTarget = false;
            Ui.Place(node.Halo.rectTransform, 0.5f, 0.5f, 0, 0, NodeSize + HaloGrow, NodeSize + HaloGrow);
            node.Face = Ui.Panel(node.Box, "Bouton", Ui.Night2, NodeCut);
            Ui.Stretch(node.Face.rectTransform);
            node.Button = Ui.Clickable(node.Face, () => Choose(level));
            node.Icon = IconGraphic.Create(node.Face.transform, Wording.ModeIcon(Levels.At(level).Mode), 34, Ui.Night);
            Ui.Place(node.Icon.rectTransform, 0.5f, 0.5f, 0, 0, 34, 34);
            node.Tag = Ui.Disc(node.Face.transform, "Numéro", Ui.Night, 26);
            Ui.Place(node.Tag.rectTransform, 0, 1, -6, 6, 26, 26);
            node.Number = Ui.Label(node.Tag.transform, Ui.Strong, 14, Ui.Light, TextAnchor.MiddleCenter, level.ToString());
            Ui.Stretch(node.Number.rectTransform);
            node.Twist = MakeTwist(node.Face.transform, Levels.At(level));
            node.Lock = Ui.Disc(node.Face.transform, "Fermé", Ui.Night, 24);
            Ui.Place(node.Lock.rectTransform, 1, 0, 5, -5, 24, 24);
            Ui.Place(IconGraphic.Create(node.Lock.transform, "lock", 14, Ui.Light).rectTransform, 0.5f, 0.5f, 0, 0, 14, 14);
            for (int i = 0; i < StarCount; i++)
            {
                node.Stars[i] = IconGraphic.Create(node.Face.transform, "star", 18, Ui.Sun);
                Ui.Place(node.Stars[i].rectTransform, 0.5f, 0, (i - 1) * 20, -21, 18, 18);
            }
            Ui.Ring(node.Button, NodeCut);
            return node;
        }
    }
}
