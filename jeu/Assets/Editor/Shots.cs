using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using Coop.Net;
using Coop.Sim;
using Coop.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Coop.EditorTools
{
    /// <summary>
    /// Captures du jeu en ligne de commande, plusieurs prises par lancement.
    /// -coopOut dossier, -coopFps images par seconde de jeu, -coopPlan "plan:champion:LxH:instants[:graine]" séparés par des points-virgules.
    /// Plans : attente (salle ouverte sur le serveur local, arène et mode comme pour chasse), menu, riche (accueil après trois chasses), grille, allie, fiche, super, traversee, reglages, chasse (bots), joueur (un joueur conduit comme un bot, interface complète), solo (joueur immobile), fin (jusqu'à la fin de la partie), pause.
    /// </summary>
    public static class Shots
    {
        private static readonly string[] Menus = { "menu", "riche", "grille", "allie", "fiche", "coup", "super", "reglages", "parties", "camp", "boutique", "succes", "classes", "salle", "attente", "traversee" };
        private const int MostErrors = 20;
        /// <summary>Encoche simulée, en fraction du grand côté.</summary>
        private const float Notch = 0.035f;
        private const float EndDelay = 3.4f, Longest = 900;

        private static string folder;
        private static string[] takes;
        private static int take, next, errors;
        private static float clock, over;
        private static bool played;
        private static string plan;
        private static HeroId hero;
        private static float[] times;
        private static RenderTexture target;
        private static Game.Game game;
        private static Camera overlay;
        private static RenderTexture sheet;

        public static void Run()
        {
            folder = Arg("-coopOut", "Captures");
            takes = Arg("-coopPlan", "menu:Magpie:540x1170:1").Split(';');
            Directory.CreateDirectory(folder);
            if (Arg("-coopPortraits", "0") == "1") Portraits.Run();
            Game.Progress.Volatile = true;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            EditorSceneManager.OpenScene("Assets/Scenes/Jeu.unity");
            Application.logMessageReceived += Watch;
            EditorApplication.update += Drive;
            EditorApplication.EnterPlaymode();
        }

        private static string Arg(string name, string otherwise)
        {
            string[] all = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(all, name);
            return i < 0 ? otherwise : all[i + 1];
        }

        private static void Watch(string text, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error) return;
            if (++errors > MostErrors) Leave(2);
        }

        private static void Drive()
        {
            if (!EditorApplication.isPlaying || game != null) return;
            game = UnityEngine.Object.FindFirstObjectByType<Game.Game>();
            if (game == null) return;
            if (!game.Ready)
            {
                game = null;
                return;
            }
            Time.captureDeltaTime = 1f / int.Parse(Arg("-coopFps", "30"));
            AudioListener.volume = 0;
            game.Canvas.renderMode = RenderMode.ScreenSpaceCamera;
            game.Canvas.worldCamera = overlay = Overlay();
            game.Canvas.planeDistance = 1.2f;
            game.Ticked = Tick;
            Begin();
        }

        /// <summary>Caméra d'interface à part, car celle du jeu a une image décalée pendant la sélection.</summary>
        private static Camera Overlay()
        {
            int layer = game.Canvas.gameObject.layer;
            var camera = new GameObject("Interface des captures").AddComponent<Camera>();
            camera.cullingMask = 1 << layer;
            camera.nearClipPlane = 0.1f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.enabled = false;
            game.View.cullingMask &= ~(1 << layer);
            return camera;
        }

        private static void Begin()
        {
            string[] parts = takes[take].Split(':');
            plan = parts[0];
            hero = (HeroId)Enum.Parse(typeof(HeroId), parts[1]);
            string[] size = parts[2].Split('x');
            times = Array.ConvertAll(parts[3].Split(','), s => float.Parse(s, CultureInfo.InvariantCulture));
            RenderTexture old = target;
            target = new RenderTexture(int.Parse(size[0]), int.Parse(size[1]), 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            game.View.targetTexture = target;
            sheet = new RenderTexture(target.descriptor);
            overlay.targetTexture = sheet;
            bool tall = target.height > target.width;
            float notch = Notch * Mathf.Max(target.width, target.height);
            Ui.FakeDisplay = new Vector2(target.width, target.height);
            Ui.FakeSafe = tall ? new Rect(0, notch * 0.6f, target.width, target.height - notch * 1.6f) : new Rect(notch, 0, target.width - notch * 2, target.height);
            if (old != null) UnityEngine.Object.Destroy(old);
            clock = over = 0;
            next = 0;
            played = false;
            game.Progress.Put(0, hero);
            if (Array.IndexOf(Menus, plan) >= 0)
            {
                if (plan != "menu") for (int i = 1; i <= 3; i++) game.Progress.Bank(Played(i));
                game.OpenMenu();
                if (parts.Length > 4) game.Showcase.Try(hero, int.Parse(parts[4]));
                if (plan == "grille") game.Menu.Browse(-1);
                else if (plan == "allie") game.Menu.Browse(1);
                else if (plan == "fiche" || plan == "coup" || plan == "super") game.Menu.See(hero);
                else if (plan == "traversee")
                {
                    if (parts.Length > 5) Won(int.Parse(parts[5]));
                    game.Menu.Go(Coop.Game.Menu.Page.Journey);
                }
                else if (plan == "reglages") game.Menu.ShowSettings();
                else if (plan == "parties") game.Menu.Go(Game.Menu.Page.Events);
                else if (plan == "camp") game.Menu.Go(Game.Menu.Page.Camp);
                else if (plan == "boutique") game.Menu.Go(Game.Menu.Page.Shop);
                else if (plan == "succes") game.Menu.Go(Game.Menu.Page.Awards);
                else if (plan == "classes") game.Menu.Go(Game.Menu.Page.Classes);
                else if (plan == "salle") game.OpenLobby();
                else if (plan == "attente") Wait(parts);
                return;
            }
            if (plan == "premier")
            {
                Discover();
                return;
            }
            if (plan == "tuto")
            {
                Teach();
                return;
            }
            game.Auto = plan != "solo" && plan != "pause" && plan != "joueur" && plan != "combat" && plan != "choix" && plan != "bricolage" && plan != "porte" && plan != "arret";
            game.Pilot = plan == "joueur" || plan == "combat" || plan == "bricolage" || plan == "porte";
            var rules = new Rules(parts.Length > 5 ? (ArenaId)int.Parse(parts[5]) : ArenaId.Dunes, parts.Length > 6 ? (ModeId)int.Parse(parts[6]) : ModeId.Hunt);
            tricks = parts.Length > 8 ? int.Parse(parts[8]) : 0;
            seen = 0;
            if (parts.Length > 7 && parts[7] != "") rules = Levels.RulesOf(int.Parse(parts[7]));
            game.StartHunt(parts.Length > 4 ? int.Parse(parts[4]) : 7, rules);
        }

        private const string LocalServer = "ws://127.0.0.1:8080";
        private static Online online;
        private static Rules asked;

        /// <summary>Ouvre une salle sur le serveur lancé à côté.</summary>
        private static void Wait(string[] parts)
        {
            asked = new Rules((ArenaId)int.Parse(parts[5]), (ModeId)int.Parse(parts[6]));
            game.OpenLobby();
            online = (Online)typeof(Coop.Game.Game).GetField("online", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(game);
            online.Leave();
            online.Create(LocalServer);
        }

        /// <summary>Marque les premiers niveaux gagnés à deux ou trois étoiles, ouvre les deux premiers coffres et choisit le suivant.</summary>
        private static void Won(int levels)
        {
            object data = typeof(Game.Progress).GetField("data", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(game.Progress);
            var stars = (int[])data.GetType().GetField("stars").GetValue(data);
            for (int i = 0; i < levels; i++) stars[i] = 2 + i % 2;
            game.Progress.OpenChest(0);
            game.Progress.Choose(Mathf.Min(levels + 1, Levels.Count));
        }

        private static Hunt Played(int seed)
        {
            var hunt = new Hunt(new[] { game.Progress.Team(0), game.Progress.Team(1), game.Progress.Team(2) }, -1, (uint)seed);
            while (hunt.Stage != Sim.Stage.Won && hunt.Stage != Sim.Stage.Lost) hunt.Step(1.0 / 30, default);
            return hunt;
        }

        private static void Tick()
        {
            clock += Time.deltaTime;
            if (plan == "super" && !played && clock > 0.5f)
            {
                played = true;
                game.Showcase.ShowSuper();
            }
            if (plan == "coup" && !played && clock > 0.5f)
            {
                played = true;
                Hit();
            }
            if (plan == "premier" || plan == "tuto")
            {
                if (plan == "premier" ? Discovering() : Taught()) return;
                if (++take < takes.Length) Begin();
                else Leave(errors > 0 ? 1 : 0);
                return;
            }
            if (plan == "combat" && !played) Provoke();
            if ((plan == "choix" || plan == "bricolage" || plan == "porte" || plan == "arret") && !played) Equip();
            if (plan == "bricolage" && (tricks == Lamp ? Planted(out float at) : Latest(out at)) && at > seen + EffectGap && next < times.Length)
            {
                if (Now() < at + times[next]) return;
                seen = at;
                Save("effet-" + next++);
            }
            if (plan == "bricolage" && clock < Longest / 2 && next < times.Length) return;
            if (plan == "bricolage" && next < times.Length) Save("sans-effet");
            if (plan == "bricolage") next = times.Length;
            if (plan == "pause" && !played && clock > 1)
            {
                played = true;
                game.Pause();
            }
            if (plan == "attente" && !played && online.Room != null)
            {
                played = true;
                online.Setup(asked.Arena, asked.Mode);
            }
            bool done = false;
            if (plan == "fin")
            {
                if (game.Hunt.Over) over += Time.deltaTime;
                done = over > EndDelay || clock > Longest;
                if (done) Save("bilan");
            }
            if (plan == "combat" && !played) return;
            if (next < times.Length && clock >= times[next]) Save(times[next++].ToString("000.00", CultureInfo.InvariantCulture));
            if (!done && (plan == "fin" || next < times.Length)) return;
            if (++take < takes.Length) Begin();
            else Leave(errors > 0 ? 1 : 0);
        }

        /// <summary>Boutons d'une sauvegarde neuve, dans l'ordre : Jouer, Passer, puis Jouer depuis le menu.</summary>
        private static readonly string[] FirstTaps = { "Begin", "SkipLesson", "OpenMenu", "Begin" };
        private static void Discover()
        {
            game.Auto = game.Pilot = false;
            object data = typeof(Game.Progress).GetField("data", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(game.Progress);
            data.GetType().GetField("lesson").SetValue(data, 0);
            game.OpenMenu();
        }

        /// <summary>Appuie sur le bouton suivant à chaque instant du plan, puis photographie une seconde après.</summary>
        private static bool Discovering()
        {
            if (!played && next < times.Length && clock >= times[next])
            {
                typeof(Game.Game).GetMethod(FirstTaps[next], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(game, null);
                played = true;
            }
            if (!played || clock < times[next] + 1) return next < times.Length;
            Save(FirstTaps[next] + "-" + next + (game.Hunt?.Lesson != null ? "-tuto" : ""));
            next++;
            played = false;
            return next < times.Length;
        }

        private const float StepSlot = 10, PraiseSlot = 9;
        private static float stepClock;
        private static int stepSeen;
        private static bool praised;

        /// <summary>Partie guidée, commandes tactiles affichées sauf avec « pc » en cinquième valeur.</summary>
        private static void Teach()
        {
            string[] parts = takes[take].Split(':');
            bool tactile = parts.Length < 5 || parts[4] != "pc";
            if (tactile && Touchscreen.current == null) InputSystem.AddDevice<Touchscreen>();
            else if (!tactile && Touchscreen.current != null) InputSystem.RemoveDevice(Touchscreen.current);
            game.Auto = false;
            game.Pilot = true;
            stepClock = 0;
            stepSeen = 0;
            praised = false;
            game.StartLesson(false);
        }

        /// <summary>Photographie chaque étape : l'instant vaut dix par étape plus les secondes depuis la consigne, neuf pour la félicitation, et 70 et plus après la fin.</summary>
        private static bool Taught()
        {
            if (clock > Longest) return false;
            Lesson lesson = game.Hunt.Lesson;
            int step = game.Hunt.Over ? Lesson.StepCount : (int)lesson.Step;
            bool praising = lesson.Praising && !game.Hunt.Over;
            if (step != stepSeen || praising != praised) stepClock = 0;
            stepSeen = step;
            praised = praising;
            stepClock += Time.deltaTime;
            float now = step * StepSlot + (praising ? PraiseSlot + Mathf.Min(stepClock, 0.9f) : Mathf.Min(stepClock, PraiseSlot - 0.1f));
            if (next < times.Length && now >= times[next]) Save(times[next++].ToString("00.00", CultureInfo.InvariantCulture));
            return next < times.Length;
        }

        private const float ProvokeFrom = 4, ProvokeForce = 8, ProvokeLate = 25;
        private static bool full;

        /// <summary>Remplit la jauge du joueur ; les instants du plan se comptent depuis le départ de son super.</summary>
        private static void Provoke()
        {
            Hero player = game.Hunt?.Player;
            bool late = clock > ProvokeLate;
            if (player != null && clock > ProvokeFrom)
            {
                if (full && !player.Ready || late)
                {
                    if (late) Debug.Log($"[Coop] {hero} : super jamais lancé");
                    full = false;
                    played = true;
                    clock = 0;
                    return;
                }
                player.GainSuper(1e6);
                player.Scrap = Math.Max(player.Scrap, 6);
                if (tricks > 0) player.Tricks = tricks;
                full = player.Ready;
                if (clock > ProvokeForce && full && player.Up)
                {
                    double angle = Geo.AngleTo(player, game.Hunt.Lizard);
                    typeof(Hero).GetMethod("Special", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player, new object[] { new Orders { Special = true, SpecialAngle = angle, SpecialReach = 4 } });
                }
            }
        }

        /// <summary>Phares de Roz seuls : la photo attend que sa portière soit plantée.</summary>
        private const int Lamp = 8;
        private static bool Planted(out float at)
        {
            at = Now();
            return hero == HeroId.Roz ? game.Hunt.Doors[0] != null && game.Hunt.Doors[0].T > 0.5 : Latest(out at);
        }

        private const float EffectGap = 1.2f, OfferAt = 1;
        private static int tricks;
        private static float seen;

        /// <summary>Donne les bricolages du plan au joueur, puis ouvre une proposition pour le plan « choix ».</summary>
        private static void Equip()
        {
            Hero player = game.Hunt?.Player;
            if (player == null || clock < OfferAt) return;
            player.Tricks = tricks;
            if (plan == "choix" || plan == "arret") player.Offer = Tinkers.Patience;
            played = true;
            if (plan == "arret") game.Pause();
        }

        private static object View => Inner(Inner(game, "stage"), "tinkers");
        private static object Inner(object from, string field) => from.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(from);
        private static float Now() => (float)Inner(View, "time");

        /// <summary>Dernier instant où un bricolage du joueur s'est montré.</summary>
        private static bool Latest(out float at)
        {
            var all = (float[])Inner(View, "lately");
            at = 0;
            for (int i = 0; i < Tinkers.PerHero; i++) at = Mathf.Max(at, all[(int)hero * Tinkers.PerHero + i]);
            return at > 0;
        }

        /// <summary>Joue le coup de base du champion sur sa fiche.</summary>
        private static void Hit()
        {
            const BindingFlags inner = BindingFlags.Instance | BindingFlags.NonPublic;
            Type stage = typeof(Game.Showcase);
            ((float[])stage.GetField("cheers", inner).GetValue(game.Showcase))[(int)hero] = -5;
            ((Game.HeroPuppet[])stage.GetField("puppets", inner).GetValue(game.Showcase))[(int)hero].Act("coup", 1, 0);
        }

        private static void Save(string moment)
        {
            string name = $"{take:00}-{plan}-{hero}-{target.width}-{moment}";
            foreach (Transform t in game.Canvas.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = game.Canvas.gameObject.layer;
            Canvas.ForceUpdateCanvases();
            game.View.Render();
            Color[] scene = Read(target), dark = Interface(Color.black), light = Interface(Color.white);
            for (int i = 0; i < scene.Length; i++)
            {
                Color under = scene[i].linear, low = dark[i].linear, high = light[i].linear;
                scene[i] = new Color(under.r * (high.r - low.r) + low.r, under.g * (high.g - low.g) + low.g, under.b * (high.b - low.b) + low.b).gamma;
            }
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            picture.SetPixels(scene);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());
            UnityEngine.Object.Destroy(picture);
            string state = game.Hunt == null ? "sélection" : $"{game.Hunt.Stage}, lézard {game.Hunt.Lizard.State}, vie {game.Hunt.Lizard.Hp:0}, temps {game.Hunt.Time:0}";
            Debug.Log($"[Coop] {name} : {state}");
        }

        /// <summary>Interface seule sur un fond uni ; noir et blanc suffisent à retrouver sa transparence.</summary>
        private static Color[] Interface(Color back)
        {
            overlay.backgroundColor = back;
            overlay.Render();
            return Read(sheet);
        }

        private static Color[] Read(RenderTexture from)
        {
            RenderTexture.active = from;
            var picture = new Texture2D(from.width, from.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0);
            RenderTexture.active = null;
            Color[] pixels = picture.GetPixels();
            UnityEngine.Object.Destroy(picture);
            return pixels;
        }

        private static void Leave(int code)
        {
            EditorApplication.update -= Drive;
            Debug.Log($"[Coop] fin, erreurs : {errors}");
            EditorApplication.Exit(code);
        }
    }
}
