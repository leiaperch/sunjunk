using System;
using Coop.Sim;
using Coop.UI;
using UnityEngine;

namespace Coop.Game
{
    /// <summary>Parcours hors chasse : l'accueil et les pages qui en partent.</summary>
    public sealed class Menu
    {
        public enum Page { Home, Roster, Sheet, Events, Camp, Shop, Awards, Classes, Journey }

        private static readonly HeroId[] Alone = new HeroId[0];

        private readonly HomeScreen home;
        private readonly RosterScreen roster;
        private readonly SheetScreen sheet;
        private readonly EventsScreen events;
        private readonly JourneyScreen journey;
        private readonly CampScreen camp;
        private readonly ShopScreen shop;
        private readonly TrophyScreen awards;
        private readonly ClassesScreen classes;
        private readonly Progress progress;
        private readonly Dialogs dialogs;
        private readonly Sounds sounds;
        private readonly Action onPlay, onDaily, onLesson, onOnline;
        private readonly HeroId[] allies = new HeroId[Hunt.TeamSize - 1];
        private Showcase showcase;
        private HeroId seen, fitted;
        private int slot = -1;
        private Page sheetFrom;

        public Page Current { get; private set; }

        public Menu(Transform canvas, Library look, Progress progress, Dialogs dialogs, Sounds sounds, Action onPlay, Action onDaily, Action onLesson, Action onOnline = null)
        {
            this.progress = progress;
            this.dialogs = dialogs;
            this.sounds = sounds;
            this.onPlay = onPlay;
            this.onDaily = onDaily;
            this.onLesson = onLesson;
            this.onOnline = onOnline;
            Action back = () => Back();
            Action online = onOnline == null ? (Action)null : Join;
            home = new HomeScreen(canvas, progress, Play, Go, online, () => See(progress.Team(0)), Browse, ShowSettings);
            roster = new RosterScreen(canvas, look, progress, Pick, () => Back());
            sheet = new SheetScreen(canvas, () => { sounds.Click(); showcase.ShowSuper(); }, Turn, Choose, () => Back());
            events = new EventsScreen(canvas, progress, sounds.Click, Play, PlayDaily, () => Go(Page.Journey), back);
            journey = new JourneyScreen(canvas, progress, sounds.Click, Play, back);
            camp = new CampScreen(canvas, progress, sounds.Click, Turn, back);
            shop = new ShopScreen(canvas, progress, sounds.Click, (id, skin) => showcase.Try(id, skin), Turn, back);
            awards = new TrophyScreen(canvas, progress, sounds.Click, back);
            classes = new ClassesScreen(canvas, look, progress, See, back);
            Hide();
        }

        /// <summary>Ouvre l'accueil sur un plateau neuf.</summary>
        public void Open(Showcase stage)
        {
            showcase = stage;
            showcase.Heard = sounds.Super;
            GoHome();
        }

        public void Hide()
        {
            Reveal(null);
            showcase = null;
        }

        /// <summary>Revient d'une page. Faux si l'accueil est déjà affiché.</summary>
        public bool Back()
        {
            if (dialogs.Open) { sounds.Click(); dialogs.Hide(); return true; }
            if (Current == Page.Home) return false;
            sounds.Click();
            if (Current == Page.Sheet && sheetFrom == Page.Roster) Browse(-1);
            else if (Current == Page.Sheet && sheetFrom == Page.Classes) Visit(Page.Classes);
            else if (Current == Page.Journey) Visit(Page.Events);
            else GoHome();
            return true;
        }

        /// <summary>Ouvre une page depuis l'accueil.</summary>
        public void Go(Page page)
        {
            if (page == Page.Home) { sounds.Click(); GoHome(); }
            else if (page == Page.Roster) Browse(-1);
            else if (page == Page.Sheet) See(progress.Team(0));
            else
            {
                sounds.Click();
                fitted = progress.Team(0);
                Visit(page);
            }
        }

