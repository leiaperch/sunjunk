using System;
using Coop.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using EventType = Coop.Sim.EventType;

namespace Coop.UI
{
    /// <summary>Affichage de la partie : vies, soleil, super, flèches et chiffres. Masqué à la création.</summary>
    public sealed class Hud : MonoBehaviour
    {
        private const int SunCells = 6, HornCount = 2, NumberSlots = 27, AmountCache = 4096;
        private const float NumberLife = 0.85f, GhostRate = 0.55f, ReadyPop = 0.45f, HintAfter = 28, Edge = 44, ShortScreen = 440, PoseTime = 0.28f;
        private const float BeatTime = 0.7f, BeatScale = 0.09f, HeavyBlow = 60;
        private const float OwnReach = 24, GustNotice = 0.9f;
        private const float BarWidth = 66, BarPitch = 27, LiftRate = 12, HurtSide = 46;
        private const string HintDown = "Tiens bon, un allié peut te relever";
        private const string HintFlower = "Tape trois fois le pied de la fleur pour faire de l’ombre";

        private static readonly Color Rival = Ui.Hex(0xff3b5c), RivalText = Ui.Hex(0xffb3c0);

        private struct Number
        {
            public Text Text;
            public float X, Z, T, Side, Drift;
            public bool Big;
        }

        private struct Bar
        {
            public RectTransform Root, Fill;
            public ShapeGraphic Color;
            public Text Label;
            public string Name, Fallen;
            public float Lift;
        }

        private struct Arrow
        {
            public RectTransform Root, Cap;
        }

        private readonly Number[] numbers = new Number[NumberSlots];
        private readonly Bar[] bars = new Bar[Hunt.MaxHeroes];
        private readonly ShapeGraphic[] cells = new ShapeGraphic[SunCells];
        private readonly IconGraphic[] horns = new IconGraphic[HornCount];
        private readonly string[] hits = new string[AmountCache];
        private readonly string[] hurts = new string[AmountCache];

        private IStage stage;
        private Canvas canvas;
        private Hunt hunt;
        private ModeHud mode;
        private Streak streak;

        /// <summary>Coups d'affilée du joueur.</summary>
        public int Combo => streak.Count;

        private RectTransform lifeGhost;
        private float ghost, readyAge = 9;
        private bool wasReady;
        private RectTransform self, safe, beast, lifeFill, swarm, moveView, fireView, superView;
        private Arrow lizardArrow, beastArrow, goalArrow, flowerArrow, allyArrow;
        private VignetteGraphic vignette;
        private ShapeGraphic clockBack;
        private Text clock, waveName, waveLeft, banner, hint, superName;
        private ShapeGraphic hintBack, superCharge, superCore;
        private IconGraphic superIcon;
        private GameObject moveLabel, fireLabel;
        private Rect lastSafe;
        private Vector2 lastScreen;
        private bool gusting;
        private float lastScale, red, shownRed, announceLeft, announceAge, beat, firstAt;
        private int nextNumber, shownSecond, shownWave, shownBeasts;
        private bool hintDone, pointerOnly;

        private string warning;
        private TinkerPicker picker;
        private TinkerBadges badges;
        private Coach coach;

        public Controls Controls { get; private set; }

        /// <summary>Vrai quand la partie continue pendant le choix d'un bricolage.</summary>
        public bool Running { get; set; }

        /// <summary>Bricolage choisi de 1 à 3, à consommer une fois, ou 0.</summary>
        public int TakePick() => picker.Take();

        public bool Visible
        {
            get => gameObject.activeSelf;
            set
            {
                if (!value) Controls.Release();
                gameObject.SetActive(value);
            }
        }

        public static Hud Create(Transform canvas, IStage stage, Action onPause, Action onSkip, Action onCheer)
        {
            Ui.EnsureInput(canvas);
            RectTransform root = Ui.Stretch(Ui.Node("Hud", canvas));
            var hud = root.gameObject.AddComponent<Hud>();
            hud.Build(root, canvas.GetComponentInParent<Canvas>(), stage, onPause, onSkip, onCheer);
            root.gameObject.SetActive(false);
            return hud;
        }

