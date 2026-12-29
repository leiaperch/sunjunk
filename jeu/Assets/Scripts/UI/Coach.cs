using System;
using Coop.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Coop.UI
{
    /// <summary>Consigne de la partie guidée : phrase, avancement, halo sur la commande attendue et bouton Passer.</summary>
    internal sealed class Coach
    {
        private const float Top = -92, WidestCard = 400, ColumnCard = 262, ColumnTop = -64, ColumnLeft = 6, SideRoom = 24, PadX = 14, PadY = 12, IconRoom = 52, CountRoom = 46;
        private const float PipPitch = 17, PipSize = 11, PipNow = 15, PipRow = 24, PipBorder = 2;
        private const float PopTime = 0.26f, PopScale = 0.1f, HaloPeriod = 1.1f, HaloGrow = 0.28f, HaloRoom = 14, HaloBorder = 5;
        private const int TextSize = 18;

        private static readonly string[] Counts = { "0 / 3", "1 / 3", "2 / 3", "3 / 3" };
        private static readonly string[] Icons = { "map", "swarm", "sun", "flower", "horn", "star", "lizard" };
        private static readonly string[] Touch =
        {
            "Glisse ton pouce à gauche et rejoins le cercle.",
            "Deux bêtes arrivent\u00a0! Touche à droite pour frapper.",
            "Au soleil, le lézard est blindé. Frappe-le pour voir.",
            "Il te faut de l’ombre. Frappe trois fois le pied de la fleur.",
            "À l’ombre, son armure lâche. Casse une corne\u00a0!",
            "Ton super est prêt\u00a0: touche le gros bouton.",
            "Il est à bout. Achève-le\u00a0!",
        };
        private static readonly string[] Keys =
        {
            "Rejoins le cercle avec ZQSD ou les flèches.",
            "Deux bêtes arrivent\u00a0! Clique pour frapper.",
            Touch[2], Touch[3], Touch[4],
            "Ton super est prêt\u00a0: barre espace ou clic droit.",
            Touch[6],
        };
        private static readonly string[] Praises = { "Bien\u00a0!", "Bien joué\u00a0!", "Presque rien\u00a0!", "Voilà de l’ombre\u00a0!", "Une corne de moins\u00a0!", "Et boum\u00a0!" };
        private const string Draining = "À l’ombre, il se vide de son soleil. Attends un peu…";

        private readonly ShapeGraphic card, leave;
        private readonly Text text, count;
        private readonly RectTransform iconSlot;
        private readonly IconGraphic[] icons;
        private readonly IconGraphic check;
        private readonly ShapeGraphic[] pips;
        private readonly ShapeGraphic moveHalo, fireHalo, superHalo;
        private readonly Action onCheer;

        private Lesson lesson;
        private LessonStep step;
        private bool praising, drained, pointer, column;
        private float age, haloAge, width = WidestCard;
        private int counted;

        public Coach(RectTransform safe, RectTransform move, RectTransform fire, RectTransform super, Action onSkip, Action onCheer)
        {
            this.onCheer = onCheer;
            card = Ui.Panel(safe, "Consigne", Ui.Night, Ui.PlaqueCut);
            iconSlot = Ui.Place(Ui.Node("Image", card.transform), 0, 1, PadX, -PadY, 38, 38);
            icons = new IconGraphic[Icons.Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = IconGraphic.Create(iconSlot, Icons[i], 38, Ui.Sun);
            check = IconGraphic.Create(iconSlot, "check", 38, Ui.Night);
            text = Ui.Label(card.transform, Ui.Strong, TextSize, Ui.Light, TextAnchor.UpperLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            count = Ui.Label(card.transform, Ui.Title, TextSize, Ui.Sun, TextAnchor.UpperRight);
            Ui.Place(count.rectTransform, 1, 1, -PadX, -PadY, CountRoom, 24);
            pips = new ShapeGraphic[Lesson.StepCount];
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i] = Ui.Disc(card.transform, "Etape", Ui.Light, PipSize);
                Ui.Place(pips[i].rectTransform, 0.5f, 0, (i - (pips.Length - 1) / 2f) * PipPitch, 0, PipSize, PipSize);
                pips[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
                pips[i].rectTransform.anchoredPosition += new Vector2(0, PipRow / 2 + 4);
            }
            moveHalo = Halo(move);
            fireHalo = Halo(fire);
            superHalo = Halo(super);

            leave = Ui.Panel(safe, "Passer", Ui.Night, Ui.PauseCut);
            Ui.Place(leave.rectTransform, 0, 1, 6, -8, 58, 48);
            Button button = Ui.Clickable(leave, onSkip);
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            Ui.Stretch(Ui.Label(leave.transform, Ui.Strong, 16, Ui.Light, TextAnchor.MiddleCenter, "Passer").rectTransform);
            Load(null);
        }

        /// <summary>Bouton Passer, dont les appuis ne pilotent pas le champion.</summary>
        public RectTransform Leave => leave.rectTransform;

        private static ShapeGraphic Halo(RectTransform around)
        {
            float size = around.sizeDelta.x + HaloRoom;
            ShapeGraphic halo = Ui.Disc(around, "Halo", Ui.Night2, size, HaloBorder);
            halo.transform.SetAsFirstSibling();
            return halo;
        }

        public void Load(Lesson next)
        {
            lesson = next;
            card.gameObject.SetActive(lesson != null);
            leave.gameObject.SetActive(lesson != null);
            Glow(null);
            if (lesson != null) Write();
        }

        /// <summary>Largeur prise à gauche de l'écran, nulle quand la consigne est centrée en haut.</summary>
        public float Column => lesson != null && column ? ColumnLeft + ColumnCard : 0;

        /// <summary>Consigne centrée en haut sur un écran debout, en colonne à gauche sur un écran couché.</summary>
        public void Layout(Vector2 full, float safeWidth, bool pointerOnly)
        {
            column = full.x > full.y;
            width = column ? ColumnCard : Mathf.Min(WidestCard, safeWidth - SideRoom);
            pointer = pointerOnly;
            if (lesson != null) Write();
        }

        public void Tick(Hunt hunt, float dt)
        {
            if (lesson == null) return;
            if (hunt.Over)
            {
                card.gameObject.SetActive(false);
                leave.gameObject.SetActive(false);
                Glow(null);
                return;
            }
            bool empty = hunt.Lizard.Empty;
            if (step != lesson.Step || praising != lesson.Praising || drained != empty && step == LessonStep.Shade)
            {
                if (lesson.Praising && !praising) onCheer();
                drained = empty;
                Write();
            }
            int now = Counted();
            if (now != counted) count.text = Counts[counted = now];
            age += dt;
            haloAge += dt;
            float left = Ui.ReduceMotion ? 0 : Mathf.Clamp01(1 - age / PopTime);
            float scale = 1 + PopScale * left * left;
            card.rectTransform.localScale = new Vector3(scale, scale, 1);
            Pulse();
        }

        private int Counted() =>
            Mathf.Clamp(step == LessonStep.Sun ? lesson.Hits : step == LessonStep.Flower ? praising ? Config.FlowerHits : lesson.Flower.Hits : 0, 0, Counts.Length - 1);

        private void Write()
        {
            step = lesson.Step;
            praising = lesson.Praising;
            age = 0;
            int now = (int)step;
            bool counting = !praising && (step == LessonStep.Sun || step == LessonStep.Flower);
            text.text = praising ? Praises[now] : step == LessonStep.Shade && !drained ? Draining : (pointer ? Keys : Touch)[now];
            text.color = praising ? Ui.Night : Ui.Light;
            card.color = praising ? Ui.Acid : Ui.Night;
            for (int i = 0; i < icons.Length; i++) icons[i].gameObject.SetActive(!praising && i == now);
            check.gameObject.SetActive(praising);
            count.gameObject.SetActive(counting);
            count.text = Counts[counted = Counted()];
            for (int i = 0; i < pips.Length; i++) Mark(pips[i], i < now || i == now && praising, i == now);
            Fit(counting);
            Glow(praising ? null : step == LessonStep.Walk ? moveHalo : step == LessonStep.Strike ? fireHalo : step == LessonStep.Super ? superHalo : null);
        }

        /// <summary>Pastille pleine pour une étape faite, grosse pour l'étape en cours, creuse pour la suite.</summary>
        private void Mark(ShapeGraphic pip, bool done, bool current)
        {
            float size = current ? PipNow : PipSize;
            pip.rectTransform.sizeDelta = new Vector2(size, size);
            pip.SetDisc(done || current ? 0 : PipBorder);
            pip.color = praising ? Ui.Night : done ? Ui.Acid : current ? Ui.Sun : Ui.Light;
        }

        private void Fit(bool counting)
        {
            RectTransform words = text.rectTransform;
            words.anchorMin = Vector2.zero;
            words.anchorMax = Vector2.one;
            card.rectTransform.sizeDelta = new Vector2(width, 0);
            words.offsetMin = new Vector2(PadX + IconRoom, PipRow + 6);
            words.offsetMax = new Vector2(-PadX - (counting ? CountRoom : 0), -PadY);
            float room = width - PadX * 2 - IconRoom - (counting ? CountRoom : 0);
            TextGenerationSettings settings = text.GetGenerationSettings(new Vector2(room, 0));
            float tall = Mathf.Max(38, Mathf.Ceil(text.cachedTextGeneratorForLayout.GetPreferredHeight(text.text, settings) / text.pixelsPerUnit));
            text.alignment = tall <= 38 ? TextAnchor.MiddleLeft : TextAnchor.UpperLeft;
            float high = tall + PadY + PipRow + 6;
            if (column) Ui.Place(card.rectTransform, 0, 1, ColumnLeft, ColumnTop, width, high);
            else Ui.Place(card.rectTransform, 0.5f, 1, 0, Top, width, high);
        }

        private void Glow(ShapeGraphic halo)
        {
            haloAge = 0;
            moveHalo.gameObject.SetActive(halo == moveHalo);
            fireHalo.gameObject.SetActive(halo == fireHalo);
            superHalo.gameObject.SetActive(halo == superHalo);
        }

        private void Pulse()
        {
            float t = Ui.ReduceMotion ? 0 : haloAge % HaloPeriod / HaloPeriod;
            float scale = 1 + HaloGrow * t;
            Pulse(moveHalo, scale, 1 - t);
            Pulse(fireHalo, scale, 1 - t);
            Pulse(superHalo, scale, 1 - t);
        }

        private static void Pulse(ShapeGraphic halo, float scale, float alpha)
        {
            if (!halo.gameObject.activeSelf) return;
            halo.rectTransform.localScale = new Vector3(scale, scale, 1);
            halo.canvasRenderer.SetAlpha(alpha);
        }
    }
}
