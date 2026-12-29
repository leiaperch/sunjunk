using Coop.Sim;
using Coop.UI;

namespace Coop.Game
{
    /// <summary>Titre, récit et étoiles de l'écran de fin, selon le mode joué.</summary>
    internal static class Endings
    {
        public static EndCard Of(Hunt hunt, in Report report)
        {
            Hero me = hunt.Player ?? hunt.Heroes[0];
            bool won = hunt.WonBy(me);
            int level = hunt.Rules.Level;
            var card = new EndCard
            {
                Won = won,
                Loot = hunt.Haul(),
                Pieces = hunt.Versus == null,
                Stars = level > 0 ? report.Stars : -1,
                Daily = report.Daily,
                Trophies = report.Trophies.ConvertAll(t => t.Name).ToArray(),
                Title = Title(hunt, won),
                Text = Story(hunt, me, won, report.Record)
            };
            if (won && level > 0 && card.Stars < 3) card.Text += "\nPour la troisième étoile : " + Wording.Feat(level) + ".";
            if (report.Opened > 0 && Levels.At(report.Opened).Arena != hunt.Rules.Arena)
                card.Text += "\nNouvelle arène ouverte : " + Map.Of(Levels.At(report.Opened).Arena).Name + " !";
            return card;
        }

        private static string Title(Hunt hunt, bool won)
        {
            ModeId mode = hunt.Rules.Mode;
            switch (mode)
            {
                case ModeId.Swarm: return won ? "Ruée repoussée !" : "Débordés !";
                case ModeId.Duel:
                case ModeId.Sunfight: return won ? "Victoire !" : "Défaite";
                case ModeId.Convoy: return won ? "Bon voyage !" : "En panne !";
                case ModeId.Harvest: return won ? "Ça tourne !" : "Batteries à plat";
                case ModeId.Guard: return won ? "La borne a tenu !" : "Plus de courant";
                case ModeId.Nests: return won ? "Nettoyé !" : "Ça grouille encore";
                default: return won ? "Belle prise !" : hunt.Rules.Guest != null ? "Ils s’en tirent" : Feminine(mode) ? "Elle s’en tire" : "Il s’en tire";
            }
        }

        private static bool Feminine(ModeId mode) =>
            mode == ModeId.Ostrich || mode == ModeId.Caterpillar || mode == ModeId.Octopus || mode == ModeId.Mole;

        private static string Story(Hunt hunt, Hero me, bool won, bool record)
        {
            string time = Ui.Minutes((int)hunt.Time), best = record ? ", c’est ton record." : ".";
            Quest quest = hunt.Quest;
            bool down = AllDown(hunt, me.Side);
            switch (hunt.Rules.Mode)
            {
                case ModeId.Swarm: return Swarm(hunt, won, record);
                case ModeId.Duel:
                    return "Manches : " + hunt.Versus.Rounds[me.Side] + " à " + hunt.Versus.Rounds[1 - me.Side] + ".";
                case ModeId.Sunfight:
                    return "Machine chargée à " + Percent(hunt.Versus.Charge[me.Side]) + " % pour vous, " + Percent(hunt.Versus.Charge[1 - me.Side]) + " % pour eux.";
                case ModeId.Convoy:
                    return won ? "Le tacot est arrivé en " + time + best
                        : quest.Hp <= 0 ? "Le tacot a cédé à " + Percent(quest.Progress) + " % du trajet."
                        : down ? "Toute la bande est à terre." : "Le tacot n’est pas arrivé à temps.";
                case ModeId.Harvest:
                    return won ? "Toutes les batteries sont livrées en " + time + best
                        : (down ? "Toute la bande est à terre. " : "") + "Batteries livrées : " + quest.Count + " sur " + Quest.CellsNeeded + ".";
                case ModeId.Guard:
                    return won ? "Elle est encore debout, avec " + Percent(quest.Hp / quest.MaxHp) + " % de sa vie."
                        : quest.Hp <= 0 ? "La borne a tenu " + time + "." : "Toute la bande est à terre.";
                case ModeId.Nests:
                    return won ? "Tous les nids sont cassés en " + time + best
                        : (down ? "Toute la bande est à terre. " : "") + "Nids cassés : " + quest.Count + " sur " + quest.Nests.Count + ".";
                default:
                    if (won) return "Plié en " + time + best;
                    if (hunt.Rules.Guest != null && !down) return "Le temps est écoulé et ils sont repartis.";
                    return down ? "Toute la bande est à terre." : "Le temps est écoulé et " + (Feminine(hunt.Rules.Mode) ? "elle est repartie." : "il est reparti.");
            }
        }

        private static string Swarm(Hunt hunt, bool won, bool record)
        {
            if (won) return hunt.Rules.Waves + " vagues, et vous êtes encore debout.";
            int cleared = hunt.WavesCleared;
            if (cleared == 0) return "La première vague vous a eus.";
            return "Vous avez tenu " + (cleared == 1 ? "une vague" : cleared + " vagues") + (record ? ", c’est ton record." : ".");
        }

        private static bool AllDown(Hunt hunt, int side)
        {
            for (int i = 0; i < hunt.Heroes.Count; i++)
                if (hunt.Heroes[i].Side == side && hunt.Heroes[i].Up) return false;
            return true;
        }

        private static int Percent(double share) => (int)System.Math.Max(0, System.Math.Min(100, share * 100));
    }
}