        private void Build(RectTransform root, Canvas owner, IStage view, Action onPause, Action onSkip, Action onCheer)
        {
            self = root;
            canvas = owner;
            stage = view;

            vignette = Ui.Node("Voile rouge", self).gameObject.AddComponent<VignetteGraphic>();
            vignette.color = Ui.Danger;
            vignette.raycastTarget = false;
            Ui.Stretch(vignette.rectTransform);

            RectTransform barLayer = Ui.Stretch(Ui.Node("Barres", self));
            RectTransform arrowLayer = Ui.Stretch(Ui.Node("Fleches", self));
            RectTransform numberLayer = Ui.Stretch(Ui.Node("Chiffres", self));
            for (int i = 0; i < bars.Length; i++) bars[i] = BuildBar(barLayer);
            lizardArrow = BuildArrow(arrowLayer, "lizard", Ui.Acid);
            beastArrow = BuildArrow(arrowLayer, "swarm", Ui.Pink);
            goalArrow = BuildArrow(arrowLayer, "map", Ui.Sun);
            flowerArrow = BuildArrow(arrowLayer, "flower", Ui.Sun);
            allyArrow = BuildArrow(arrowLayer, "heart", Ui.AllyArrow);
            for (int i = 0; i < NumberSlots; i++)
            {
                Text text = Ui.Label(numberLayer, Ui.Title, 20, Color.white);
                Ui.Contour(text, Ui.Night, 2.5f);
                Ui.Place(text.rectTransform, 0, 0, 0, 0, 120, 40);
                text.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                text.gameObject.SetActive(false);
                numbers[i].Text = text;
            }

            RectTransform moveKnob, fireKnob;
            (moveView, moveKnob, moveLabel) = BuildStick("Bouger", Ui.Light);
            (fireView, fireKnob, fireLabel) = BuildStick("Viser", Ui.Danger);

            safe = Ui.Stretch(Ui.Node("Zone sure", self));
            BuildBeast();
            BuildSwarm();
            mode = new ModeHud(safe);
            streak = new Streak(safe);

            clockBack = Ui.Panel(safe, "Chrono", Ui.Night, Ui.PlaqueCut);
            Ui.Place(clockBack.rectTransform, 0, 1, 8, -12, 54, 28);
            clock = Ui.Label(clockBack.transform, Ui.Strong, 16, Ui.Light, TextAnchor.MiddleCenter);
            Ui.Stretch(clock.rectTransform);

            banner = Ui.Label(safe, Ui.Title, 26, Ui.Light);
            banner.horizontalOverflow = HorizontalWrapMode.Wrap;
            Ui.Contour(banner, Ui.Night, 3.5f);
            banner.gameObject.SetActive(false);

            hintBack = Ui.Panel(safe, "Aide", Ui.Night);
            hint = Ui.Label(hintBack.transform, Ui.Body, 16, Ui.Light);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            Ui.Stretch(hint.rectTransform);
            hintBack.gameObject.SetActive(false);

            RectTransform superKnob = BuildSuper();

            ShapeGraphic pause = Ui.Panel(safe, "Pause", Ui.Night, Ui.PauseCut);
            Ui.Place(pause.rectTransform, 1, 1, -12, -8, 48, 48);
            Button button = Ui.Clickable(pause, onPause);
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            IconGraphic.Create(pause.transform, "pause", 22, Ui.Light);

            badges = new TinkerBadges(safe);
            picker = new TinkerPicker(self, safe);
            coach = new Coach(safe, moveView, fireView, superView, onSkip, onCheer);
            safe.SetAsLastSibling();

            Controls = new Controls(stage);
            Controls.Bind(canvas, moveView, moveKnob, fireView, fireKnob, superView, superKnob, pause.rectTransform);
            Controls.Cover = picker.Area;
            Controls.Leave = coach.Leave;
        }

        private Bar BuildBar(Transform layer)
        {
            var bar = new Bar { Root = Ui.Node("Barre", layer) };
            Ui.Place(bar.Root, 0, 0, 0, 0, 66, 25);
            bar.Root.pivot = new Vector2(0.5f, 1);
            bar.Label = Ui.Label(bar.Root, Ui.Strong, 13, Ui.Light);
            Ui.Contour(bar.Label, Ui.Night, 1.2f);
            Ui.Place(bar.Label.rectTransform, 0.5f, 1, 0, 0, 66, 16);
            ShapeGraphic back = Ui.Panel(bar.Root, "Fond", Ui.Night);
            Ui.Place(back.rectTransform, 0.5f, 0, 0, 0, 66, 9);
            RectTransform inner = Ui.Stretch(Ui.Node("Interieur", back.transform), 2);
            bar.Color = Ui.Panel(inner, "Vie", Ui.Mint);
            bar.Fill = Ui.Stretch(bar.Color.rectTransform);
            return bar;
        }

        private static Arrow BuildArrow(Transform layer, string icon, Color tone)
        {
            var arrow = new Arrow { Root = Ui.Node("Fleche " + icon, layer) };
            Ui.Place(arrow.Root, 0, 0, 0, 0, 44, 44);
            arrow.Root.pivot = new Vector2(0.5f, 0.5f);
            ShapeGraphic tip = Ui.Shape(arrow.Root, "Pointe", tone);
            tip.SetPolygon(new[] { new Vector2(1, 0.5f), new Vector2(0.86f, 0.36f), new Vector2(0.86f, 0.64f) });
            arrow.Cap = Ui.Place(tip.rectTransform, 0.5f, 0.5f, 0, 0, 62, 62);
            Ui.Disc(arrow.Root, "Fond", Ui.Night, 44);
            IconGraphic.Create(arrow.Root, icon, 26, tone);
            arrow.Root.gameObject.SetActive(false);
            return arrow;
        }

