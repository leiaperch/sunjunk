using System;
using Coop.Sim;
using Coop.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Coop.Game
{
    /// <summary>Parties : la chasse du jour, le choix de l'arène et du mode, puis « Jouer ».</summary>
    internal sealed class EventsScreen
    {
        private sealed class Choice
        {
            public RectTransform Box;
            public Button Button;
            public ShapeGraphic Face;
            public IconGraphic Icon;
            public Text Name, Story;
            public GameObject Check;
        }

        private const float CardHeight = 84, DuelHeight = 104, ArenaHeight = 48, ModeHeight = 104, PlayHeight = 64, Gap = 8, Section = 14, TextLeft = 50, CheckRoom = 42, WideShare = 0.31f, HeadHeight = 26;
        private const int Columns = 2, WideColumns = 3;
        private static readonly ModeId[] Fights = { ModeId.Duel, ModeId.Sunfight }, Missions = { ModeId.Convoy, ModeId.Harvest, ModeId.Guard, ModeId.Crab, ModeId.Ostrich, ModeId.Cat, ModeId.Caterpillar, ModeId.Octopus, ModeId.Mole, ModeId.Nests, ModeId.Swarm, ModeId.Hunt, ModeId.Rage };
        private const string Closed = "Gagne une partie pour l’ouvrir";

        private readonly RectTransform root;
        private readonly PageHeader header;
        private readonly ScrollList list;
        private readonly Choice daily, journey;
        private readonly Choice[] arenas = new Choice[Rules.ArenaCount], fights = new Choice[Fights.Length], missions = new Choice[Missions.Length];
        private readonly Text fightHead, missionHead;
        private readonly Button play;
        private readonly Progress progress;
        private readonly Action click;
        private Edges placed;
        private int day = -1, hours = -1;

        public EventsScreen(Transform canvas, Progress progress, Action click, Action onPlay, Action onDaily, Action onJourney, Action onBack)
        {
            this.progress = progress;
            this.click = click;
            root = Ui.Stretch(Ui.Node("Parties", canvas));
            PageHeader.Wall(root);
            header = new PageHeader(root, "Parties", onBack);
            list = new ScrollList(root);
            journey = MakeChoice(list.Content, "road", onJourney);
            journey.Name.text = "La Traversée";
            daily = MakeChoice(list.Content, "calendar", onDaily);
            fightHead = Ui.Label(list.Content, Ui.Title, 15, Ui.Light, TextAnchor.LowerLeft, "Contre une autre équipe");
            missionHead = Ui.Label(list.Content, Ui.Title, 15, Ui.Light, TextAnchor.LowerLeft, "Partie libre");
            for (int i = 0; i < arenas.Length; i++)
            {
                var arena = (ArenaId)i;
                arenas[i] = MakeChoice(list.Content, "map", () => Choose(arena, progress.Mode));
                arenas[i].Name.text = Map.Of(arena).Name;
            }
            Make(fights, Fights);
            Make(missions, Missions);
            play = Ui.Block(root, "Jouer", 30, Ui.Sun, Ui.SunCell, Ui.Night, onPlay);
        }

        private void Make(Choice[] group, ModeId[] ids)
        {
            for (int i = 0; i < group.Length; i++)
            {
                ModeId mode = ids[i];
                group[i] = MakeChoice(list.Content, Wording.ModeIcon(mode), () => Choose(progress.Arena, mode));
                group[i].Name.text = Wording.Mode(mode);
            }
        }

        public bool Visible
        {
            get => root.gameObject.activeSelf;
            set => root.gameObject.SetActive(value);
        }

        public void Show()
        {
            placed = default;
            day = hours = -1;
            list.Rewind();
            header.SetNuts(progress.Nuts);
            Refresh();
            Clock();
        }

        public void Focus() => play.Select();

        public void Tick()
        {
            Edges e = Edges.Of(root);
            if (!e.Same(placed)) Arrange(e);
            Clock();
            list.Follow();
        }

        /// <summary>Réécrit la carte du jour quand le jour ou le nombre d'heures change.</summary>
        private void Clock()
        {
            DateTime now = DateTime.UtcNow;
            int today = Daily.Day(now), left = (int)Math.Ceiling(Daily.Left(now).TotalHours);
            if (today == day && left == hours) return;
            day = today;
            hours = left;
            Rules rules = Daily.Of(today);
            bool done = progress.DailyDone(today);
            daily.Name.text = "Défi du jour";
            daily.Story.text = Map.Of(rules.Arena).Name + ", " + Wording.Mode(rules.Mode) + "\n" + (done ? "Réussi" : Daily.Bonus + " écrous") + " · encore " + left + " h";
            daily.Check.SetActive(done);
        }

        private void Choose(ArenaId arena, ModeId mode)
        {
            click();
            progress.Choose(arena, mode);
            Refresh();
        }

        private void Refresh()
        {
            bool free = progress.Level == 0;
            journey.Story.text = "Niveau " + (free ? progress.Next : progress.Level) + " sur " + Levels.Count + "\n" + progress.TotalStars + (progress.TotalStars > 1 ? " étoiles sur " : " étoile sur ") + Levels.Count * 3;
            Mark(journey, !free, Ui.Mint);
            for (int i = 0; i < arenas.Length; i++) Mark(arenas[i], free && (ArenaId)i == progress.Arena, Ui.Night2);
            Refresh(fights, Fights, free);
            Refresh(missions, Missions, free);
        }

        private void Refresh(Choice[] group, ModeId[] ids, bool free)
        {
            for (int i = 0; i < group.Length; i++)
            {
                bool open = progress.Open(ids[i]);
                group[i].Button.interactable = open;
                group[i].Icon.SetIcon(open ? Wording.ModeIcon(ids[i]) : "lock");
                group[i].Story.text = open ? Wording.ModeStory(ids[i]) : Closed;
                Mark(group[i], free && ids[i] == progress.Mode, Ui.Night2);
                if (group[i].Face.color == Ui.Night2) group[i].Icon.color = open ? Wording.Tint(ids[i]) : Ui.Armored;
            }
        }

        private static void Mark(Choice choice, bool chosen, Color rest)
        {
            Color front = chosen || rest != Ui.Night2 ? Ui.Night : Ui.Light;
            choice.Face.color = chosen ? Ui.Sun : rest;
            choice.Icon.color = choice.Name.color = choice.Story.color = front;
            choice.Check.SetActive(chosen);
        }

        private void Arrange(in Edges e)
        {
            placed = e;
            float top = header.Layout(e), width = e.Width - e.Left - e.Right;
            float side = e.Wide ? width * WideShare : width, room = e.Height - top - e.Bottom;
            Ui.Place((RectTransform)play.transform, 0, 0, e.Left, e.Bottom, side, PlayHeight);
            journey.Box.SetParent(e.Wide ? root : list.Content, false);
            daily.Box.SetParent(e.Wide ? root : list.Content, false);
            if (e.Wide) list.Place(e.Left + side + Section, top - ScrollList.Pad, width - side - Section, room + ScrollList.Pad * 2);
            else list.Place(e.Left, top, width, room - PlayHeight - Gap);
            float y = 0;
            if (e.Wide)
            {
                Put(journey, e.Left, top, side, CardHeight, false);
                Put(daily, e.Left, top + CardHeight + Gap, side, CardHeight, false);
            }
            else
            {
                Put(journey, ScrollList.Pad, ScrollList.Pad, list.Width, CardHeight, false);
                Put(daily, ScrollList.Pad, ScrollList.Pad + CardHeight + Gap, list.Width, CardHeight, false);
                y = (CardHeight + Gap) * 2;
            }
            y = Head(fightHead, y);
            y = Group(fights, y, Columns, DuelHeight) + Section;
            y = Head(missionHead, y);
            y = Group(arenas, y, e.Wide ? arenas.Length : 1, ArenaHeight) + Gap;
            list.Fit(Group(missions, y, e.Wide ? WideColumns : Columns, ModeHeight));
        }

        private float Head(Text head, float y)
        {
            ScrollList.Put(head.rectTransform, 2, y, list.Width - 4, HeadHeight - 4);
            return y + HeadHeight;
        }

        /// <summary>Range un groupe en colonnes et rend son bas.</summary>
        private float Group(Choice[] group, float y, int columns, float height)
        {
            float width = (list.Width - Gap * (columns - 1)) / columns, bottom = y;
            for (int i = 0; i < group.Length; i++)
                bottom = Put(group[i], ScrollList.Pad + i % columns * (width + Gap), y + i / columns * (height + Gap) + ScrollList.Pad, width, height, columns > 1) - ScrollList.Pad;
            return bottom;
        }

        /// <param name="stacked">Vrai pour une carte étroite : le texte passe sous l'icône.</param>
        private static float Put(Choice choice, float x, float y, float width, float height, bool stacked)
        {
            Ui.Place(choice.Box, 0, 1, x, -y, width, height);
            Ui.Place(choice.Name.rectTransform, 0, 1, TextLeft, -10, width - TextLeft - (choice.Check.activeSelf ? 38 : 12), 22);
            float left = stacked ? 14 : TextLeft, down = stacked ? 48 : 34;
            Ui.Place(choice.Story.rectTransform, 0, 1, left, -down, width - left - (stacked ? 12 : CheckRoom), height - down - 6);
            return y + height;
        }

        private static Choice MakeChoice(Transform parent, string icon, Action onClick)
        {
            ShapeGraphic face = Ui.Panel(parent, "Choix", Ui.Night2, Ui.PauseCut);
            var choice = new Choice { Box = face.rectTransform, Face = face, Button = Ui.Clickable(face, onClick) };
            choice.Icon = IconGraphic.Create(face.transform, icon, 30, Ui.Light);
            Ui.Place(choice.Icon.rectTransform, 0, 1, 12, -12, 30, 30);
            choice.Name = Ui.Label(face.transform, Ui.Title, 16, Ui.Light, TextAnchor.UpperLeft);
            choice.Name.resizeTextForBestFit = true;
            choice.Name.resizeTextMinSize = 11;
            choice.Name.resizeTextMaxSize = 16;
            choice.Name.horizontalOverflow = HorizontalWrapMode.Wrap;
            choice.Name.verticalOverflow = VerticalWrapMode.Truncate;
            choice.Story = Ui.Label(face.transform, Ui.Strong, 13, Ui.Light, TextAnchor.UpperLeft);
            choice.Story.horizontalOverflow = HorizontalWrapMode.Wrap;
            IconGraphic check = IconGraphic.Create(face.transform, "check", 22, Ui.Acid);
            ShapeGraphic badge = Ui.Disc(face.transform, "Retenu", Ui.Night, 28);
            Ui.Place(badge.rectTransform, 1, 1, -8, -8, 28, 28);
            check.rectTransform.SetParent(badge.transform, false);
            Ui.Place(check.rectTransform, 0.5f, 0.5f, 0, 0, 20, 20);
            choice.Check = badge.gameObject;
            badge.gameObject.SetActive(false);
            Ui.Ring(choice.Button, Ui.PauseCut);
            return choice;
        }
    }
}