        public void Tick(float dt)
        {
            switch (Current)
            {
                case Page.Home:
                    showcase.Tick(dt, home.Shift);
                    home.Tick(dt, showcase);
                    break;
                case Page.Sheet:
                    sheet.Layout();
                    showcase.Tick(dt, sheet.Shift);
                    break;
                case Page.Camp:
                    camp.Tick();
                    showcase.Tick(dt, camp.Shift);
                    break;
                case Page.Shop:
                    shop.Tick();
                    showcase.Tick(dt, shop.Shift);
                    break;
                case Page.Events:
                    events.Tick();
                    break;
                case Page.Journey:
                    journey.Tick();
                    break;
                case Page.Awards:
                    awards.Tick();
                    break;
                case Page.Classes:
                    classes.Tick();
                    break;
                default:
                    roster.Layout();
                    break;
            }
        }

        /// <summary>Ouvre la grille.</summary>
        /// <param name="place">Place d'allié à remplir, ou -1.</param>
        public void Browse(int place)
        {
            sounds.Click();
            slot = place;
            roster.Refresh(place);
            Turn(Page.Roster);
            roster.Focus();
        }

        public void See(HeroId id)
        {
            sounds.Click();
            if (Current != Page.Sheet) sheetFrom = Current;
            seen = id;
            sheet.Show(id, progress.SlotOf(id) == 0);
            showcase.Pick(id, Alone);
            Turn(Page.Sheet);
            sheet.Focus();
        }


        public void ShowSettings()
        {
            sounds.Click();
            dialogs.ShowSettings(() => { sounds.Click(); dialogs.Hide(); }, () => { sounds.Click(); onLesson(); });
        }

        private void GoHome()
        {
            slot = -1;
            Undress();
            for (int i = 0; i < allies.Length; i++) allies[i] = progress.Team(i + 1);
            showcase.Pick(progress.Team(0), allies);
            home.Refresh();
            Turn(Page.Home);
            home.Focus();
        }

        private void Play()
        {
            sounds.Click();
            onPlay();
        }

        private void Pick(HeroId id)
        {
            if (slot <= 0) { See(id); return; }
            sounds.Click();
            progress.Put(slot, id);
            GoHome();
        }

        private void Turn(int way)
        {
            if (Current == Page.Sheet)
            {
                See(Next(seen, way));
                return;
            }
            sounds.Click();
            Undress();
            fitted = Next(fitted, way);
            Fit(Current);
        }

        private static HeroId Next(HeroId id, int way) => (HeroId)(((int)id + way + Profile.Count) % Profile.Count);

        private void Visit(Page page)
        {
            switch (page)
            {
                case Page.Journey:
                    journey.Show();
                    Turn(page);
                    journey.Focus();
                    break;
                case Page.Events:
                    events.Show();
                    Turn(page);
                    events.Focus();
                    break;
                case Page.Awards:
                    awards.Show();
                    Turn(page);
                    awards.Focus();
                    break;
                case Page.Classes:
                    classes.Show();
                    Turn(page);
                    classes.Focus();
                    break;
                default:
                    Turn(page);
                    Fit(page);
                    if (page == Page.Camp) camp.Focus();
                    else shop.Focus();
                    break;
            }
        }

        /// <summary>Met le champion seul sur le plateau du Camp ou de la Boutique.</summary>
        private void Fit(Page page)
        {
            showcase.Pick(fitted, Alone);
            if (page == Page.Camp) camp.Show(fitted);
            else shop.Show(fitted);
        }

        /// <summary>Rend au champion essayé en Boutique la tenue réellement portée.</summary>
        private void Undress()
        {
            if (Current == Page.Shop && showcase != null) showcase.Try(fitted, progress.Skin(fitted));
        }

        private void PlayDaily()
        {
            sounds.Click();
            onDaily();
        }

        private void Join()
        {
            sounds.Click();
            onOnline();
        }

        private void Choose()
        {
            sounds.Click();
            progress.Put(0, seen);
            GoHome();
        }

        private void Turn(Page page)
        {
            if (page != Page.Shop) Undress();
            Current = page;
            Reveal(page);
        }

        private void Reveal(Page? page)
        {
            home.Visible = page == Page.Home;
            roster.Visible = page == Page.Roster;
            sheet.Visible = page == Page.Sheet;
            events.Visible = page == Page.Events;
            journey.Visible = page == Page.Journey;
            camp.Visible = page == Page.Camp;
            shop.Visible = page == Page.Shop;
            awards.Visible = page == Page.Awards;
            classes.Visible = page == Page.Classes;
        }
    }
}