        private (RectTransform, RectTransform, GameObject) BuildStick(string label, Color knobColor)
        {
            RectTransform view = Ui.Node("Manche " + label, self);
            Ui.Place(view, 0, 0, 0, 0, 116, 116);
            view.pivot = new Vector2(0.5f, 0.5f);
            view.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            Ui.Disc(view, "Fond", Ui.Fade(Ui.Night, 0.28f), 116);
            Ui.Disc(view, "Bord", Ui.Fade(Ui.Light, 0.5f), 116, 3);
            ShapeGraphic knob = Ui.Disc(view, "Bouton", Ui.Fade(knobColor, 0.85f), 58);
            Text text = Ui.Label(view, Ui.Strong, 16, Ui.Light, TextAnchor.UpperCenter, label);
            Ui.Contour(text, Ui.Fade(Ui.Night, 0.8f), 1);
            Ui.Place(text.rectTransform, 0.5f, 0, 0, -6, 116, 22);
            text.rectTransform.pivot = new Vector2(0.5f, 1);
            return (view, knob.rectTransform, text.gameObject);
        }

        private void BuildBeast()
        {
            beast = Ui.Node("Bete", safe);
            Ui.Place(beast, 0.5f, 1, 0, -12, 250, 53);

            ShapeGraphic life = Ui.Panel(beast, "Vie du lezard", Ui.Night, Ui.LifeCut);
            life.rectTransform.anchorMin = new Vector2(0, 1);
            life.rectTransform.anchorMax = Vector2.one;
            life.rectTransform.pivot = new Vector2(0.5f, 1);
            life.rectTransform.sizeDelta = new Vector2(0, 20);
            RectTransform inner = Ui.Stretch(Ui.Node("Interieur", life.transform), 4);
            lifeGhost = Ui.Stretch(Ui.Panel(inner, "Perte", Ui.Light).rectTransform);
            lifeFill = Ui.Stretch(Ui.Panel(inner, "Reste", Ui.Acid).rectTransform);
            Mark(life.transform, (float)Config.StartLeaveAt);
            Mark(life.transform, (float)Config.FinalAt);

            RectTransform row = Ui.Node("Soleil", beast);
            // soleil 26, six cases 24, deux cornes 26, écarts de 5 et 4 de plus avant chaque corne
            const float width = 26 + SunCells * 24 + HornCount * 26 + (SunCells + HornCount) * 5 + HornCount * 4;
            Ui.Place(row, 0.5f, 1, 0, -27, width, 26);
            float x = 0;
            IconGraphic sun = IconGraphic.Create(row, "sun", 26, Ui.Light);
            x = Line(sun.rectTransform, x, 26, 26);
            for (int i = 0; i < SunCells; i++)
            {
                ShapeGraphic edge = Ui.Panel(row, "Case", Ui.Light, Slant(24, 12));
                x = Line(edge.rectTransform, x, 24, 12);
                cells[i] = Ui.Panel(edge.transform, "Charge", Ui.Night, Slant(20, 8));
                Ui.Stretch(cells[i].rectTransform, 2);
            }
            for (int i = 0; i < HornCount; i++)
            {
                horns[i] = IconGraphic.Create(row, "horn", 26, Ui.Light);
                x = Line(horns[i].rectTransform, x + 4, 26, 26);
            }
        }

        /// <summary>Parallélogramme incliné de 14 degrés.</summary>
        private static Vector2[] Slant(float width, float height)
        {
            float k = height * 0.249f / 2 / width;
            return new[] { new Vector2(k, 0), new Vector2(1 + k, 0), new Vector2(1 - k, 1), new Vector2(-k, 1) };
        }

        private static float Line(RectTransform rect, float x, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0);
            rect.sizeDelta = new Vector2(width, height);
            return x + width + 5;
        }

        private static void Mark(Transform bar, float at)
        {
            RectTransform mark = Ui.Panel(bar, "Repere", Ui.Night).rectTransform;
            mark.anchorMin = new Vector2(at, 0);
            mark.anchorMax = new Vector2(at, 1);
            mark.pivot = new Vector2(0, 0.5f);
            mark.offsetMin = Vector2.zero;
            mark.offsetMax = new Vector2(3, 0);
        }

        private RectTransform BuildSuper()
        {
            superView = Ui.Node("Super", safe);
            Ui.Place(superView, 1, 0, -24, 184, 82, 82);
            superView.pivot = new Vector2(0.5f, 0.5f);
            Ui.Disc(superView, "Fond", Ui.Fade(Ui.Night, 0.75f), 82);
            superCharge = Ui.Disc(superView, "Charge", Ui.Sun, 82);
            superCharge.Fill = 0;
            superCore = Ui.Disc(superView, "Coeur", Ui.Night, 66);
            superIcon = IconGraphic.Create(superCore.transform, "roz", 36, Ui.Light);
            superName = Ui.Label(superView, Ui.Strong, 16, Ui.Light, TextAnchor.LowerRight);
            Ui.Contour(superName, Ui.Night, 1.2f);
            Ui.Place(superName.rectTransform, 1, 1, 0, 0, 170, 22);
            superName.rectTransform.pivot = new Vector2(1, 0);
            superName.rectTransform.anchoredPosition = new Vector2(0, 6);
            return superCore.rectTransform;
        }

