using System;
using System.Collections.Generic;
using Coop.Sim;

namespace Coop.Tests;

/// <summary>La partie guidée se finit avec chaque champion, dans une durée courte et sans chute.</summary>
static class LessonTests
{
    private const double Tick = 1.0 / 60, Longest = 100, Idle = 20;

    public static void Run()
    {
        foreach (HeroId id in Enum.GetValues<HeroId>()) Finish(id);
        Wait();
    }

    private static Hunt Start(HeroId id) => new Hunt(new[] { id }, 0, 7, rules: Rules.Training);

    private static void Finish(HeroId id)
    {
        Hunt hunt = Start(id);
        var reached = new List<string>();
        LessonStep step = hunt.Lesson.Step;
        double low = 1;
        while (!hunt.Over && hunt.Time < Longest)
        {
            hunt.Step(Tick, hunt.Lesson.Follow());
            hunt.Events.Clear();
            low = Math.Min(low, hunt.Player.Hp / hunt.Player.MaxHp);
            if (hunt.Lesson.Step == step) continue;
            step = hunt.Lesson.Step;
            reached.Add($"{step} {hunt.Time:0}");
        }
        Console.WriteLine($"  {id} : {string.Join(", ", reached)}, fin {hunt.Time:0} s, vie au plus bas {low:0%}");
        Check.That(hunt.Stage == Stage.Won, $"{id} finit la partie guidée");
        Check.That(hunt.Log.Downs == 0, $"{id} ne tombe jamais");
    }

    private static void Wait()
    {
        Hunt hunt = Start(HeroId.Lido);
        while (hunt.Time < Idle) hunt.Step(Tick, new Orders());
        Check.That(hunt.Lesson.Step == LessonStep.Walk && hunt.Player.Up, "la consigne attend le joueur");
    }
}
