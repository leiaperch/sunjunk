using Coop.Sim;

namespace Coop.Net
{
    /// <summary>Corps d'un état, commun à tous les destinataires. L'en-tête du message n'en fait pas partie.</summary>
    public static class SnapshotCodec
    {
        /// <summary>Octet de type, pas, numéro d'Input traité et son âge en pas.</summary>
        public const int HeaderLength = 11;

        public static void WriteHeader(WireWriter w, uint step, uint ack, int inputAge)
        {
            w.Byte((int)ServerMessage.Snapshot);
            w.UInt(step);
            w.UInt(ack);
            w.UShort(inputAge < 0 ? 0 : inputAge > ushort.MaxValue ? ushort.MaxValue : inputAge);
        }

        /// <summary>Lit un message Snapshot entier, octet de type déjà consommé.</summary>
        public static void Read(WireReader r, SnapshotState s)
        {
            s.Step = r.UInt();
            s.Ack = r.UInt();
            s.InputAge = r.UShort();
            ReadBody(r, s);
            r.End();
        }

        public static void WriteBody(WireWriter w, SnapshotState s)
        {
            w.Float(s.Time);
            w.Byte((int)s.Stage);
            w.UShort(s.Wave);
            w.UShort(s.ScrapFound);
            w.Byte(s.LogHorns);
            w.Byte(s.LogStuns);
            w.UShort(s.LogShades);
            w.UShort(s.LogDowns);
            w.UShort(s.LogBogs);
            w.UShort(s.LogBooms);
            w.UShort(s.LogCrushed);
            w.Byte((s.LogTail ? 1 : 0) | (s.LogMachine ? 2 : 0));
            w.Byte(s.HeroCount);
            for (int i = 0; i < s.HeroCount; i++) Write(w, s.Heroes[i]);
            Write(w, s.Lizard);
            for (int i = 0; i < s.Doors.Length; i++) Write(w, s.Doors[i]);
            WriteGame(w, s);
            w.Byte(s.FlowerCount);
            for (int i = 0; i < s.FlowerCount; i++)
            {
                w.Byte(s.Flowers[i].State);
                w.Byte(s.Flowers[i].Hits);
                w.Time(s.Flowers[i].T);
            }
            w.Byte(s.BarrelCount);
            for (int i = 0; i < s.BarrelCount; i++)
            {
                w.Bool(s.Barrels[i].Gone);
                w.Byte(s.Barrels[i].Hits);
                // Négatif : le bidon saute au pas suivant.
                w.Float(s.Barrels[i].T);
            }
            w.UShort(s.Cacti);
            WriteItems(w, s);
        }

        private static void ReadBody(WireReader r, SnapshotState s)
        {
            s.Time = r.Float();
            s.Stage = (Stage)r.Below(Limits.Stages);
            s.Wave = r.UShort();
            s.ScrapFound = r.UShort();
            s.LogHorns = r.Byte();
            s.LogStuns = r.Byte();
            s.LogShades = r.UShort();
            s.LogDowns = r.UShort();
            s.LogBogs = r.UShort();
            s.LogBooms = r.UShort();
            s.LogCrushed = r.UShort();
            int log = r.Below(4);
            s.LogTail = (log & 1) != 0;
            s.LogMachine = (log & 2) != 0;
            s.HeroCount = r.Below(Hunt.MaxHeroes + 1);
            for (int i = 0; i < s.HeroCount; i++) s.Heroes[i] = ReadHeroData(r);
            s.Lizard = ReadLizard(r);
            for (int i = 0; i < s.Doors.Length; i++) s.Doors[i] = ReadDoor(r);
            ReadGame(r, s);
            s.FlowerCount = r.Below(SnapshotState.MaxFlowers + 1);
            for (int i = 0; i < s.FlowerCount; i++)
                s.Flowers[i] = new FlowerData { State = r.Below((int)FlowerState.Rest + 1), Hits = r.Byte(), T = r.Time() };
            s.BarrelCount = r.Below(SnapshotState.MaxBarrels + 1);
            for (int i = 0; i < s.BarrelCount; i++) s.Barrels[i] = new BarrelData { Gone = r.Bool(), Hits = r.Byte(), T = r.Float() };
            s.Cacti = r.UShort();
            ReadItems(r, s);
        }