        /// <summary>Vague et bêtes restantes, à la place de la vie du lézard.</summary>
        private void BuildSwarm()
        {
            swarm = Ui.Node("Ruee", safe);
            Ui.Place(swarm, 0.5f, 1, 0, -10, 220, 52);
            waveName = Ui.Label(swarm, Ui.Title, 24, Ui.Acid, TextAnchor.UpperCenter);
            Ui.Contour(waveName, Ui.Night, 2.5f);
            Ui.Place(waveName.rectTransform, 0.5f, 1, 0, 0, 220, 30);
            waveLeft = Ui.Label(swarm, Ui.Strong, 16, Ui.Light, TextAnchor.UpperCenter);
            Ui.Contour(waveLeft, Ui.Night, 1.5f);
            Ui.Place(waveLeft.rectTransform, 0.5f, 1, 0, -30, 220, 22);
        }

        private void TickSwarm()
        {
            int wave = hunt.Wave, beasts = hunt.Critters.Count;
            if (wave == shownWave && beasts == shownBeasts) return;
            shownWave = wave;
            shownBeasts = beasts;
            waveName.text = wave == 0 ? "La ruée" : "Vague " + wave + " / " + hunt.Rules.Waves;
            waveLeft.text = wave == 0 ? "Elles arrivent" : beasts == 0 ? "Souffle un peu" : beasts == 1 ? "Encore 1 bête" : "Encore " + beasts + " bêtes";
        }

        public void Load(Hunt hunt)
        {
            this.hunt = hunt;
            beast.gameObject.SetActive(hunt.Foe);
            swarm.gameObject.SetActive(hunt.Rules.Mode == ModeId.Swarm);
            mode.Load(hunt);
            streak.Clear();
            picker.Hide();
            picker.Take();
            ghost = 1;
            wasReady = false;
            readyAge = 9;
            coach.Load(hunt.Lesson);
            streak.Place(coach.Column > 0);
            clockBack.gameObject.SetActive(hunt.Rules.Mode != ModeId.Duel && hunt.Lesson == null);
            shownWave = shownBeasts = -1;
            Hero player = hunt.Player;
            for (int i = 0; i < bars.Length; i++)
            {
                bool used = i < hunt.Heroes.Count;
                bars[i].Root.gameObject.SetActive(used);
                if (!used) continue;
                Hero hero = hunt.Heroes[i];
                bool rival = player != null && hero.Side != player.Side;
                bars[i].Name = hero == player ? "Toi" : rival ? "Rival" : "";
                bars[i].Label.color = rival ? RivalText : Ui.Light;
                bars[i].Fallen = (hero == player ? "Toi" : hero.Spec.Name) + " à terre";
            }
            for (int i = 0; i < NumberSlots; i++) numbers[i].Text.gameObject.SetActive(false);
            lizardArrow.Root.gameObject.SetActive(false);
            beastArrow.Root.gameObject.SetActive(false);
            goalArrow.Root.gameObject.SetActive(false);
            flowerArrow.Root.gameObject.SetActive(false);
            allyArrow.Root.gameObject.SetActive(false);
            banner.gameObject.SetActive(false);
            hintBack.gameObject.SetActive(false);
            announceLeft = red = shownRed = 0;
            vignette.canvasRenderer.SetAlpha(0);
            hintDone = false;
            firstAt = -1;
            shownSecond = -1;
            superView.gameObject.SetActive(player != null);
            gusting = false;
            if (hunt.Rules.Hazard != Hazard.None) Announce(Twists.Name(hunt.Rules.Hazard) + " !", 2.2f);
            else if (hunt.Rules.Guest != null) Announce("Deux monstres !", 2.2f);
            if (player == null) return;
            superIcon.SetIcon(IconName(player.Id));
            superName.text = player.Spec.Super.Name;
        }

        private static string IconName(HeroId id)
        {
            switch (id)
            {
                case HeroId.Roz: return "roz";
                case HeroId.Bumper: return "bumper";
                case HeroId.Lido: return "lido";
                case HeroId.Glare: return "glare";
                case HeroId.Mizzle: return "mizzle";
                case HeroId.Magpie: return "magpie";
                case HeroId.Carom: return "carom";
                default: return "drip";
            }
        }

