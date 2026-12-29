using System;
using Coop.Net;
using Coop.Sim;
using Coop.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Coop.Game
{
    /// <summary>Page « En ligne » : créer une salle ou saisir un code, puis composer l'équipe.</summary>
    internal sealed class OnlineScreen
    {
        private sealed class SeatCard
        {
            public RectTransform Box;
            public ShapeGraphic Face, Team;
            public PictureGraphic Picture;
            public Text Name, State;
            public GameObject Tick;
        }

        private sealed class HeroCard
        {
            public RectTransform Box;
            public Button Button;
            public ShapeGraphic Face;
            public PictureGraphic Picture;
            public Text Label;
        }

        private const string AddressKey = "sunjunk.serveur", TicketKey = "sunjunk.place", TicketTimeKey = "sunjunk.place.date";
        private const long TicketSeconds = 600;
        private const float Margin = 20, Head = 60, SafeTop = 14, SafeBottom = 18, Gap = 10, Column = 380, SeatHeight = 132, HeroHeight = 66, Field = 52, Line = 22;
        private const int AddressLength = 80, Port = 8080;
        private const int PerRow = 4;
        private const float DuoSeat = 100, TeamStrip = 7;
        private static readonly Color Ours = Ui.Hex(0x29a9ff), Theirs = Ui.Hex(0xff3b5c);

        private readonly RectTransform root, back, door, room, create, join, resume, ready, arena, mode, copy, swap;
        private readonly Text title, intro, or, status, code, share, arenaName, modeName, readyLabel;
        private readonly InputField codeField, address;
        private readonly SeatCard[] seats = new SeatCard[Limits.Seats];
        private readonly HeroCard[] heroes = new HeroCard[Profile.Count];
        private readonly Texture[] pictures;
        private readonly Progress progress;
        private readonly Online online;
        private readonly Sounds sounds;
        private bool picked, returning;
        private string kept;
        private string notice = "";
        private int countdown;
        private float countedAt;
        private bool counting;

        public OnlineScreen(Transform canvas, Library look, Progress progress, Online online, Sounds sounds, Action onBack)
        {
            this.progress = progress;
            this.online = online;
            this.sounds = sounds;
            pictures = look.portraits;
            root = Ui.Stretch(Ui.Node("En ligne", canvas));
            PageHeader.Wall(root);
            back = Box(Ui.Block(root, "", 0, Ui.Night2, Ui.Hex(0x1a0d36), Ui.Light, onBack, "back"));
            title = Ui.Label(root, Ui.Title, 24, Ui.Light, TextAnchor.MiddleLeft, "En ligne");
            status = Ui.Label(root, Ui.Strong, 15, Ui.Sun);
            Wrap(status);

            door = Ui.Stretch(Ui.Node("Entrée", root));
            intro = Ui.Label(door, Ui.Body, 17, Ui.Light, TextAnchor.UpperCenter, "Jouez à trois contre les monstres, ou à six en deux équipes. Des bots prennent les places vides.");
            Wrap(intro);
            create = Box(Ui.Block(door, "Créer une salle", 20, Ui.Sun, Ui.SunCell, Ui.Night, Create));
            or = Ui.Label(door, Ui.Strong, 15, Ui.Soft, TextAnchor.MiddleCenter, "ou rejoins tes amis avec leur code");
            codeField = MakeField("Code", "CODE", Ui.Title, 26, Limits.CodeLength);
            codeField.onValidateInput = (text, at, letter) => Letter(letter);
            codeField.onSubmit.AddListener(_ => Join());
            join = Box(Ui.Block(door, "Rejoindre", 20, Ui.Mint, Ui.Hex(0x1f9c70), Ui.Night, Join));
            resume = Box(Ui.Block(door, "Revenir dans la partie", 18, Ui.Acid, Ui.Hex(0x7fa80a), Ui.Night, Return));
            address = MakeField("Adresse du serveur", "Adresse du serveur (version test)", Ui.Body, 16, AddressLength);
            address.keyboardType = TouchScreenKeyboardType.URL;
            address.text = PlayerPrefs.GetString(AddressKey, "");

            room = Ui.Stretch(Ui.Node("Salle", root));
            code = Ui.Label(room, Ui.Title, 40, Ui.Acid);
            share = Ui.Label(room, Ui.Body, 15, Ui.Light, TextAnchor.MiddleCenter, "Donne ce code à tes amis.");
            copy = Box(Ui.Block(room, "Copier", 14, Ui.Night2, Ui.Hex(0x1a0d36), Ui.Light, Copy));
            for (int i = 0; i < seats.Length; i++) seats[i] = MakeSeat(i);
            for (int i = 0; i < heroes.Length; i++) heroes[i] = MakeHero((HeroId)i);
            arena = Box(Ui.Block(room, "Arène", 15, Ui.Night2, Ui.Hex(0x1a0d36), Ui.Light, () => Change(1, 0)));
            arenaName = arena.GetComponentInChildren<Text>();
            mode = Box(Ui.Block(room, "Mode", 15, Ui.Night2, Ui.Hex(0x1a0d36), Ui.Light, () => Change(0, 1)));
            modeName = mode.GetComponentInChildren<Text>();
            swap = Box(Ui.Block(room, "Changer d’équipe", 15, Ui.Mint, Ui.Hex(0x1f9c70), Ui.Night, Swap));
            Fit(arenaName);
            Fit(modeName);
            ready = Box(Ui.Block(room, "Prêt", 24, Ui.Sun, Ui.SunCell, Ui.Night, ToggleReady));
            readyLabel = ready.GetComponentInChildren<Text>();
        }

        public bool Visible
        {
            get => root.gameObject.activeSelf;
            set => root.gameObject.SetActive(value);
        }

        /// <summary>Vrai quand une salle est rejointe.</summary>
        public bool Inside => online.Room != null && online.State != LinkState.Lost && online.State != LinkState.Idle;

        /// <summary>Prépare la page à l'ouverture.</summary>
        /// <param name="reason">Phrase à montrer, par exemple après une coupure, ou nul.</param>
        public void Refresh(string reason = null)
        {
            notice = reason ?? "";
            picked = Inside;
            Tick();
        }

        public void Focus() => (Inside ? ready : create).GetComponent<Button>().Select();

        public void Tick()
        {
            bool inside = Inside;
            if (door.gameObject.activeSelf == inside) door.gameObject.SetActive(!inside);
            if (room.gameObject.activeSelf != inside) room.gameObject.SetActive(inside);
            if (inside && !picked)
            {
                picked = true;
                notice = "";
                if (!returning) PickOwn(progress.Team(0));
                returning = false;
            }
            if (!inside) picked = false;
            KeepTicket();
            bool back = HasTicket;
            if (resume.gameObject.activeSelf != back) resume.gameObject.SetActive(back);
            Set(status, Status());
            if (inside) Fill(online.Room);
            Layout(inside);
        }

        private string Status()
        {
            if (online.Refusal == Refusal.ChampionTaken) return "Ce champion est déjà pris.";
            if (online.Refusal == Refusal.TooMany) return "Vous êtes trop nombreux pour ce mode.";
            switch (online.State)
            {
                case LinkState.Connecting: return "Connexion…";
                case LinkState.Reconnecting: return "Connexion coupée, on te ramène…";
                case LinkState.Lost: return notice.Length > 0 ? notice : Trouble();
                default: return notice;
            }
        }

        private string Trouble()
        {
            switch (online.Refusal)
            {
                case Refusal.BadVersion: return "Ta version du jeu est trop vieille pour ce serveur.";
                case Refusal.UnknownCode: return "Aucune salle avec ce code.";
                case Refusal.RoomFull: return "La salle est déjà pleine.";
                case Refusal.HuntRunning: return "La partie a déjà commencé. Réessaie à la fin.";
                case Refusal.ServerFull: return "Le serveur est plein. Réessaie dans quelques minutes.";
                case Refusal.SeatLost: return "Ta place a été rendue.";
            }
            if (online.Error == LinkError.Dropped) return "La connexion a été perdue. Rejoins la salle avec son code.";
            return online.Error == LinkError.BadUrl ? "Cette adresse de serveur n’est pas valide." : "Serveur injoignable. Vérifie ta connexion et l’adresse.";
        }

        private void Fill(RoomInfo info)
        {
            Set(code, info.Code);
            bool host = info.Seat == info.Host;
            Set(arenaName, info.Level > 0 ? "Niveau " + info.Level + " · " + Wording.Mode(info.Mode) : Map.Of(info.Arena).Name);
            Set(modeName, info.Level > 0 ? "La Traversée" : Wording.Mode(info.Mode));
            swap.gameObject.SetActive(info.Rules.Versus);
            arena.GetComponent<Button>().interactable = mode.GetComponent<Button>().interactable = host;
            for (int i = 0; i < seats.Length; i++)
            {
                seats[i].Box.gameObject.SetActive(i < info.Open);
                if (i < info.Open) Fill(seats[i], info.Seats[i], i == info.Seat);
                seats[i].Team.gameObject.SetActive(info.Rules.Versus);
                seats[i].Team.color = Side(info, i) == Side(info, info.Seat) ? Ours : Theirs;
            }
            for (int i = 0; i < heroes.Length; i++) Fill(heroes[i], (HeroId)i, info);
            bool set = info.Seats[info.Seat].Ready;
            if (info.Countdown != countdown || !counting)
            {
                countdown = info.Countdown;
                countedAt = Time.realtimeSinceStartup;
            }
            counting = countdown > 0;
            int left = counting ? Mathf.Max(0, Mathf.CeilToInt(countdown - (Time.realtimeSinceStartup - countedAt))) : 0;
            Set(readyLabel, set ? "Attends !" : "Prêt");
            Set(share, counting ? "Départ dans " + left + " s, avec ou sans les retardataires." : "Donne ce code à tes amis.");
        }

        private void Fill(SeatCard card, SeatInfo seat, bool mine)
        {
            card.Picture.gameObject.SetActive(seat.Taken);
            card.Tick.SetActive(seat.Taken && seat.Ready);
            card.Face.color = seat.Taken ? Profile.Of(seat.Hero).Tint : Ui.Night2;
            Set(card.Name, !seat.Taken ? "Libre" : mine ? "Toi" : Config.Hero(seat.Hero).Name);
            Set(card.State, !seat.Taken ? "Un bot jouera" : !seat.Connected ? "Coupé" : seat.Ready ? "Prêt" : "Se prépare");
            if (seat.Taken) card.Picture.Set(pictures[(int)seat.Hero], Ui.PauseCut);
        }

        private void Fill(HeroCard card, HeroId id, RoomInfo info)
        {
            bool mine = info.Seats[info.Seat].Hero == id, taken = false;
            for (int i = 0; i < info.Seats.Length; i++) taken |= i != info.Seat && Side(info, i) == Side(info, info.Seat) && info.Seats[i].Taken && info.Seats[i].Hero == id;
            card.Button.interactable = !taken;
            card.Face.color = mine ? Ui.Sun : taken ? Ui.Night2 : Profile.Of(id).Tint;
            card.Picture.color = taken ? Ui.Fade(Color.white, 0.35f) : Color.white;
            Set(card.Label, mine ? "Choisi" : taken ? "Pris" : Config.Hero(id).Name);
        }

        /// <summary>Équipe d'une place, toujours la même hors des affrontements.</summary>
        private static int Side(RoomInfo info, int seat) => info.Rules.Versus ? seat / info.Rules.SideSize : 0;

        private void Swap()
        {
            sounds.Click();
            online.Switch();
        }

        private void Layout(bool inside)
        {
            Rect safe = Ui.Safe;
            float unit = root.rect.height / Mathf.Max(1, Ui.Display.y);
            float top = Mathf.Max(SafeTop, (Ui.Display.y - safe.yMax) * unit + 6), bottom = Mathf.Max(SafeBottom, safe.yMin * unit + 8);
            float left = Mathf.Max(Margin, safe.xMin * unit + 8);
            Ui.Place(back, 0, 1, left, -top, 48, 48);
            Ui.Place(title.rectTransform, 0, 1, left + 62, -top, 260, 48);
            bool wide = root.rect.width > root.rect.height;
            float width = wide ? (root.rect.width - left * 2 - Gap * 2) / 2 : Mathf.Min(Column, root.rect.width - left * 2);
            float shift = wide ? (width + Gap * 2) / 2 : 0;
            if (inside) LayoutRoom(wide, width, shift, top + Head, bottom);
            else LayoutDoor(wide, width, shift, top + Head, bottom);
        }

        private void LayoutDoor(bool wide, float width, float shift, float top, float bottom)
        {
            float y = -top - (wide ? 8 : 40), right = wide ? shift : 0;
            Ui.Place(intro.rectTransform, 0.5f, 1, -shift, y, width, 56);
            Ui.Place(create, 0.5f, 1, -shift, y - 66, width, 66);
            bool lost = resume.gameObject.activeSelf;
            Ui.Place(resume, 0.5f, 1, -shift, y - 66 - 66 - Gap, width, 58);
            float second = wide ? y : y - (lost ? 238 : 170);
            Ui.Place(or.rectTransform, 0.5f, 1, right, second, width, Line);
            Ui.Place((RectTransform)codeField.transform, 0.5f, 1, right, second - Line - Gap, width, Field);
            Ui.Place(join, 0.5f, 1, right, second - Line - Field - Gap * 2, width, 62);
            Ui.Place((RectTransform)address.transform, 0.5f, 0, wide ? -shift : 0, bottom, width, Field);
            Ui.Place(status.rectTransform, 0.5f, 0, right, wide ? bottom : bottom + Field + Gap, width, 48);
        }

        private void LayoutRoom(bool wide, float width, float shift, float top, float bottom)
        {
            float y = -top, right = wide ? shift : 0;
            Ui.Place(code.rectTransform, 0.5f, 1, -shift - 50, y, width - 100, 48);
            Ui.Place(copy, 0.5f, 1, -shift + width / 2 - 50, y, 100, 46);
            Ui.Place(share.rectTransform, 0.5f, 1, -shift, y - 48, width, Line);
            float seat = (width - Gap * 2) / 3;
            RoomInfo info = online.Room;
            int open = info.Open, columns = Mathf.Min(3, open), rows = (open + columns - 1) / columns;
            float tall = rows > 1 ? DuoSeat : SeatHeight;
            for (int i = 0; i < open; i++)
                Ui.Place(seats[i].Box, 0.5f, 1, -shift + (i % columns - (columns - 1) / 2f) * (seat + Gap), y - 80 - i / columns * (tall + Gap), seat, tall);
            float next = wide ? y : y - 80 - rows * (tall + Gap) - 12, half = (width - Gap) / 2, hero = (width - Gap * (PerRow - 1)) / PerRow;
            for (int i = 0; i < heroes.Length; i++) Ui.Place(heroes[i].Box, 0.5f, 1, right + (i % PerRow - (PerRow - 1) / 2f) * (hero + Gap), next - i / PerRow * (HeroHeight + Gap), hero, HeroHeight);
            next -= (heroes.Length - 1) / PerRow * (HeroHeight + Gap);
            Ui.Place(arena, 0.5f, 1, right - (half + Gap) / 2, next - HeroHeight - 14, half, Field);
            Ui.Place(mode, 0.5f, 1, right + (half + Gap) / 2, next - HeroHeight - 14, half, Field);
            Ui.Place(swap, 0.5f, 1, right, next - HeroHeight - 14 - Field - Gap, width, 46);
            Ui.Place(ready, 0.5f, 0, right, bottom, width, wide ? 60 : 72);
            Ui.Place(status.rectTransform, 0.5f, 0, wide ? -shift : 0, wide ? bottom : bottom + 78, width, 44);
        }

        private void Create()
        {
            sounds.Click();
            if (Reach(out string url)) online.Create(url);
        }

        private void Join()
        {
            sounds.Click();
            if (codeField.text.Length < Limits.CodeLength) { notice = "Le code fait cinq lettres."; return; }
            if (Reach(out string url)) online.Join(url, codeField.text);
        }

        /// <summary>Un nom de domaine passe en « wss:// » ; une adresse du réseau local en « ws:// », port 8080 par défaut.</summary>
        internal static string Complete(string typed)
        {
            if (typed.IndexOf("://", StringComparison.Ordinal) >= 0) return typed;
            int colon = typed.IndexOf(':');
            string host = colon < 0 ? typed : typed.Substring(0, colon);
            bool local = host == "localhost" || System.Net.IPAddress.TryParse(host, out _) || host.IndexOf('.') < 0;
            return local ? "ws://" + typed + (colon < 0 ? ":" + Port : "") : "wss://" + typed;
        }

        private static long Clock => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        /// <summary>Vrai si une place d'une partie quittée sans le vouloir peut encore être reprise.</summary>
        private static bool HasTicket =>
            PlayerPrefs.GetString(TicketKey, "").Length > 0 && Clock - (long.TryParse(PlayerPrefs.GetString(TicketTimeKey, ""), out long at) ? at : 0) < TicketSeconds;

        /// <summary>Garde la place tant qu'elle vaut quelque chose ; l'oublie après un départ voulu ou un refus.</summary>
        private void KeepTicket()
        {
            if (online.State == LinkState.Lost && (online.Refusal == Refusal.SeatLost || online.Refusal == Refusal.UnknownCode)) Forget();
            string ticket = Inside ? online.Ticket : null;
            if (ticket == null || ticket == kept) return;
            kept = ticket;
            PlayerPrefs.SetString(TicketKey, ticket);
            Stamp();
        }

        /// <summary>Date la place gardée ; à appeler quand le jeu passe en arrière-plan.</summary>
        public void Stamp()
        {
            if (!Inside) return;
            PlayerPrefs.SetString(TicketTimeKey, Clock.ToString());
            PlayerPrefs.Save();
        }

        public void Forget()
        {
            if (kept == null && !PlayerPrefs.HasKey(TicketKey)) return;
            kept = null;
            PlayerPrefs.DeleteKey(TicketKey);
            PlayerPrefs.DeleteKey(TicketTimeKey);
            PlayerPrefs.Save();
        }

        private void Return()
        {
            sounds.Click();
            if (!Reach(out string url)) return;
            returning = online.Return(url, PlayerPrefs.GetString(TicketKey, ""));
            if (!returning) Forget();
        }

        private bool Reach(out string url)
        {
            string typed = address.text.Trim();
            url = typed;
            if (typed.Length == 0) { notice = "Indique d’abord l’adresse du serveur, en bas."; return false; }
            PlayerPrefs.SetString(AddressKey, typed);
            url = Complete(typed);
            notice = "";
            return true;
        }

        private void PickOwn(HeroId id) => online.Pick(id, progress.Worn(id), progress.Skin(id));

        private void Take(HeroId id)
        {
            sounds.Click();
            PickOwn(id);
        }

        private void Change(int arenaStep, int modeStep)
        {
            sounds.Click();
            RoomInfo info = online.Room;
            if (info == null) return;
            int after = info.Level + 1;
            if (info.Level > 0 && modeStep > 0) online.Setup(info.Arena, ModeId.Hunt);
            else if (info.Level > 0) online.Setup(after <= Levels.Count && progress.Reachable(after) ? after : 1);
            else if ((int)info.Mode + modeStep >= Rules.ModeCount) online.Setup(progress.Next);
            else online.Setup((ArenaId)(((int)info.Arena + arenaStep) % Rules.ArenaCount), (ModeId)(((int)info.Mode + modeStep) % Rules.ModeCount));
        }

        private void ToggleReady()
        {
            sounds.Click();
            RoomInfo info = online.Room;
            if (info != null) online.Ready(!info.Seats[info.Seat].Ready);
        }

        private void Copy()
        {
            sounds.Click();
            if (online.Room != null) GUIUtility.systemCopyBuffer = online.Room.Code;
            notice = "Code copié.";
        }

        private static char Letter(char typed)
        {
            char upper = char.ToUpperInvariant(typed);
            return Limits.CodeAlphabet.IndexOf(upper) >= 0 ? upper : '\0';
        }

        private static void Set(Text text, string value)
        {
            if (text.text != value) text.text = value;
        }

        private static void Fit(Text text)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 11;
            text.resizeTextMaxSize = 15;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private static void Wrap(Text text) => text.horizontalOverflow = HorizontalWrapMode.Wrap;

        private static RectTransform Box(Button button) => (RectTransform)button.transform;

        private InputField MakeField(string name, string hint, Font font, int size, int length)
        {
            ShapeGraphic face = Ui.Panel(door, name, Ui.Light, Ui.PlaqueCut);
            face.raycastTarget = true;
            Text text = Ui.Label(face.transform, font, size, Ui.Night), ghost = Ui.Label(face.transform, font, size, Ui.Fade(Ui.Night, 0.62f), TextAnchor.MiddleCenter, hint);
            Ui.Stretch(text.rectTransform, 8);
            Ui.Stretch(ghost.rectTransform, 8);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            var field = face.gameObject.AddComponent<InputField>();
            field.targetGraphic = face;
            field.textComponent = text;
            field.placeholder = ghost;
            field.characterLimit = length;
            field.transition = Selectable.Transition.None;
            field.customCaretColor = true;
            field.caretColor = Ui.Night;
            field.selectionColor = Ui.Fade(Ui.Sun, 0.7f);
            return field;
        }

        private SeatCard MakeSeat(int index)
        {
            ShapeGraphic face = Ui.Panel(room, "Place " + (index + 1), Ui.Night2, Ui.PauseCut);
            var card = new SeatCard { Box = face.rectTransform, Face = face, Picture = Portrait(face.transform) };
            ((RectTransform)card.Picture.transform).offsetMin = new Vector2(4, 44);
            ShapeGraphic strip = Ui.Panel(face.transform, "Bandeau", Ui.Night);
            strip.rectTransform.anchorMin = Vector2.zero;
            strip.rectTransform.anchorMax = new Vector2(1, 0);
            strip.rectTransform.offsetMin = new Vector2(7, 5);
            strip.rectTransform.offsetMax = new Vector2(-7, 46);
            card.Name = Ui.Label(strip.transform, Ui.Title, 15, Ui.Light);
            Ui.Place(card.Name.rectTransform, 0.5f, 1, 0, -2, 100, 20);
            card.State = Ui.Label(strip.transform, Ui.Strong, 13, Ui.Light);
            Ui.Place(card.State.rectTransform, 0.5f, 0, 0, 2, 100, 17);
            card.Team = Ui.Panel(face.transform, "Équipe", Ours);
            card.Team.rectTransform.anchorMin = new Vector2(0, 1);
            card.Team.rectTransform.anchorMax = Vector2.one;
            card.Team.rectTransform.offsetMin = new Vector2(6, -TeamStrip - 3);
            card.Team.rectTransform.offsetMax = new Vector2(-6, -3);
            ShapeGraphic tick = Ui.Disc(face.transform, "Prêt", Ui.Acid, 28);
            Ui.Place(tick.rectTransform, 1, 1, -6, -8, 28, 28);
            Ui.Place(IconGraphic.Create(tick.transform, "check", 18, Ui.Night).rectTransform, 0.5f, 0.5f, 0, 0, 18, 18);
            card.Tick = tick.gameObject;
            return card;
        }

        private HeroCard MakeHero(HeroId id)
        {
            ShapeGraphic face = Ui.Panel(room, "Prendre " + Config.Hero(id).Name, Profile.Of(id).Tint, Ui.PauseCut);
            var card = new HeroCard { Box = face.rectTransform, Face = face, Button = Ui.Clickable(face, () => Take(id)), Picture = Portrait(face.transform) };
            ((RectTransform)card.Picture.transform).offsetMin = new Vector2(4, 24);
            card.Picture.Set(pictures[(int)id], Ui.PauseCut);
            card.Label = Ui.Label(face.transform, Ui.Strong, 14, Ui.Night);
            Ui.Place(card.Label.rectTransform, 0.5f, 0, 0, 4, 90, 20);
            Ui.Ring(card.Button, Ui.PauseCut);
            return card;
        }

        private static PictureGraphic Portrait(Transform parent)
        {
            var picture = Ui.Node("Portrait", parent).gameObject.AddComponent<PictureGraphic>();
            picture.raycastTarget = false;
            Ui.Stretch(picture.rectTransform, 4);
            return picture;
        }
    }
}
