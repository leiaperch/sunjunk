using System;
using Coop.Net;
using Coop.Sim;

namespace Coop.Tests
{
    public static class CodecTests
    {
        private const double Pos = 1.0 / 500, Angle = 0.0002, Secs = 0.0101, Real = 0.01;
        private static int largest, states;
        private static long total;

        /// <summary>Une arène, ou toutes si le nom est vide.</summary>
        public static void Run(string only)
        {
            foreach (ArenaId arena in Enum.GetValues<ArenaId>())
            foreach (ModeId mode in Enum.GetValues<ModeId>())
                for (uint seed = 1; seed <= 2; seed++)
                    if (only == "" || only == arena.ToString()) Hunted(new Rules(arena, mode), seed);
            if (only == "" || only == nameof(ArenaId.Dunes))
                for (int level = 1; level <= Levels.Count; level += 5) Hunted(Levels.RulesOf(level), 4);
            Console.WriteLine($"état : {total / Math.Max(1, states)} octets en moyenne, {largest} au plus, {states} états relevés");
            Check.That(largest < 1280, "état de plus de 1,25 Kio : " + largest);
            Fuzz();
        }

        /// <summary>Une chasse de bots entière : chaque état relevé est écrit, relu, appliqué puis comparé.</summary>
        private static void Hunted(Rules rules, uint seed)
        {
            var team = new HeroId[rules.Seats];
            for (int i = 0; i < team.Length; i++) team[i] = (HeroId)((seed * 3 + i % rules.SideSize) % Config.HeroCount);
            var gear = new[] { (Gear)(seed % 3), Gear.Horned, Gear.Tailed };
            var a = new Hunt(team, -1, seed, gear: gear, rules: rules);
            var b = new Hunt(team, 0, 1, gear: gear, rules: rules);
            b.Critters.Clear();
            b.Quest?.Cells.Clear();
            var capture = new SnapshotCapture();
            var apply = new SnapshotApply(b);
            var sent = new SnapshotState();
            var got = new SnapshotState();
            var writer = new WireWriter();
            var reader = new WireReader();
            var inputs = new Orders[Limits.Seats];
            for (int step = 1; !a.Over && step < 40000; step++)
            {
                a.Step(Config.Step, inputs);
                foreach (SimEvent e in a.Events) Event(e, (uint)step);
                a.Events.Clear();
                if (step % Limits.StepsPerSnapshot != 0 && !a.Over) continue;
                capture.Capture(a, sent);
                writer.Reset();
                SnapshotCodec.WriteHeader(writer, (uint)step, 7, 2);
                SnapshotCodec.WriteBody(writer, sent);
                reader.Reset(writer.Buffer, writer.Length);
                reader.Byte();
                SnapshotCodec.Read(reader, got);
                apply.Apply(got);
                Same(a, b);
                largest = Math.Max(largest, writer.Length);
                total += writer.Length;
                states++;
            }
            Check.That(a.Over, $"partie non terminée {rules.Arena} {rules.Mode} {seed}");
        }

        private static void Event(in SimEvent e, uint step)
        {
            var w = new WireWriter(64);
            var r = new WireReader();
            Messages.WriteEvent(w, step, e);
            r.Reset(w.Buffer, w.Length);
            SimEvent x = Messages.ReadEvent(r, out uint at);
            Check.That(at == step && x.Type == e.Type && x.Index == e.Index && x.Flag == e.Flag && x.Hero == e.Hero &&
                x.Part == e.Part && x.Stage == e.Stage && x.Attack == e.Attack, "événement " + e.Type);
            Check.Near(x.X, e.X, Real, "événement X");
            Check.Near(x.Amount, e.Amount, Real, "événement montant");
        }