        public void React(in SimEvent e)
        {
            if (hunt == null) return;
            Hero player = hunt.Player;
            bool mine = player != null && e.Hero == player.Id && (hunt.Versus == null || Mathf.Abs((float)(e.X - player.X)) + Mathf.Abs((float)(e.Z - player.Z)) < OwnReach);
            string said = mode.Say(e);
            if (said != null) { Announce(said, 1.5f); return; }
            switch (e.Type)
            {
                case EventType.Hit:
                    if (!mine) break;
                    Show(Amount(hits, e.Amount, ""), e, e.Flag ? Ui.Sun : Color.white, e.Flag ? 40 : e.Amount >= HeavyBlow ? 29 : 23, e.Flag);
                    string praise = streak.Add();
                    if (praise != null) Announce(praise, 1.1f);
                    break;
                case EventType.Clang:
                    if (mine) Show("Blindé", e, Ui.Armored, 17);
                    break;
                case EventType.Hurt:
                    if (player == null || e.Index != player.Index) break;
                    Show(Amount(hurts, e.Amount, "-"), e, Ui.Soft, 20);
                    red = 0.55f;
                    streak.Break();
                    break;
                case EventType.Break: Announce(e.Part == Part.Horns ? "Corne cassée !" : "Queue coupée !", 1.4f); break;
                case EventType.Tinker:
                    if (player != null && e.Index == player.Index) Announce(Tinkers.Of(e.Hero, (int)e.Amount).Name + (e.Flag ? " renforcé" : ""), 1.6f);
                    break;
                case EventType.DoorHit: Announce("Assommé !", 1.1f); break;
                case EventType.Bet: Announce(e.Flag ? "Doublé !" : "Pari perdu", 1); break;
                case EventType.FlowerDown: hintDone = true; break;
                case EventType.Boom: Announce("Boum !", 0.9f); break;
                case EventType.Bog: Announce("Embourbé !", 1.1f); break;
                case EventType.Wave: Announce(e.Index % 5 == 0 ? "Grosse vague !" : "Vague " + e.Index, 1.2f); break;
                case EventType.Stage:
                    if (e.Stage == Stage.Chase) Announce("Il file sous le sable !", 1.8f);
                    else if (e.Stage == Stage.Ruins) Announce("Le revoilà !", 1.8f);
                    else if (e.Stage == Stage.Final) Announce("La machine est à nu !", 1.8f);
                    else if (e.Stage == Stage.Won && hunt.Quest == null) Announce(hunt.Foe ? "Lézard à terre !" : "Ruée repoussée !", 1.8f);
                    break;
            }
        }

        private static string Amount(string[] cache, double value, string prefix)
        {
            int n = Mathf.Clamp((int)Math.Round(value), 0, AmountCache - 1);
            return cache[n] ?? (cache[n] = prefix + n);
        }

        /// <summary>Tient une alerte à l'écran tant qu'elle n'est pas nulle.</summary>
        public void Warn(string text)
        {
            if (text == warning) return;
            if (text != null) Announce(text, float.MaxValue);
            else banner.gameObject.SetActive(false);
            warning = text;
        }

        private void Announce(string text, float life)
        {
            if (warning != null || hunt.Lesson != null && !hunt.Over) return;
            banner.text = text;
            banner.gameObject.SetActive(true);
            announceLeft = life;
            announceAge = 0;
        }

        private void Show(string value, in SimEvent e, Color color, int size, bool big = false)
        {
            ref Number n = ref numbers[nextNumber];
            nextNumber = (nextNumber + 1) % NumberSlots;
            n.X = (float)e.X + (UnityEngine.Random.value - 0.5f) * 0.9f;
            n.Z = (float)e.Z;
            n.T = 0;
            n.Big = big;
            n.Drift = (UnityEngine.Random.value - 0.5f) * (big ? 60 : 90);
            n.Side = value.Length > 0 && value[0] == '-' ? HurtSide : 0;
            n.Text.text = value;
            n.Text.color = color;
            n.Text.fontSize = size;
            n.Text.gameObject.SetActive(true);
            n.Text.transform.SetAsLastSibling();
            MoveNumber(ref n);
        }

        private void TickBeast(Lizard lizard, float dt)
        {
            var life = new Vector2((float)lizard.Life, 1);
            if (lifeFill.anchorMax != life) lifeFill.anchorMax = life;
            ghost = Mathf.Max(life.x, ghost - GhostRate * Mathf.Max(0.12f, ghost - life.x) * dt * 3);
            var trail = new Vector2(ghost, 1);
            if (lifeGhost.anchorMax != trail) lifeGhost.anchorMax = trail;
            for (int i = 0; i < SunCells; i++) cells[i].color = lizard.Sun * SunCells > i + 0.4 ? Ui.SunCell : Ui.Night;
            for (int i = 0; i < HornCount; i++) horns[i].canvasRenderer.SetAlpha(i >= lizard.HornsLeft ? 0.35f : 1);
        }

