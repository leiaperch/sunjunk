using System;
using Coop.Sim;
using UnityEngine;
using UnityEngine.UI;
using EventType = Coop.Sim.EventType;

namespace Coop.UI
{
    /// <summary>Haut de l'écran des missions, des géants et des affrontements. La chasse au lézard et la Ruée ont les leurs dans Hud.</summary>
    internal sealed class ModeHud
    {
        private struct Gauge
        {
            public ShapeGraphic Back, Color;
            public RectTransform Fill;
        }

        private const float BarHeight = 20, SideWidth = 0.46f, StripPad = 8;
        private static readonly Color Ours = Ui.Hex(0x29a9ff), Theirs = Ui.Hex(0xff3b5c);

        private readonly RectTransform root;
        private readonly Text title, detail;
        private readonly ShapeGraphic strip;
        private readonly Gauge main, left, right;
        private Hunt hunt;
        private int shown = int.MinValue;

        public ModeHud(Transform safe)
        {
            root = Ui.Node("Mission", safe);
            main = Make(Ui.Acid);
            left = Make(Ours);
            right = Make(Theirs);
            strip = Ui.Panel(root, "Consigne", Ui.Night, Ui.PlaqueCut);
            title = Ui.Label(root, Ui.Title, 17, Ui.Light, TextAnchor.UpperLeft);
            detail = Ui.Label(root, Ui.Strong, 14, Ui.Sun, TextAnchor.UpperLeft);
            Ui.Contour(title, Ui.Night, 1.8f);
        }

        public void Load(Hunt next)
        {
            hunt = next;
            shown = int.MinValue;
            bool versus = hunt.Versus != null, any = versus || hunt.Quest != null;
            root.gameObject.SetActive(any);
            if (!any) return;
            main.Back.gameObject.SetActive(!versus);
            left.Back.gameObject.SetActive(versus);
            right.Back.gameObject.SetActive(versus);
            title.alignment = versus ? TextAnchor.UpperCenter : TextAnchor.UpperLeft;
            detail.alignment = versus ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        }

        public void Layout(float width)
        {
            Ui.Place(root, 0.5f, 1, 0, -12, width, 64);
            Ui.Place(main.Back.rectTransform, 0, 1, 0, 0, width, BarHeight);
            Ui.Place(left.Back.rectTransform, 0, 1, 0, 0, width * SideWidth, BarHeight);
            Ui.Place(right.Back.rectTransform, 1, 1, 0, 0, width * SideWidth, BarHeight);
            Ui.Place(title.rectTransform, 0, 1, 0, -23, width, 22);
            Ui.Place(detail.rectTransform, 0, 1, hunt != null && hunt.Versus == null ? StripPad : 0, -45, width, 22);
            Fit();
        }

        public void Tick()
        {
            if (hunt.Versus != null) TickVersus(hunt.Versus);
            else if (hunt.Quest != null) TickQuest(hunt.Quest);
        }

        private void Tell(string text)
        {
            if (detail.text == text) return;
            detail.text = text;
            Fit();
        }

        private void Fit()
        {
            strip.gameObject.SetActive(detail.text.Length > 0);
            float side = hunt != null && hunt.Versus != null ? 0.5f : 0;
            Ui.Place(strip.rectTransform, side, 1, 0, -45, detail.preferredWidth + StripPad * 2, 22);
        }

        private static string Name(ModeId mode) => mode switch
        {
            ModeId.Crab => "Crabe-tram",
            ModeId.Ostrich => "Autruche",
            ModeId.Cat => "Matelas",
            ModeId.Octopus => "Pieuvre",
            ModeId.Mole => "Taupe",
            ModeId.Nests => "Les nids",
            _ => "Chenille",
        };

        private void TickNests(Quest quest)
        {
            Set(main, 1 - (float)quest.Progress);
            main.Color.color = Ui.Acid;
            if (quest.Count == shown) return;
            shown = quest.Count;
            title.text = Name(quest.Mode);
            Tell("Nids cassés : " + quest.Count + " / " + quest.Nests.Count);
        }

        private void TickDuo(Quest quest)
        {
            Set(main, 1 - (float)quest.Progress);
            int left = 0;
            foreach (Boss boss in quest.Bosses)
                if (boss.Hp > 0) left++;
            main.Color.color = left > 1 ? Ui.Sun : Ui.Danger;
            if (left == shown) return;
            shown = left;
            title.text = Name(hunt.Rules.Mode) + " + " + Name(hunt.Rules.Guest.Value);
            Tell(left > 1 ? "Un à la fois !" : "Plus qu’un !");
        }