        private static void WriteGame(WireWriter w, SnapshotState s)
        {
            w.Byte((s.HasVersus ? 1 : 0) | (s.HasQuest ? 2 : 0) | (s.Quest.Moving ? 4 : 0) | (s.Quest.Solid ? 8 : 0));
            if (s.HasVersus)
            {
                VersusData v = s.Versus;
                w.Byte(v.Beat);
                w.Byte(v.Hold);
                w.Byte(v.Round);
                w.Time(v.T);
                w.Byte(v.RoundsA);
                w.Byte(v.RoundsB);
                w.UShort(v.DownsA);
                w.UShort(v.DownsB);
                w.Float(v.ChargeA);
                w.Float(v.ChargeB);
            }
            if (!s.HasQuest) return;
            QuestData q = s.Quest;
            w.Byte(q.Count);
            w.Float(q.Progress);
            if (!q.Solid) return;
            w.Float(q.Hp);
            w.Fixed(q.X);
            w.Fixed(q.Z);
            w.Angle(q.Angle);
        }

        private static void ReadGame(WireReader r, SnapshotState s)
        {
            int flags = r.Below(16);
            s.HasVersus = (flags & 1) != 0;
            s.HasQuest = (flags & 2) != 0;
            if (s.HasVersus)
                s.Versus = new VersusData
                {
                    Beat = r.Below((int)Beat.Outro + 1), Hold = r.Below((int)Hold.Shaded + 1), Round = r.Byte(), T = r.Time(), RoundsA = r.Byte(),
                    RoundsB = r.Byte(), DownsA = r.UShort(), DownsB = r.UShort(), ChargeA = r.Float(), ChargeB = r.Float(),
                };
            var q = new QuestData { Moving = (flags & 4) != 0, Solid = (flags & 8) != 0 };
            if (s.HasQuest)
            {
                q.Count = r.Byte();
                q.Progress = r.Float();
                if (q.Solid)
                {
                    q.Hp = r.Float();
                    q.X = r.Fixed();
                    q.Z = r.Fixed();
                    q.Angle = r.Angle();
                }
            }
            s.Quest = q;
        }

        private static void Write(WireWriter w, in HeroData h)
        {
            w.Byte((h.Up ? 1 : 0) | (h.IsBot ? 2 : 0) | (h.Away > 0 ? 4 : 0) | (h.Under > 0 ? 8 : 0) | (h.Offer > 0 ? 16 : 0) | (h.Tricks > 0 ? 32 : 0));
            if (h.Away > 0) w.Time(h.Away);
            if (h.Under > 0) w.Time(h.Under);
            if (h.Offer > 0) w.Time(h.Offer);
            if (h.Tricks > 0) w.Byte(h.Tricks);
            w.Fixed(h.X);
            w.Fixed(h.Z);
            w.Angle(h.Angle);
            w.Float(h.Hp);
            w.Time(h.Revive);
            w.Time(h.Safe);
            w.Time(h.Cooldown);
            w.Time(h.Swing);
            w.Float(h.Super);
            w.Float(h.Dealt);
            w.Float(h.Healed);
            w.Fixed(h.Speed);
            w.Fixed(h.PushX);
            w.Fixed(h.PushZ);
            w.Byte(h.Scrap);
            w.Byte(h.Raised);
        }

        /// <summary>Valeur la plus haute de trois niveaux de deux bits.</summary>
        private const int MaxTricks = 63;

        private static HeroData ReadHeroData(WireReader r)
        {
            int flags = r.Below(64);
            return new HeroData
            {
                Away = (flags & 4) != 0 ? r.Time() : 0, Under = (flags & 8) != 0 ? r.Time() : 0,
                Offer = (flags & 16) != 0 ? r.Time() : 0, Tricks = (flags & 32) != 0 ? r.Below(MaxTricks + 1) : 0, Up = (flags & 1) != 0, IsBot = (flags & 2) != 0, X = r.Fixed(), Z = r.Fixed(), Angle = r.Angle(), Hp = r.Float(),
                Revive = r.Time(), Safe = r.Time(), Cooldown = r.Time(), Swing = r.Time(), Super = r.Float(), Dealt = r.Float(),
                Healed = r.Float(), Speed = r.Fixed(), PushX = r.Fixed(), PushZ = r.Fixed(), Scrap = r.Byte(),
                Raised = r.Byte(),
            };
        }

        private static void Write(WireWriter w, in LizardData l)
        {
            w.Byte((l.TailBroken ? 1 : 0) | (l.CoreShown ? 2 : 0) | (l.Attacking ? 4 : 0) | (l.Released ? 8 : 0) | (l.Again ? 16 : 0));
            w.Byte(l.State);
            w.Byte(l.HornsLeft);
            w.Byte(l.Target + 1);
            w.Fixed(l.X);
            w.Fixed(l.Z);
            w.Angle(l.Angle);
            w.Float(l.Hp);
            w.Time(l.T);
            w.Fixed(l.Moving);
            w.Time(l.TailDown);
            w.Time(l.StunFor);
            w.Float(l.Sun);
            w.Float(l.HornHp);
            w.Float(l.TailHp);
            if (!l.Attacking) return;
            w.Byte(l.Kind);
            w.Time(l.AttackT);
            w.Time(l.Windup);
            w.Angle(l.AttackAngle);
            w.Fixed(l.Reach);
            w.Fixed(l.Half);
            w.Fixed(l.Left);
            w.Fixed(l.Radius);
            w.Time(l.Recover);
        }