        public void Tick(float dt)
        {
            if (hunt == null || !Visible) return;
            Layout();
            Hero player = hunt.Player;
            if (hunt.Lesson != null) TickLesson(dt);
            if (hunt.Foe) TickBeast(hunt.Lizard, dt);
            else if (hunt.Rules.Mode == ModeId.Swarm) TickSwarm();
            else mode.Tick();

            double left = hunt.Rules.Mode == ModeId.Guard ? hunt.Quest.HoldLeft : hunt.TimeLeft;
            int second = hunt.Rules.Mode == ModeId.Duel ? 0 : Mathf.Max(0, (int)Math.Ceiling(left));
            if (second != shownSecond)
            {
                shownSecond = second;
                clock.text = Ui.Minutes(second);
            }

            if (player != null) TickSuper(player, dt);
            badges.Tick(player);
            picker.Tick(player, hunt.Over, Running, pointerOnly, dt);

            bool low = player != null && player.Up && player.Hp < player.MaxHp * 0.3;
            red = Mathf.Max(low ? 0.35f : 0, red - dt * 2);
            shownRed = Mathf.MoveTowards(shownRed, red, dt * 3);
            vignette.canvasRenderer.SetAlpha(shownRed);

            TickGust();
            TickBanner(dt);
            TickHint(player);
            TickBars(dt);
            TickNumbers(dt);
            streak.Tick(dt);
            TickArrows();
            if (Controls.UsedMove && moveLabel.activeSelf) moveLabel.SetActive(false);
            if (Controls.UsedFire && fireLabel.activeSelf) fireLabel.SetActive(false);
        }

        private void TickLesson(float dt)
        {
            coach.Tick(hunt, dt);
            if (beast.gameObject.activeSelf != hunt.Lesson.Met) beast.gameObject.SetActive(hunt.Lesson.Met);
        }

        private void TickSuper(Hero player, float dt)
        {
            bool ready = player.Ready;
            superCharge.Fill = Mathf.Round((float)player.Super * 500) / 500;
            superCore.color = ready ? Ui.Sun : Ui.Night;
            superIcon.color = ready ? Ui.Night : Ui.Light;
            float scale = 1;
            if (ready && !Ui.ReduceMotion)
            {
                beat += dt;
                scale += BeatScale * Mathf.SmoothStep(0, 1, Mathf.PingPong(beat / BeatTime, 1));
            }
            else beat = 0;
            if (ready && !wasReady) readyAge = 0;
            wasReady = ready;
            readyAge += dt;
            if (readyAge < ReadyPop && !Ui.ReduceMotion) scale += 0.55f * Mathf.Pow(1 - readyAge / ReadyPop, 2);
            superView.localScale = new Vector3(scale, scale, 1);
        }

        /// <summary>Annonce chaque rafale un peu avant qu'elle pousse.</summary>
        private void TickGust()
        {
            if (hunt.Rules.Hazard != Hazard.Storm) return;
            bool now = Climate.Gust(hunt.Time + GustNotice, out _) > 0;
            if (now && !gusting && !hunt.Over) Announce("Rafale !", 1);
            gusting = now;
        }

        private void TickBanner(float dt)
        {
            if (!banner.gameObject.activeSelf) return;
            announceLeft -= dt;
            announceAge += dt;
            if (announceLeft <= 0)
            {
                banner.gameObject.SetActive(false);
                return;
            }
            float t = Ui.ReduceMotion ? 1 : Mathf.Clamp01(announceAge / PoseTime);
            // dépassement final (ease-out back)
            float u = t - 1;
            float eased = 1 + u * u * (2.7f * u + 1.7f);
            float scale = Mathf.LerpUnclamped(1.5f, 1, eased);
            banner.rectTransform.localScale = new Vector3(scale, scale, 1);
            banner.canvasRenderer.SetAlpha(Mathf.Clamp01(eased));
        }

        private void TickHint(Hero player)
        {
            if (firstAt < 0 && hunt.Stage == Stage.First) firstAt = (float)hunt.Time;
            string text = null;
            if (player != null && !player.Up) text = HintDown;
            else if (!hintDone && hunt.Lesson == null && hunt.Stage == Stage.First && hunt.Time - firstAt > HintAfter) text = HintFlower;
            bool shown = text != null;
            if (hintBack.gameObject.activeSelf != shown) hintBack.gameObject.SetActive(shown);
            if (!shown || hint.text == text) return;
            hint.text = text;
            FitHint();
        }

        private void FitHint()
        {
            float max = Mathf.Min(self.rect.width * 0.88f, 420);
            TextGenerationSettings settings = hint.GetGenerationSettings(Vector2.zero);
            float natural = hint.cachedTextGeneratorForLayout.GetPreferredWidth(hint.text, settings) / hint.pixelsPerUnit;
            float width = Mathf.Min(max, Mathf.Ceil(natural) + 30);
            hintBack.rectTransform.sizeDelta = new Vector2(width, 0);
            hint.rectTransform.offsetMin = new Vector2(14, 8);
            hint.rectTransform.offsetMax = new Vector2(-14, -8);
            hintBack.rectTransform.sizeDelta = new Vector2(width, Mathf.Ceil(hint.preferredHeight) + 16);
        }