        private static void Same(Hunt a, Hunt b)
        {
            Check.That(a.Stage == b.Stage && a.Wave == b.Wave && a.ScrapFound == b.ScrapFound, "étape, vague, ferraille");
            Check.Near(b.Time, a.Time, Real, "temps");
            Loot x = a.Haul(), y = b.Haul();
            Check.That(x.Horns == y.Horns && x.Tail == y.Tail && x.Machine == y.Machine && x.Scrap == y.Scrap, "butin");
            for (int i = 0; i < a.Heroes.Count; i++) SameHero(a.Heroes[i], b.Heroes[i]);
            SameLizard(a.Lizard, b.Lizard);
            for (int i = 0; i < a.Doors.Length; i++)
            {
                Check.That(a.Doors[i] == null == (b.Doors[i] == null), "portière");
                if (a.Doors[i] != null && b.Doors[i] != null) Place(a.Doors[i], b.Doors[i], "portière");
            }
            SameScore(a.Versus, b.Versus);
            SameQuest(a, b, a.Quest, b.Quest);
            for (int i = 0; i < a.Flowers.Count; i++) Check.That(a.Flowers[i].State == b.Flowers[i].State, "fleur");
            for (int i = 0; i < a.Cacti.Count; i++) Check.That(a.Cacti[i].Used == b.Cacti[i].Used, "cactus");
            for (int i = 0; i < a.Barrels.Count; i++)
                Check.That(a.Barrels[i].Gone == b.Barrels[i].Gone && a.Barrels[i].Hits == b.Barrels[i].Hits, "bidon");
            Check.That(a.Solids.Count == b.Solids.Count, "obstacles");
            Check.That(a.Log.Bogs == b.Log.Bogs && a.Log.Booms == b.Log.Booms && a.Log.Crushed == b.Log.Crushed, "journal d'arène");
            Check.That(x.Nuts == y.Nuts, "écrous");
            for (int i = 0; i < Math.Min(a.Critters.Count, b.Critters.Count); i++)
                Check.That(a.Critters[i].Kind == b.Critters[i].Kind && a.Critters[i].MaxHp == b.Critters[i].MaxHp, "type de bête");
            Lists(a, b);
        }

        /// <summary>Vrai si l'arrondi des positions suffit à passer d'un côté à l'autre d'une ombre.</summary>
        private static bool OnShadeEdge(Hunt hunt, Vec p)
        {
            const double Slack = Pos * 2;
            bool shaded = hunt.ShadeAt(p) != null;
            for (int i = 0; i < 16; i++)
                if (hunt.ShadeAt(new Vec(p.X + Math.Cos(i * Math.PI / 8) * Slack, p.Z + Math.Sin(i * Math.PI / 8) * Slack)) != null != shaded) return true;
            return false;
        }

        private static void SameScore(Versus a, Versus b)
        {
            Check.That(a == null == (b == null), "affrontement");
            if (a == null || b == null) return;
            Check.That(a.Beat == b.Beat && a.Round == b.Round && a.Hold == b.Hold, "manche");
            Check.Near(b.T, a.T, Secs, "temps de manche");
            for (int i = 0; i < 2; i++)
            {
                Check.That(a.Rounds[i] == b.Rounds[i] && a.Downs[i] == b.Downs[i], "score");
                Check.Near(b.Charge[i], a.Charge[i], Real, "charge");
            }
        }

