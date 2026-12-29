using System;
using Coop.Game;
using Coop.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Coop.Tests
{
    public sealed class LessonTests
    {
        const double Longest = 90;
        const string Save = "coop.progress";

        [SetUp]
        public void Isolate() => Progress.Volatile = true;

        [TearDown]
        public void Release() => Progress.Volatile = false;

        [Test]
        public void EveryChampionFinishesTheLessonByFollowingIt()
        {
            foreach (HeroId id in Enum.GetValues(typeof(HeroId)))
            {
                var hunt = new Hunt(new[] { id }, 0, 7, rules: Rules.Training);
                while (!hunt.Over && hunt.Time < Longest) hunt.Step(Config.Step, hunt.Lesson.Follow());
                Assert.AreEqual(Sim.Stage.Won, hunt.Stage, id.ToString());
            }
        }

        [Test]
        public void LessonWaitsForAnIdlePlayer()
        {
            var hunt = new Hunt(new[] { HeroId.Roz }, 0, 7, rules: Rules.Training);
            for (int i = 0; i < Longest / Config.Step; i++) hunt.Step(Config.Step, new Orders());
            Assert.AreEqual(LessonStep.Walk, hunt.Lesson.Step);
            Assert.IsFalse(hunt.Over);
        }

        [Test]
        public void GiftIsPaidOnce()
        {
            var progress = new Progress();
            int before = progress.Stock.Nuts;
            int gift = progress.FinishLesson();
            Assert.Greater(gift, 0);
            Assert.AreEqual(0, progress.FinishLesson());
            Assert.AreEqual(before + gift, progress.Stock.Nuts);
            Assert.IsFalse(progress.Newcomer);
        }

        [Test]
        public void SkippedLessonStillPaysWhenFinishedLater()
        {
            var progress = new Progress();
            progress.SeeLesson();
            Assert.IsFalse(progress.Newcomer);
            Assert.Greater(progress.FinishLesson(), 0);
        }

        [TestCase(0, true)]
        [TestCase(3, false)]
        public void OnlyPlayersWithoutAnyHuntAreNewcomers(int hunts, bool newcomer)
        {
            string kept = PlayerPrefs.GetString(Save, null);
            bool had = PlayerPrefs.HasKey(Save);
            Progress.Volatile = false;
            try
            {
                PlayerPrefs.SetString(Save, "{\"stats\":{\"hunts\":" + hunts + "}}");
                Assert.AreEqual(newcomer, new Progress().Newcomer);
            }
            finally
            {
                if (had) PlayerPrefs.SetString(Save, kept);
                else PlayerPrefs.DeleteKey(Save);
            }
        }
    }
}