        private static LizardData ReadLizard(WireReader r)
        {
            int flags = r.Below(32);
            var l = new LizardData
            {
                TailBroken = (flags & 1) != 0, CoreShown = (flags & 2) != 0, Attacking = (flags & 4) != 0,
                Released = (flags & 8) != 0, Again = (flags & 16) != 0, State = r.Below((int)LizardState.Dead + 1),
                HornsLeft = r.Below(3), Target = r.Below(Hunt.MaxHeroes + 1) - 1, X = r.Fixed(), Z = r.Fixed(), Angle = r.Angle(),
                Hp = r.Float(), T = r.Time(), Moving = r.Fixed(), TailDown = r.Time(), StunFor = r.Time(), Sun = r.Float(),
                HornHp = r.Float(), TailHp = r.Float(),
            };
            if (!l.Attacking) return l;
            l.Kind = r.Below((int)AttackKind.Spit + 1);
            l.AttackT = r.Time();
            l.Windup = r.Time();
            l.AttackAngle = r.Angle();
            l.Reach = r.Fixed();
            l.Half = r.Fixed();
            l.Left = r.Fixed();
            l.Radius = r.Fixed();
            l.Recover = r.Time();
            return l;
        }

        private static void Write(WireWriter w, in DoorData d)
        {
            w.Bool(d.Present);
            if (!d.Present) return;
            w.Byte(d.Owner);
            w.Fixed(d.X);
            w.Fixed(d.Z);
            w.Angle(d.Angle);
            w.Fixed(d.Half);
            w.Fixed(d.Depth);
            w.Time(d.T);
            w.Time(d.Duration);
            w.Fixed(d.Shade);
        }

        private static DoorData ReadDoor(WireReader r)
        {
            if (!r.Bool()) return default;
            return new DoorData
            {
                Present = true, Owner = r.Below(Hunt.MaxHeroes), X = r.Fixed(), Z = r.Fixed(), Angle = r.Angle(), Half = r.Fixed(),
                Depth = r.Fixed(), T = r.Time(), Duration = r.Time(), Shade = r.Fixed(),
            };
        }

        private static void WriteItems(WireWriter w, SnapshotState s)
        {
            Head(w, s.Critters);
            for (int i = 0; i < s.Critters.Count; i++)
            {
                ref Item it = ref s.Critters.Items[i];
                Place(w, it);
                w.Angle(it.P);
                w.Float(it.Q);
                w.Time(it.V);
                w.Byte(it.Tag);
                if (!IsBoss(it.Tag)) continue;
                w.Byte(it.Owner);
                w.Time(it.W);
                w.Time(it.U);
            }
            Head(w, s.Marbles);
            for (int i = 0; i < s.Marbles.Count; i++)
            {
                ref Item it = ref s.Marbles.Items[i];
                Place(w, it);
                w.Fixed(it.P);
                w.Fixed(it.Q);
                w.Fixed(it.V);
                w.Byte(it.Tag);
                w.Byte(it.Owner);
            }
            Head(w, s.Spits);
            for (int i = 0; i < s.Spits.Count; i++)
            {
                ref Item it = ref s.Spits.Items[i];
                Place(w, it);
                w.Fixed(it.P);
                w.Fixed(it.Q);
                w.Time(it.V);
                w.Time(it.W);
            }
            WriteGround(w, s);
        }