        private static void SameQuest(Hunt x, Hunt y, Quest a, Quest b)
        {
            Check.That(a == null == (b == null), "mission");
            if (a == null || b == null) return;
            Check.That(a.Count == b.Count && a.Moving == b.Moving && a.Cells.Count == b.Cells.Count, "mission compte");
            Check.Near(b.Hp, a.Hp, Real, "mission vie");
            Check.Near(b.Progress, a.Progress, Real, "mission avancée");
            if (a.Core != null) Place(a.Core, b.Core, "mission centre");
            for (int i = 0; i < Math.Min(a.Cells.Count, b.Cells.Count); i++)
            {
                Place(a.Cells[i], b.Cells[i], "batterie");
                Check.That(a.Cells[i].Holder?.Index == b.Cells[i].Holder?.Index && a.Cells[i].Done == b.Cells[i].Done &&
                    x.Critters.IndexOf(a.Cells[i].Thief) == y.Critters.IndexOf(b.Cells[i].Thief), "batterie tenue");
            }
            if (a.Boss == null) return;
            Check.That(x.Critters.Contains(a.Boss) == y.Critters.Contains(b.Boss), "monstre présent");
            // Un monstre retiré de l'arène n'est plus transmis.
            if (!x.Critters.Contains(a.Boss)) return;
            Check.That(a.Boss.Mood == b.Boss.Mood, "monstre humeur");
            Check.That(a.Boss.Weak == b.Boss.Weak || OnShadeEdge(x, a.Boss.Position), "monstre fragile");
            Check.Near(b.Boss.T, a.Boss.T, Secs, "monstre temps");
        }

        private static void Place(Body a, Body b, string what)
        {
            Check.Near(b.X, a.X, Pos, what + " X");
            Check.Near(b.Z, a.Z, Pos, what + " Z");
        }

        private static void Turned(double a, double b, string what) => Check.Near(Geo.AngleGap(a, b), 0, Angle, what);

        private static void SameHero(Hero a, Hero b)
        {
            Place(a, b, "héros");
            Turned(a.Angle, b.Angle, "héros angle");
            Check.Near(b.Hp, a.Hp, Real, "héros vie");
            Check.Near(b.MaxHp, a.MaxHp, Real, "héros vie maximale");
            Check.Near(b.Cooldown, a.Cooldown, Secs, "héros délai");
            Check.That(a.Cooldown <= 0 == b.Cooldown <= 0, "héros délai nul");
            Check.That(a.Ready == b.Ready, "héros super prêt");
            Check.That(a.Up == b.Up && a.IsBot == b.IsBot, "héros debout ou bot");
            Check.That(a.Scrap == b.Scrap && a.Raised == b.Raised, "héros compteurs");
            Check.That(Math.Abs(a.Under - b.Under) < 0.02, "héros sous le sable");
            Check.Near(b.Away, a.Away, Secs, "héros retour");
        }

        private static void SameLizard(Lizard a, Lizard b)
        {
            Place(a, b, "lézard");
            Turned(a.Angle, b.Angle, "lézard angle");
            Check.Near(b.Hp, a.Hp, Real, "lézard vie");
            Check.Near(b.Sun, a.Sun, Real, "lézard soleil");
            Check.That(a.State == b.State && a.HornsLeft == b.HornsLeft && a.TailBroken == b.TailBroken && a.CoreShown == b.CoreShown,
                "lézard état");
            Check.That(a.Target?.Index == b.Target?.Index, "lézard cible");
            Check.That(a.Attack == null == (b.Attack == null), "attaque");
            if (a.Attack == null || b.Attack == null) return;
            Check.That(a.Attack.Kind == b.Attack.Kind && a.Attack.Released == b.Attack.Released, "attaque type");
            Check.Near(b.Attack.T, a.Attack.T, Secs, "attaque temps");
            Check.Near(b.Attack.Windup, a.Attack.Windup, Secs, "attaque préparation");
        }