        /// <summary>Hauteur à ajouter pour que la barre `index` ne recouvre pas celles déjà posées.</summary>
        private float Clearance(int index, Vector2 at)
        {
            float lift = 0;
            for (int pass = 0; pass < index; pass++)
                for (int j = 0; j < index; j++)
                {
                    Vector2 other = bars[j].Root.anchoredPosition;
                    if (Mathf.Abs(other.x - at.x) < BarWidth && Mathf.Abs(other.y - at.y - lift) < BarPitch - 1) lift = other.y + BarPitch - at.y;
                }
            return lift;
        }

        private void TickBars(float dt)
        {
            float scale = canvas.scaleFactor;
            for (int i = 0; i < hunt.Heroes.Count && i < bars.Length; i++)
            {
                Hero hero = hunt.Heroes[i];
                ref Bar bar = ref bars[i];
                stage.Project(hero.X, hero.Id == HeroId.Roz || hero.Id == HeroId.Bumper ? 3.3 : 2.9, hero.Z, out Vector2 screen);
                Vector2 at = screen / scale + new Vector2(0, 26);
                bar.Lift = Mathf.Lerp(bar.Lift, Clearance(i, at), 1 - Mathf.Exp(-LiftRate * dt));
                bar.Root.anchoredPosition = at + new Vector2(0, bar.Lift);
                float share = (float)(hero.Up ? hero.Hp / hero.MaxHp : hero.Revive);
                var max = new Vector2(Mathf.Clamp01(share), 1);
                if (bar.Fill.anchorMax != max) bar.Fill.anchorMax = max;
                bool rival = hunt.Player != null && hero.Side != hunt.Player.Side;
                bar.Color.color = rival ? Rival : !hero.Up ? Ui.Sun : share < 0.35f ? Ui.Danger : Ui.Mint;
                bar.Label.text = hero.Up ? bar.Name : bar.Fallen;
            }
        }

        private void TickNumbers(float dt)
        {
            for (int i = 0; i < NumberSlots; i++)
            {
                ref Number n = ref numbers[i];
                if (!n.Text.gameObject.activeSelf) continue;
                n.T += dt;
                if (n.T > NumberLife) n.Text.gameObject.SetActive(false);
                else MoveNumber(ref n);
            }
        }

        private void MoveNumber(ref Number n)
        {
            float k = n.T / NumberLife;
            stage.Project(n.X, 2.4 + (n.Big ? 2.6 : 2) * (1 - (1 - k) * (1 - k)), n.Z, out Vector2 screen);
            RectTransform rect = n.Text.rectTransform;
            rect.anchoredPosition = screen / canvas.scaleFactor + new Vector2(n.Side + n.Drift * k, -46 * k * k);
            float pop = Mathf.Clamp01(1 - n.T / 0.16f), scale = 1 + (Ui.ReduceMotion ? 0 : pop * pop * (n.Big ? 1.1f : 0.6f)) - 0.35f * Mathf.Clamp01((k - 0.7f) / 0.3f);
            rect.localScale = new Vector3(scale, scale, 1);
            n.Text.canvasRenderer.SetAlpha(1 - Mathf.Clamp01((k - 0.75f) / 0.25f));
        }

        private Critter NearestCritter(Hero me)
        {
            Critter near = null;
            for (int i = 0; i < hunt.Critters.Count; i++)
                if (near == null || Geo.Distance(hunt.Critters[i], me) < Geo.Distance(near, me)) near = hunt.Critters[i];
            return near;
        }

        private Body NearestRival(Hero me)
        {
            Hero near = null;
            for (int i = 0; i < hunt.Heroes.Count; i++)
            {
                Hero other = hunt.Heroes[i];
                if (other.Side == me.Side || !other.Up) continue;
                if (near == null || Geo.Distance(other, me) < Geo.Distance(near, me)) near = other;
            }
            return near;
        }

        private void PointLesson(Lesson lesson)
        {
            Body at = hunt.Over ? null : lesson.Target;
            Point(goalArrow, lesson.Step == LessonStep.Walk ? at : null);
            Point(beastArrow, lesson.Step == LessonStep.Strike ? at : null);
            Point(flowerArrow, lesson.Step == LessonStep.Flower ? at : null);
            Point(lizardArrow, lesson.Met && lesson.Step != LessonStep.Flower ? at : null);
        }

