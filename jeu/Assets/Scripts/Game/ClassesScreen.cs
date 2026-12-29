using System;
using Coop.Sim;
using Coop.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Coop.Game
{
    /// <summary>Les quatre classes : rôle, apport à l'équipe, et les deux champions.</summary>
    internal sealed class ClassesScreen
    {
        private sealed class Band
        {
            public RectTransform Box, First, Second;
            public Button Button;
            public Text Story, Team;
        }

        private sealed class Kind
        {
            public string Name, Icon, Story, Team;
            public HeroId First, Second;
        }

        private static readonly Kind[] Kinds =
        {
            new Kind { Name = "Rempart", Icon = "shield", First = HeroId.Roz, Second = HeroId.Bumper, Story = "Encaisse les coups et protège les autres.", Team = "Roz barre la route, Bumper renvoie le choc." },
            new Kind { Name = "Casseur", Icon = "hammer", First = HeroId.Magpie, Second = HeroId.Lido, Story = "Va au contact et frappe le plus fort.", Team = "Magpie colle la ferraille, Lido surgit du sable." },
            new Kind { Name = "Tireur", Icon = "sling", First = HeroId.Carom, Second = HeroId.Glare, Story = "Touche de loin, hors de portée des coups.", Team = "Carom fait ricocher, Glare fait chauffer." },
            new Kind { Name = "Réparateur", Icon = "wrench", First = HeroId.Drip, Second = HeroId.Mizzle, Story = "Soigne et relève les alliés.", Team = "Drip peint le sable, Mizzle fait pleuvoir." },
        };

        private const float BandHeight = 160, Gap = 10, Chip = 58;

        private readonly RectTransform root;
        private readonly PageHeader header;
        private readonly ScrollList list;
        private readonly Band[] bands = new Band[Kinds.Length];
        private readonly Progress progress;
        private Edges placed;

        public ClassesScreen(Transform canvas, Library look, Progress progress, Action<HeroId> onHero, Action onBack)
        {
            this.progress = progress;
            root = Ui.Stretch(Ui.Node("Classes", canvas));
            PageHeader.Wall(root);
            header = new PageHeader(root, "Classes", onBack);
            list = new ScrollList(root);
            for (int i = 0; i < bands.Length; i++) bands[i] = MakeBand(Kinds[i], look, onHero);
        }

        public bool Visible
        {
            get => root.gameObject.activeSelf;
            set => root.gameObject.SetActive(value);
        }

        public void Show()
        {
            placed = default;
            list.Rewind();
            header.SetNuts(progress.Nuts);
        }

        public void Focus() => bands[0].Button.Select();

        public void Tick()
        {
            Edges e = Edges.Of(root);
            if (!e.Same(placed)) Arrange(e);
            list.Follow();
        }

        private void Arrange(in Edges e)
        {
            placed = e;
            float top = header.Layout(e);
            list.Place(e.Left, top, e.Width - e.Left - e.Right, e.Height - top - e.Bottom);
            int columns = e.Wide ? 2 : 1;
            float width = (list.Width - Gap * (columns - 1)) / columns, half = (width - 30) / 2;
            for (int i = 0; i < bands.Length; i++)
            {
                Band band = bands[i];
                ScrollList.Put(band.Box, i % columns * (width + Gap), i / columns * (BandHeight + Gap), width, BandHeight);
                Ui.Place(band.Story.rectTransform, 0, 1, 14, -46, width - 28, 34);
                Ui.Place(band.Team.rectTransform, 0, 1, 14, -50 - band.Story.preferredHeight, width - 28, 34);
                Ui.Place(band.First, 0, 0, 10, 8, half, Chip);
                Ui.Place(band.Second, 0, 0, 20 + half, 8, half, Chip);
            }
            int rows = (bands.Length + columns - 1) / columns;
            list.Fit(rows * (BandHeight + Gap) - Gap);
        }

        private Band MakeBand(Kind kind, Library look, Action<HeroId> onHero)
        {
            Profile profile = Profile.Of(kind.First);
            ShapeGraphic face = Ui.Panel(list.Content, kind.Name, Ui.Night2, Ui.PauseCut);
            var band = new Band { Box = face.rectTransform };
            Ui.Place(IconGraphic.Create(face.transform, kind.Icon, 30, profile.Tint).rectTransform, 0, 1, 14, -10, 30, 30);
            Ui.Place(Ui.Label(face.transform, Ui.Title, 18, profile.Tint, TextAnchor.MiddleLeft, kind.Name).rectTransform, 0, 1, 52, -12, 220, 28);
            band.Story = Paragraph(face.transform, Ui.Strong, 14, kind.Story);
            band.Team = Paragraph(face.transform, Ui.Body, 13, kind.Team);

            band.First = Champion(face.transform, look, kind.First, onHero, out band.Button);
            band.Second = Champion(face.transform, look, kind.Second, onHero, out _);
            return band;
        }

        /// <summary>Vignette d'un champion, qui ouvre sa fiche.</summary>
        private static RectTransform Champion(Transform parent, Library look, HeroId hero, Action<HeroId> onHero, out Button button)
        {
            ShapeGraphic face = Ui.Panel(parent, "Champion", Ui.Night, Ui.PauseCut);
            button = Ui.Clickable(face, () => onHero(hero));
            var picture = Ui.Node("Portrait", face.transform).gameObject.AddComponent<PictureGraphic>();
            picture.raycastTarget = false;
            picture.Set(look.portraits[(int)hero], Ui.PauseCut);
            Ui.Place(picture.rectTransform, 0, 0.5f, 5, 0, 48, 48);
            Named(face.transform, Config.Hero(hero).Name, "Voir la fiche", Profile.Of(hero).Tint);
            Ui.Ring(button, Ui.PauseCut);
            return face.rectTransform;
        }

        private static void Named(Transform chip, string name, string note, Color tint)
        {
            Ui.Place(Ui.Label(chip, Ui.Title, 13, Ui.Light, TextAnchor.MiddleLeft, name).rectTransform, 0, 0.5f, 58, 9, 90, 18);
            Ui.Place(Ui.Label(chip, Ui.Strong, 12, tint, TextAnchor.MiddleLeft, note).rectTransform, 0, 0.5f, 58, -11, 90, 17);
        }

        private static Text Paragraph(Transform parent, Font font, int size, string value)
        {
            Text text = Ui.Label(parent, font, size, Ui.Light, TextAnchor.UpperLeft, value);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            return text;
        }
    }
}