        private static void Lists(Hunt a, Hunt b)
        {
            Check.That(a.Critters.Count == b.Critters.Count && a.Marbles.Count == b.Marbles.Count && a.Spits.Count == b.Spits.Count &&
                a.Puddles.Count == b.Puddles.Count && a.Paints.Count == b.Paints.Count && a.Scraps.Count == b.Scraps.Count && a.Blows.Count == b.Blows.Count,
                $"listes : bêtes {a.Critters.Count}/{b.Critters.Count}, ferrailles {a.Scraps.Count}/{b.Scraps.Count}");
            for (int i = 0; i < Math.Min(a.Critters.Count, b.Critters.Count); i++) Place(a.Critters[i], b.Critters[i], "bête");
            for (int i = 0; i < Math.Min(a.Blows.Count, b.Blows.Count); i++)
            {
                Place(a.Blows[i], b.Blows[i], "marque");
                Check.Near(b.Blows[i].R, a.Blows[i].R, Pos, "marque rayon");
                Check.Near(b.Blows[i].Length, a.Blows[i].Length, Pos, "marque longueur");
                Check.That(a.Blows[i].Wild == b.Blows[i].Wild, "marque sauvage");
            }
            for (int i = 0; i < Math.Min(a.Marbles.Count, b.Marbles.Count); i++) Place(a.Marbles[i], b.Marbles[i], "bille");
            for (int i = 0; i < Math.Min(a.Spits.Count, b.Spits.Count); i++) Place(a.Spits[i], b.Spits[i], "crachat");
            for (int i = 0; i < Math.Min(a.Puddles.Count, b.Puddles.Count); i++) Place(a.Puddles[i], b.Puddles[i], "flaque");
            for (int i = 0; i < Math.Min(a.Paints.Count, b.Paints.Count); i++) Place(a.Paints[i], b.Paints[i], "peinture");
            for (int i = 0; i < Math.Min(a.Scraps.Count, b.Scraps.Count); i++) Place(a.Scraps[i], b.Scraps[i], "ferraille");
        }

        /// <summary>Octets au hasard et messages coupés : seule <see cref="WireException"/> est admise.</summary>
        private static void Fuzz()
        {
            var random = new Random(5);
            var reader = new WireReader();
            var state = new SnapshotState();
            var hunt = new Hunt(new[] { HeroId.Roz, HeroId.Magpie, HeroId.Drip }, 0, rules: new Rules(ArenaId.Dunes, ModeId.Ostrich));
            var apply = new SnapshotApply(hunt);
            var valid = new WireWriter();
            SnapshotCodec.WriteHeader(valid, 3, 0, 0);
            var capture = new SnapshotState();
            new SnapshotCapture().Capture(hunt, capture);
            SnapshotCodec.WriteBody(valid, capture);
            for (int cut = 1; cut < valid.Length; cut++)
                Check.That(Throws(() => { reader.Reset(valid.Buffer, cut); reader.Byte(); SnapshotCodec.Read(reader, state); }), "état coupé à " + cut);
            var noise = new byte[2048];
            for (int i = 0; i < 40000; i++)
            {
                int length = random.Next(1, i % 2 == 0 ? 80 : noise.Length);
                random.NextBytes(noise);
                // Une fois sur deux, un état valide avec quelques octets abîmés.
                if (i % 4 == 3)
                {
                    length = valid.Length;
                    Array.Copy(valid.Buffer, noise, length);
                    for (int k = random.Next(1, 6); k > 0; k--) noise[random.Next(length)] = (byte)random.Next(256);
                }
                Survives(i, () => Decode(reader, noise, length, state, apply));
            }
        }

        private static void Decode(WireReader r, byte[] data, int length, SnapshotState state, SnapshotApply apply)
        {
            void Open() { r.Reset(data, length); r.Byte(); }
            Try(() => { Open(); SnapshotCodec.Read(r, state); apply.Apply(state); });
            Try(() => { Open(); new RoomInfo().Read(r); });
            Try(() => { Open(); new StartInfo().Read(r); });
            Try(() => { Open(); Messages.ReadInput(r, out _); });
            Try(() => { Open(); Messages.ReadEvent(r, out _); });
        }

        private static void Try(Action read)
        {
            try { read(); }
            catch (WireException) { }
        }

        private static void Survives(int i, Action action)
        {
            try
            {
                action();
                Check.Passed++;
            }
            catch (Exception e)
            {
                Check.That(false, $"bruit {i} : {e.GetType().Name} {e.StackTrace}");
            }
        }

        private static bool Throws(Action action)
        {
            try { action(); }
            catch (WireException) { return true; }
            return false;
        }
    }
}