        private void TickQuest(Quest quest)
        {
            if (quest.Mode == ModeId.Nests) { TickNests(quest); return; }
            if (hunt.Rules.Guest != null) { TickDuo(quest); return; }
            if (quest.Boss != null)
            {
                Set(main, (float)quest.Boss.Life);
                if (Same(quest.Boss.Rage)) return;
                main.Color.color = quest.Boss.Rage == 0 ? Ui.Acid : quest.Boss.Rage == 1 ? Ui.Sun : Ui.Danger;
                title.text = Name(quest.Mode);
                Tell(quest.Boss.Rage == 0 ? "" : quest.Boss.Rage == 1 ? "Ça l’énerve" : "Hors de lui !");
                return;
            }
            float life = (float)(quest.Hp / quest.MaxHp);
            Set(main, life);
            main.Color.color = life < 0.35f ? Ui.Danger : life < Levels.SoundCore ? Ui.Sun : Ui.Acid;
            int percent = Mathf.FloorToInt((float)quest.Progress * 100);
            Same(quest.Mode == ModeId.Harvest ? quest.Count : quest.Mode == ModeId.Convoy ? percent : quest.Moving ? 1 : 0);
        }

        private bool Same(int value)
        {
            if (value == shown) return true;
            shown = value;
            if (hunt.Quest == null || hunt.Quest.Boss != null) return false;
            Quest quest = hunt.Quest;
            title.text = quest.Mode == ModeId.Convoy ? "Le tacot" : quest.Mode == ModeId.Harvest ? "La machine" : "La borne";
            Tell(quest.Mode == ModeId.Convoy ? "Trajet : " + value + " %"
                : quest.Mode == ModeId.Harvest ? "Batteries : " + value + " / " + Quest.CellsNeeded
                : value == 1 ? "Tenez jusqu’à zéro" : "À l’ombre, le temps s’arrête");
            return false;
        }

        private void TickVersus(Versus versus)
        {
            int mine = hunt.Player == null ? 0 : hunt.Player.Side, other = 1 - mine;
            if (versus.Duel)
            {
                Set(left, versus.Rounds[mine] / (float)Versus.RoundsToWin);
                Set(right, versus.Rounds[other] / (float)Versus.RoundsToWin);
                int state = versus.Beat == Beat.Ready ? 10 + (int)Math.Ceiling(versus.Countdown) : versus.Scorching ? 1 : 0;
                if (state + versus.Round * 100 == shown) return;
                shown = state + versus.Round * 100;
                title.text = "Manche " + versus.Round;
                Tell(state >= 10 ? "Dans " + (state - 10) : state == 1 ? "Le soleil brûle, trouve de l’ombre !" : "");
                return;
            }
            Set(left, (float)versus.Charge[mine]);
            Set(right, (float)versus.Charge[other]);
            int a = Percent(versus.Charge[mine]), b = Percent(versus.Charge[other]);
            int holder = versus.Hold == Hold.Shaded ? 3 : versus.Hold == Hold.Contested ? 4 : versus.Hold == Hold.Nobody ? 0 : (versus.Hold == Hold.Left ? 0 : 1) == mine ? 1 : 2;
            int key = (a * 101 + b) * 5 + holder;
            if (key == shown) return;
            shown = key;
            title.text = a + " %  contre  " + b + " %";
            Tell(holder == 0 ? "La machine est libre" : holder == 1 ? "Vous la chargez" : holder == 2 ? "Ils la chargent !" : holder == 3 ? "À l’ombre, elle ne charge plus" : "Machine disputée");
        }

        private static int Percent(double share) => Mathf.Clamp(Mathf.FloorToInt((float)share * 100), 0, 100);

        /// <summary>Annonce propre au mode, ou null.</summary>
        public string Say(in SimEvent e)
        {
            int mine = hunt.Player == null ? 0 : hunt.Player.Side;
            switch (e.Type)
            {
                case EventType.Round: return e.Flag ? "À l’attaque !" : "Manche " + e.Index;
                case EventType.Point: return e.Index < 0 ? "Égalité !" : e.Index == mine ? "Manche gagnée !" : "Manche perdue";
                case EventType.Deliver: return hunt.Rules.Mode == ModeId.Nests ? "Nid cassé !" : "Batterie livrée !";
                case EventType.Stage when e.Stage == Stage.Won || e.Stage == Stage.Lost: return Ending();
                default: return null;
            }
        }

        private string Ending()
        {
            if (hunt.Versus != null) return hunt.WonBy(hunt.Player ?? hunt.Heroes[0]) ? "Victoire !" : "Défaite";
            if (hunt.Stage == Stage.Lost || hunt.Quest == null) return null;
            if (hunt.Rules.Guest != null) return "Les deux à terre !";
            switch (hunt.Quest.Mode)
            {
                case ModeId.Nests: return "Plus un seul nid !";
                case ModeId.Convoy: return "Le tacot est passé !";
                case ModeId.Harvest: return "Machine rechargée !";
                case ModeId.Guard: return "La borne a tenu !";
                default: return Name(hunt.Quest.Mode) + " à terre !";
            }
        }

        private Gauge Make(Color tone)
        {
            var gauge = new Gauge { Back = Ui.Panel(root, "Jauge", Ui.Night, Ui.LifeCut) };
            gauge.Color = Ui.Panel(Ui.Stretch(Ui.Node("Interieur", gauge.Back.transform), 4), "Reste", tone);
            gauge.Fill = Ui.Stretch(gauge.Color.rectTransform);
            return gauge;
        }

        private static void Set(in Gauge gauge, float share)
        {
            var max = new Vector2(Mathf.Clamp01(share), 1);
            if (gauge.Fill.anchorMax != max) gauge.Fill.anchorMax = max;
        }
    }
}