        private static void WriteGround(WireWriter w, SnapshotState s)
        {
            Head(w, s.Puddles);
            for (int i = 0; i < s.Puddles.Count; i++)
            {
                ref Item it = ref s.Puddles.Items[i];
                Place(w, it);
                w.Time(it.P);
                w.Fixed(it.Q);
            }
            Head(w, s.Paints);
            for (int i = 0; i < s.Paints.Count; i++)
            {
                ref Item it = ref s.Paints.Items[i];
                Place(w, it);
                w.Time(it.P);
                w.Fixed(it.Q);
                w.Time(it.V);
                w.Fixed(it.W);
                w.Byte(it.Tag);
                w.Byte(it.Owner);
            }
            Head(w, s.Scraps);
            for (int i = 0; i < s.Scraps.Count; i++)
            {
                Place(w, s.Scraps.Items[i]);
                w.Byte(s.Scraps.Items[i].Owner);
            }
            Head(w, s.Blows);
            for (int i = 0; i < s.Blows.Count; i++)
            {
                ref Item it = ref s.Blows.Items[i];
                Place(w, it);
                w.Fixed(it.P);
                w.Angle(it.Q);
                w.Fixed(it.V);
                w.Time(it.W);
                w.Time(it.U);
                w.Byte(it.Tag);
            }
            Head(w, s.Cells);
            for (int i = 0; i < s.Cells.Count; i++)
            {
                ref Item it = ref s.Cells.Items[i];
                Place(w, it);
                w.Byte(it.Tag);
                w.UShort(it.Owner);
            }
        }

        private static bool IsBoss(int tag) => (CritterKind)(tag >> 1) >= CritterKind.Crab && (CritterKind)(tag >> 1) <= CritterKind.Mole;

        private static void Head(WireWriter w, ItemList list) => w.Byte(list.Count);

        private static void Place(WireWriter w, in Item it)
        {
            w.UShort(it.Id);
            w.Fixed(it.X);
            w.Fixed(it.Z);
        }

        private static void Count(WireReader r, ItemList list) => list.Count = r.Below(list.Items.Length + 1);

        private static Item Placed(WireReader r) => new Item { Id = r.UShort(), X = r.Fixed(), Z = r.Fixed() };

        private static void ReadItems(WireReader r, SnapshotState s)
        {
            Count(r, s.Critters);
            for (int i = 0; i < s.Critters.Count; i++)
            {
                Item it = Placed(r);
                it.P = r.Angle();
                it.Q = r.Float();
                it.V = r.Time();
                it.Tag = r.Below(2 * ((int)CritterKind.Nest + 1));
                if (IsBoss(it.Tag))
                {
                    it.Owner = r.Below((int)BossMood.Dead + 1);
                    it.W = r.Time();
                    it.U = r.Time();
                }
                s.Critters.Items[i] = it;
            }
            Count(r, s.Marbles);
            for (int i = 0; i < s.Marbles.Count; i++)
            {
                Item it = Placed(r);
                it.P = r.Fixed();
                it.Q = r.Fixed();
                it.V = r.Fixed();
                it.Tag = r.Byte();
                if (it.Tag >> 4 > (int)Part.Critter + 1) throw new WireException("partie visée");
                it.Owner = r.Below(Hunt.MaxHeroes);
                s.Marbles.Items[i] = it;
            }
            Count(r, s.Spits);
            for (int i = 0; i < s.Spits.Count; i++)
            {
                Item it = Placed(r);
                it.P = r.Fixed();
                it.Q = r.Fixed();
                it.V = r.Time();
                it.W = r.Time();
                s.Spits.Items[i] = it;
            }
            ReadGround(r, s);
        }

        private static void ReadGround(WireReader r, SnapshotState s)
        {
            Count(r, s.Puddles);
            for (int i = 0; i < s.Puddles.Count; i++)
            {
                Item it = Placed(r);
                it.P = r.Time();
                it.Q = r.Fixed();
                s.Puddles.Items[i] = it;
            }
            Count(r, s.Paints);
            for (int i = 0; i < s.Paints.Count; i++)
            {
                Item it = Placed(r);
                it.P = r.Time();
                it.Q = r.Fixed();
                it.V = r.Time();
                it.W = r.Fixed();
                it.Tag = r.Below(2);
                it.Owner = r.Below(Hunt.MaxHeroes);
                s.Paints.Items[i] = it;
            }
            Count(r, s.Scraps);
            for (int i = 0; i < s.Scraps.Count; i++)
            {
                Item it = Placed(r);
                it.Owner = r.Below(Hunt.MaxHeroes + 1);
                s.Scraps.Items[i] = it;
            }
            Count(r, s.Blows);
            for (int i = 0; i < s.Blows.Count; i++)
            {
                Item it = Placed(r);
                it.P = r.Fixed();
                it.Q = r.Angle();
                it.V = r.Fixed();
                it.W = r.Time();
                it.U = r.Time();
                it.Tag = r.Below(2);
                s.Blows.Items[i] = it;
            }
            Count(r, s.Cells);
            for (int i = 0; i < s.Cells.Count; i++)
            {
                Item it = Placed(r);
                it.Tag = r.Below((int)CellState.Done + 1);
                it.Owner = r.UShort();
                s.Cells.Items[i] = it;
            }
        }
    }
}
