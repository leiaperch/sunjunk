using System;
using System.Collections;
using Coop.Net;
using Coop.Sim;
using Coop.UI;
using UnityEngine;
using EventType = Coop.Sim.EventType;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Coop.Game
{
    /// <summary>Boucle du jeu : menus, chasse, pause et fin.</summary>
    public sealed class Game : MonoBehaviour
    {
        private enum Mode { Menu, Room, Play, Pause, End }

        private const float MaxFrame = 0.1f, EndDelay = 2.6f, SlowFrame = 1 / 38f, LowestScale = 0.6f;
        private const int SlowFrames = 45, BaseRate = 60, BestRate = 120;
        private const float SnapShare = 0.2f, HeavyFreeze = 0.05f, PopFreeze = 0.03f, FreezeRest = 0.22f, SlowPace = 0.3f, WaitPace = 0.12f, SlowTime = 0.75f;
        [SerializeField] private Library library;
        [SerializeField] private Camera view;

        /// <summary>Appelé après chaque image, par les outils de capture.</summary>
        public Action Ticked;
        /// <summary>Laisse aussi le champion du joueur aux bots.</summary>
        public bool Auto;
        /// <summary>Le champion joué est conduit comme un bot, interface de jeu affichée ; réservé aux captures.</summary>
        public bool Pilot;

        private Mode mode;
        private Mood mood;
        private CameraRig rig;
        private Effects effects;
        private Showcase showcase;
        private Menu menu;
        private Progress progress;
        private Stage3D stage;
        private Hud hud;
        private Dialogs dialogs;
        private Sounds sounds;
        private Music music;
        private Hunt hunt;
        private const double QuietLimit = 1;
        private readonly Online online = new Online();
        private OnlineScreen lobby;
        /// <summary>Partie à plusieurs affichée, ou nul en local.</summary>
        private Replica replica;
        private bool banked;
        private Report report;
        private Rules rules = new Rules();
        private int day = -1;
        private bool lessonLeads;
        private int gift;
        private Orders kept;
        private double left;
        private float freeze, rest, drag, ended, slow;

        public Hunt Hunt => hunt;
        public Stage3D Stage => stage;
        public Menu Menu => menu;
        public Progress Progress => progress;
        public Showcase Showcase => showcase;
        public Canvas Canvas { get; private set; }
        public Camera View => view;

        public void Prepare(Library look, Camera camera)
        {
            library = look;
            view = camera;
        }

        /// <summary>Vrai une fois l'accueil affiché.</summary>
        public bool Ready { get; private set; }

        private void Awake()
        {
            Application.targetFrameRate = Mathf.Clamp(Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value), BaseRate, BestRate);
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Ui.Title = library.title;
            Ui.Body = library.body;
            Ui.Strong = library.strong;
            Canvas = MakeCanvas();
            view.enabled = false;
        }

        /// <summary>Monte le jeu étape par étape derrière l'écran de chargement.</summary>
        private IEnumerator Start()
        {
            LoadingScreen loading = LoadingScreen.Create(Canvas.transform, library.loading);
            yield return null;
            mood = new Mood(transform);
            rig = new CameraRig(view);
            effects = new Effects(library);
            loading.Set(0.2f);
            yield return null;
            sounds = Sounds.Create(gameObject);
            music = Music.Create(gameObject);
            loading.Set(0.4f);
            yield return null;
            hud = Hud.Create(Canvas.transform, rig, Pause, SkipLesson, () => sounds.Click());
            dialogs = Dialogs.Create(Canvas.transform, sounds, music);
            progress = new Progress();
            loading.Set(0.55f);
            yield return null;
            lobby = new OnlineScreen(Canvas.transform, library, progress, online, sounds, LeaveRoom) { Visible = false };
            menu = new Menu(Canvas.transform, library, progress, dialogs, sounds, Begin, StartDaily, () => StartLesson(false), OpenLobby);
            loading.Set(0.75f);
            yield return null;
            for (int kind = 0; kind < CritterPuppet.Kinds; kind++)
            {
                CritterPuppet.Warm(kind);
                loading.Set(0.75f + 0.2f * (kind + 1) / CritterPuppet.Kinds);
                yield return null;
            }
            foreach (Material m in new[] { library.paint, library.mark, library.puff, library.wave, library.water, library.glow, library.streak, library.energy, library.smoke, library.liquid, library.scorch, library.puddle, library.trail }) Heat(m);
            view.enabled = true;
            OpenMenu();
            loading.transform.SetAsLastSibling();
            loading.Set(1);
            yield return null;
            Ready = true;
            loading.Hide();
        }

        /// <summary>Compile d'avance les programmes d'une matière du jeu : un effet affiché pour la première fois ne fige pas l'image.</summary>
        private static void Heat(Material look)
        {
            var layout = new[]
            {
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4),
            };
            UnityEngine.Experimental.Rendering.ShaderWarmup.WarmupShader(look.shader, new UnityEngine.Experimental.Rendering.ShaderWarmupSetup { vdecl = layout });
        }

        private Canvas MakeCanvas()
        {
            var go = new GameObject("Interface") { layer = LayerMask.NameToLayer("UI") };
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(390, 844);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public void OpenMenu()
        {
            online.Leave();
            replica = null;
            lobby.Visible = false;
            stage?.Close();
            showcase?.Close();
            stage = null;
            hunt = null;
            dialogs.Hide();
            hud.Visible = false;
            showcase = new Showcase(library, progress, rig, mood, effects);
            Turn(Mode.Menu);
            menu.Open(showcase);
        }

        public void OpenLobby() => OpenLobby(null);

        /// <summary>Montre la salle, ou l'entrée si aucune salle n'est rejointe.</summary>
        /// <param name="reason">Phrase à montrer, ou nul.</param>
        private void OpenLobby(string reason)
        {
            sounds.Click();
            showcase?.Close();
            stage?.Close();
            showcase = null;
            stage = null;
            hunt = null;
            menu.Hide();
            dialogs.Hide();
            hud.Visible = false;
            lobby.Visible = true;
            Turn(Mode.Room);
            lobby.Refresh(reason);
            lobby.Focus();
        }

        private void LeaveRoom()
        {
            sounds.Click();
            if (!lobby.Inside) { OpenMenu(); return; }
            online.Leave();
            lobby.Forget();
            lobby.Refresh();
            lobby.Focus();
        }

        /// <summary>Bouton Jouer : la première fois, la partie guidée passe avant.</summary>
        private void Begin()
        {
            if (progress.Newcomer && !Auto) StartLesson(true);
            else StartHunt();
        }

        /// <param name="leads">Vrai si une vraie partie suit quand on passe.</param>
        public void StartLesson(bool leads)
        {
            lessonLeads = leads;
            day = -1;
            rules = Rules.Training;
            Again();
        }

        private void SkipLesson()
        {
            if (mode != Mode.Play || hunt?.Lesson == null) return;
            sounds.Click();
            progress.SeeLesson();
            if (lessonLeads) StartHunt();
            else OpenMenu();
        }

        private void StartHunt()
        {
            rules = progress.Rules;
            day = -1;
            Again();
        }

        private void StartDaily()
        {
            day = Daily.Today;
            rules = Daily.Of(day);
            Again();
        }

        private void Again() => StartHunt(UnityEngine.Random.Range(1, 1000000));

        public void StartHunt(int seed, Rules chosen)
        {
            rules = chosen;
            StartHunt(seed);
        }

        public void StartHunt(int seed)
        {
            replica = null;
            var lineup = new Lineup(progress, rules, seed);
            Show(new Hunt(lineup.Heroes, Auto ? -1 : 0, (uint)seed, gear: lineup.Gears, rules: rules), i => lineup.Skins[i]);
        }

        /// <summary>Affiche une chasse à plusieurs qui vient de commencer.</summary>
        private void Follow(Replica next)
        {
            day = -1;
            int[] skins = online.Skins;
            Show(next.Hunt, i => skins[i]);
            replica = next;
        }

        private void Show(Hunt next, Func<int, int> skin)
        {
            showcase?.Close();
            showcase = null;
            stage?.Close();
            view.ResetProjectionMatrix();
            menu.Hide();
            lobby.Visible = false;
            dialogs.Hide();
            hunt = next;
            Resources.UnloadUnusedAssets();
            stage = new Stage3D(hunt, library, rig, mood, effects, i => Lineup.Shown(next, skin, i));
            hud.Load(hunt);
            sounds.Tune(hunt.Rules.Mode);
            hud.Visible = true;
            hud.Controls.Release();
            kept = default;
            left = 0;
            ended = freeze = drag = 0;
            banked = false;
            Turn(Mode.Play);
        }

        private void Turn(Mode next)
        {
            mode = next;
            hud.Controls.Active = next == Mode.Play;
            music.Play(next == Mode.Play || next == Mode.Pause ? library.MusicOf(hunt.Rules) : library.homeMusic);
        }

        public void Pause()
        {
            if (mode != Mode.Play) return;
            sounds.Click();
            hud.Controls.Release();
            Turn(Mode.Pause);
            dialogs.ShowPause(Resume, () => { sounds.Click(); if (hunt.Lesson != null) progress.SeeLesson(); OpenMenu(); });
        }

        private void Resume()
        {
            sounds.Click();
            dialogs.Hide();
            hud.Controls.Release();
            Turn(Mode.Play);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) lobby?.Stamp();
            if (paused && mode == Mode.Play && replica == null) Pause();
        }

        private void Update()
        {
            if (!Ready) return;
            float dt = Mathf.Min(MaxFrame, Time.deltaTime);
            Keyboard keys = Keyboard.current;
            if (keys != null && (keys.escapeKey.wasPressedThisFrame || keys.pKey.wasPressedThisFrame))
            {
                if (mode == Mode.Play) Pause();
                else if (mode == Mode.Pause) Resume();
                else if (mode == Mode.End) Quit();
                else if (mode == Mode.Room) LeaveRoom();
                else if (keys.escapeKey.wasPressedThisFrame && !menu.Back()) Application.Quit();
            }
            if (online.State != LinkState.Idle) Connect(dt);
            switch (mode)
            {
                case Mode.Room:
                    lobby.Tick();
                    break;
                case Mode.Pause when replica != null:
                    Play(dt);
                    break;
                case Mode.Menu:
                    menu.Tick(dt);
                    break;
                case Mode.Play:
                    Lighten(Time.unscaledDeltaTime);
                    Play(dt);
                    break;
                case Mode.End:
                    Play(dt);
                    break;
            }
            Ticked?.Invoke();
        }

        /// <summary>Fait avancer la connexion et suit les départs et les coupures.</summary>
        private void Connect(float dt)
        {
            if (replica != null && hunt?.Player != null)
            {
                Orders orders = default;
                if (Auto) orders = Bots.Think(hunt, hunt.Player, dt);
                else if (mode == Mode.Play) orders = hud.Controls.Read(hunt.Player, dt);
                int pick = hud.TakePick();
                if (pick > 0) orders.Pick = pick;
                online.Send(orders);
            }
            online.Tick(dt);
            Replica next = online.Replica;
            if (next != null && next != replica && next.Ready) Follow(next);
            hud.Warn(replica != null && !hunt.Over && online.Quiet > QuietLimit ? "Connexion coupée, on te ramène…" : null);
            if (online.State == LinkState.Lost && (mode == Mode.Play || mode == Mode.Pause)) OpenLobby("La partie a été coupée.");
        }

        private void Quit()
        {
            if (replica != null && online.State != LinkState.Lost) OpenLobby();
            else OpenMenu();
        }

        /// <summary>En solo, la partie attend le choix d'un bricolage.</summary>
        private bool Choosing => replica == null && !Pilot && !Auto && mode == Mode.Play && !hunt.Over && hunt.Player != null && hunt.Player.Offer > 0;

        private void Play(float dt)
        {
            bool waiting = Choosing;
            hud.Running = replica != null;
            hud.Controls.Active = mode == Mode.Play && !waiting;
            if (replica == null) Advance(dt);
            foreach (SimEvent e in hunt.Events) React(e);
            hunt.Events.Clear();
            Aim? aim = !hunt.Over && mode == Mode.Play && hud.Controls.TryAim(out Aim a) ? a : (Aim?)null;
            stage.Tick(waiting ? dt * WaitPace : dt, aim, false, replica == null ? (float)(left / Config.Step) : 1);
            hud.Tick(dt);
            if (hunt.Over && mode != Mode.End) Finish(dt);
        }

        private void Advance(float dt)
        {
            freeze -= dt;
            rest -= dt;
            drag -= dt;
            if (freeze <= 0) left += Even(dt) * (drag > 0 && replica == null ? SlowPace : 1);
            Orders orders = default;
            int pick = hud.TakePick();
            if (Choosing && pick == 0)
            {
                left = 0;
                kept = default;
                return;
            }
            if (hunt.Player != null && mode == Mode.Play) Merge(ref orders, hud.Controls.Read(hunt.Player, dt));
            while (left >= Config.Step)
            {
                left -= Config.Step;
                stage.Remember();
                if (Pilot && hunt.Lesson != null) orders = hunt.Lesson.Follow();
                else if (Pilot && hunt.Player != null) orders = Bots.Think(hunt, hunt.Player, Config.Step);
                if (pick > 0) orders.Pick = pick;
                hunt.Step(Config.Step, orders);
                orders.Fire = orders.Special = false;
                orders.Pick = pick = 0;
            }
            kept = orders;
        }

        /// <summary>Arrondit la durée d'une image au nombre de pas le plus proche, pour garder le même nombre de pas d'une image à l'autre.</summary>
        private static double Even(float dt)
        {
            double steps = Math.Round(dt / Config.Step);
            return steps >= 1 && Math.Abs(dt - steps * Config.Step) < Config.Step * SnapShare ? steps * Config.Step : dt;
        }

        private void Finish(float dt)
        {
            if (!banked)
            {
                banked = true;
                if (hunt.Lesson != null) gift = progress.FinishLesson();
                else report = progress.Bank(hunt, day);
            }
            ended += dt;
            if (ended < EndDelay) return;
            Turn(Mode.End);
            dialogs.ShowEnd(Ending());
        }

        private EndCard Ending()
        {
            if (hunt.Lesson != null) return Graduation();
            bool together = replica != null;
            int next = rules.Level + 1;
            EndCard card = Endings.Of(hunt, report);
            card.AgainLabel = together ? "Retour à la salle" : card.Won ? "Rejouer" : "Prendre sa revanche";
            card.QuitLabel = "Accueil";
            card.OnQuit = () => { sounds.Click(); OpenMenu(); };
            card.OnAgain = () => { if (together) OpenLobby(); else { sounds.Click(); Again(); } };
            if (together || !card.Won || rules.Level == 0 || next > Levels.Count || !progress.Reachable(next)) return card;
            card.NextLabel = "Niveau suivant";
            card.OnNext = () => { sounds.Click(); progress.Choose(next); StartHunt(); };
            return card;
        }

        private EndCard Graduation() => new EndCard
        {
            Won = true,
            Lesson = true,
            Title = "Tu sais jouer !",
            Text = "Retiens l’essentiel : au soleil il est blindé, à l’ombre il est fragile.",
            Loot = new Loot { Nuts = gift },
            NextLabel = "Jouer",
            OnNext = () => { sounds.Click(); StartHunt(); },
            AgainLabel = "Refaire le tuto",
            OnAgain = () => { sounds.Click(); Again(); },
            QuitLabel = "Accueil",
            OnQuit = () => { sounds.Click(); OpenMenu(); },
        };

        /// <summary>Garde un appui fait pendant une image sans pas de simulation.</summary>
        private void Merge(ref Orders orders, in Orders read)
        {
            orders = read;
            if (kept.Fire && !read.Fire)
            {
                orders.Fire = true;
                orders.FireAngle = kept.FireAngle;
            }
            if (!kept.Special || read.Special) return;
            orders.Special = true;
            orders.SpecialAngle = kept.SpecialAngle;
            orders.SpecialReach = kept.SpecialReach;
        }

        private void React(in SimEvent e)
        {
            stage.React(e);
            hud.React(e);
            sounds.React(e, hunt.Player?.Index ?? -1, hud.Combo);
            if (Ui.ReduceMotion) return;
            if (e.Type == EventType.Break) freeze = 0.12f;
            else if (e.Type == EventType.DoorHit) freeze = 0.1f;
            else if (e.Type == EventType.Bet) freeze = 0.08f;
            else if (e.Type == EventType.Stage && e.Stage == Coop.Sim.Stage.Won)
            {
                freeze = 0.09f;
                drag = SlowTime;
            }
            else if (rest <= 0 && (e.Type == EventType.Pop || e.Type == EventType.Hit && e.Flag))
            {
                freeze = e.Type == EventType.Pop ? PopFreeze : HeavyFreeze;
                rest = FreezeRest;
            }
        }

        /// <summary>Revient à 60 images par seconde, puis baisse la définition, quand le téléphone peine.</summary>
        private void Lighten(float dt)
        {
            if (Application.isEditor) return;
            bool fast = Application.targetFrameRate > BaseRate;
            slow = dt > (fast ? 1f / BaseRate + 0.002f : SlowFrame) ? slow + 1 : Mathf.Max(0, slow - 0.5f);
            if (slow < SlowFrames) return;
            slow = 0;
            if (fast)
            {
                Application.targetFrameRate = BaseRate;
                return;
            }
            UniversalRenderPipelineAsset asset = UniversalRenderPipeline.asset;
            asset.renderScale = Mathf.Max(LowestScale, asset.renderScale * 0.85f);
        }
    }
}