        private void TickArrows()
        {
            if (hunt.Lesson != null)
            {
                PointLesson(hunt.Lesson);
                return;
            }
            Lizard lizard = hunt.Lizard;
            Hero me = hunt.Player ?? hunt.Heroes[0];
            Hero ally = null;
            for (int i = 0; i < hunt.Heroes.Count && ally == null; i++)
                if (!hunt.Heroes[i].Up && hunt.Heroes[i] != me && hunt.Heroes[i].Side == me.Side) ally = hunt.Heroes[i];
            Flower flower = null;
            if (hunt.Foe && lizard.Full && (hunt.Stage == Stage.First || hunt.Stage == Stage.Ruins || hunt.Stage == Stage.Final))
            {
                double near = 30;
                for (int i = 0; i < hunt.Flowers.Count; i++)
                {
                    Flower f = hunt.Flowers[i];
                    double d = Geo.Distance(f, me);
                    if (f.State != FlowerState.Up || d >= near) continue;
                    near = d;
                    flower = f;
                }
            }
            Boss boss = hunt.Quest?.Boss;
            Point(lizardArrow, hunt.Over || !hunt.Foe ? null : (Body)lizard);
            Point(beastArrow, hunt.Over || hunt.Foe ? null : hunt.Versus != null ? NearestRival(me) : boss ?? (hunt.Quest == null ? NearestCritter(me) : NearestNest(me)));
            Point(goalArrow, hunt.Over ? null : hunt.Quest?.Core);
            Point(allyArrow, ally);
            Point(flowerArrow, flower);
        }

        private Body NearestNest(Body me)
        {
            Body near = null;
            foreach (Nest nest in hunt.Quest.Nests)
                if (nest.Hp > 0 && (near == null || Geo.Distance(nest, me) < Geo.Distance(near, me))) near = nest;
            return near;
        }

        private void Point(in Arrow arrow, Body at)
        {
            Vector2 screen = default;
            bool shown = at != null && !stage.Project(at.X, 1, at.Z, out screen);
            if (arrow.Root.gameObject.activeSelf != shown) arrow.Root.gameObject.SetActive(shown);
            if (!shown) return;
            float scale = canvas.scaleFactor;
            Vector2 size = self.rect.size;
            Vector2 p = screen / scale;
            float left = lastSafe.xMin / scale + coach.Column, right = (lastScreen.x - lastSafe.xMax) / scale;
            float bottom = lastSafe.yMin / scale, top = (lastScreen.y - lastSafe.yMax) / scale;
            arrow.Root.anchoredPosition = new Vector2(
                Mathf.Min(size.x - Edge - right, Mathf.Max(Edge + left, p.x)),
                Mathf.Max(230 + bottom, Mathf.Min(size.y - 110 - top, p.y)));
            float angle = Mathf.Atan2(p.y - size.y / 2, p.x - size.x / 2) * Mathf.Rad2Deg;
            arrow.Cap.localRotation = Quaternion.Euler(0, 0, angle);
        }

        /// <summary>Recalcule les positions quand l'écran, la zone sûre ou l'échelle changent.</summary>
        private void Layout()
        {
            Rect area = Ui.Safe;
            var screen = new Vector2(Ui.Display.x, Ui.Display.y);
            float scale = canvas.scaleFactor;
            bool noTouch = !Application.isMobilePlatform && Touchscreen.current == null;
            if (area == lastSafe && screen == lastScreen && scale == lastScale && noTouch == pointerOnly) return;
            lastSafe = area;
            lastScreen = screen;
            lastScale = scale;
            pointerOnly = noTouch;

            safe.anchorMin = new Vector2(area.xMin / screen.x, area.yMin / screen.y);
            safe.anchorMax = new Vector2(area.xMax / screen.x, area.yMax / screen.y);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            Vector2 full = screen / scale;
            float safeWidth = area.width / scale;

            beast.sizeDelta = new Vector2(Mathf.Min(430, safeWidth - 140), beast.sizeDelta.y);
            mode.Layout(Mathf.Min(430, safeWidth - 140));
            picker.Layout(full, safeWidth);
            coach.Layout(full, safeWidth, pointerOnly);
            streak.Place(coach.Column > 0);

            banner.fontSize = Mathf.RoundToInt(Mathf.Clamp(full.x * 0.064f, 22, 40));
            RectTransform b = banner.rectTransform;
            b.anchorMin = b.anchorMax = new Vector2(0.5f, 0.76f);
            b.pivot = new Vector2(0.5f, 1);
            b.anchoredPosition = Vector2.zero;
            b.sizeDelta = new Vector2(full.x * 0.9f, banner.fontSize * 2.2f);
            banner.alignment = TextAnchor.UpperCenter;

            Ui.Place(hintBack.rectTransform, 0.5f, 1, 0, -92, hintBack.rectTransform.sizeDelta.x, hintBack.rectTransform.sizeDelta.y);
            hint.text = "";

            Vector2 spot = pointerOnly ? new Vector2(28, 28) : full.y <= ShortScreen ? new Vector2(168, 40) : new Vector2(24, 184);
            superView.anchoredPosition = new Vector2(-spot.x - 41, spot.y + 41);

            moveView.gameObject.SetActive(!pointerOnly);
            fireView.gameObject.SetActive(!pointerOnly);
            float leftInset = area.xMin / scale, rightInset = (screen.x - area.xMax) / scale, bottomInset = area.yMin / scale;
            Controls.SetHomes(new Vector2(92 + leftInset, 104 + bottomInset), new Vector2(full.x - 92 - rightInset, 104 + bottomInset));
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus) Controls?.Release();
        }
    }
}
