using Coop.Sim;
using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>La Pieuvre : ses six bras ondulent au repos et se tendent pour le manège.</summary>
    public sealed class OctopusPuppet : BeastPuppet
    {
        private const float HeadY = 0.75f, ShoulderY = 1.15f, ShoulderR = 1.05f, SinkDepth = 6.2f, PopTime = 0.4f;
        private static Mesh stand, head, upper, lower;
        private static readonly Mesh[] cups = new Mesh[Octopus.Arms];
        private readonly Octopus boss;
        private readonly Transform body, face;
        private readonly Transform[] shoulders = new Transform[Octopus.Arms], elbows = new Transform[Octopus.Arms], seats = new Transform[Octopus.Arms];
        private readonly float[] raise = new float[Octopus.Arms], bend = new float[Octopus.Arms];
        private float dazed, sink = SinkDepth, spin;
        private double turned;

        public OctopusPuppet(Octopus octopus, Library look, Transform parent) : base("Pieuvre", octopus, look, parent)
        {
            boss = octopus;
            turned = octopus.Angle;
            body = new GameObject("Manège").transform;
            body.SetParent(Root, false);
            Piece("Socle", Bake(ref stand, "Socle", Beasts.OctopusBase), Vector3.zero, body);
            face = Piece("Tête", Bake(ref head, "Tête de pieuvre", Beasts.OctopusHead), new Vector3(0, HeadY, 0), body);
            for (int i = 0; i < shoulders.Length; i++)
            {
                int colour = i;
                Vector3 way = Quaternion.Euler(0, i * 60, 0) * Vector3.forward;
                shoulders[i] = Piece("Bras", Bake(ref upper, "Haut de bras", k => Beasts.OctopusArm(k, Beasts.ArmUpper, 0.46f, 0.34f)), way * ShoulderR + Vector3.up * ShoulderY, body);
                elbows[i] = Piece("Avant-bras", Bake(ref lower, "Bas de bras", k => Beasts.OctopusArm(k, Beasts.ArmLower, 0.34f, 0.2f)), new Vector3(0, 0, Beasts.ArmUpper), shoulders[i]);
                seats[i] = Piece("Nacelle", Bake(ref cups[i], "Nacelle", k => Beasts.OctopusCup(k, colour)), new Vector3(0, 0, Beasts.ArmLower), elbows[i]);
                raise[i] = -52;
                bend[i] = 88;
            }
        }

        protected override void Move(float dt)
        {
            float now = Time.time, rage = (float)(1 - boss.Hp / boss.MaxHp);
            bool ride = boss.Mood == BossMood.Roll, aim = boss.Mood == BossMood.Aim, swat = boss.Bite > 0, ink = boss.Mood == BossMood.Strike && !swat, down = boss.Mood == BossMood.Asleep || boss.Hp <= 0;
            dazed = Mathf.MoveTowards(dazed, boss.Mood == BossMood.Stun ? 1 : 0, dt * 4);
            float rate = dt > 0 ? Mathf.DeltaAngle((float)turned * Mathf.Rad2Deg, (float)boss.Angle * Mathf.Rad2Deg) / dt : 0;
            turned = boss.Angle;
            spin = Mathf.Lerp(spin, Mathf.Clamp(rate, -260, 260), Damp(8, dt));
            float goal = boss.Mood == BossMood.Walk ? SinkDepth : boss.Mood == BossMood.Run ? SinkDepth * Mathf.Pow(Mathf.Clamp01((float)(boss.T / Octopus.DiveTime)), 2) : 0;
            sink = goal > sink ? goal : Mathf.MoveTowards(sink, goal, dt * SinkDepth / PopTime);
            Root.SetLocalPositionAndRotation(At(Critter, -sink), Facing(Critter.Angle) * Quaternion.Euler(0, sink * 70, 0));
            if (body.gameObject.activeSelf == boss.Hidden) body.gameObject.SetActive(!boss.Hidden);
            if (boss.Hidden) return;

            float breath = Mathf.Sin(now * (down ? 1.4f : 2.6f)) * (down ? 0.05f : 0.03f), puff = ink ? 0.14f * Mathf.Sin(Mathf.Clamp01((float)(boss.T / boss.Span)) * Mathf.PI) : 0;
            face.localScale = new Vector3(1 - breath + puff, 1 + breath - puff * 0.6f - (down ? 0.16f : 0), 1 - breath + puff);
            face.localPosition = new Vector3(aim ? Mathf.Sin(now * 50) * 0.05f : 0, HeadY + (ride ? Mathf.Abs(Mathf.Sin(now * 7)) * 0.16f : 0) - (down ? 0.12f : 0), 0);
            face.localRotation = Quaternion.Euler((down ? 10 : ink ? -12 : 0) + 8 * dazed * Mathf.Sin(now * 5), 16 * dazed * Mathf.Sin(now * 3.4f), -spin * 0.05f + 13 * dazed * Mathf.Sin(now * 4.1f));
            for (int i = 0; i < shoulders.Length; i++)
            {
                bool beam = i % 2 == 0;
                float wave = Mathf.Sin(now * (2.2f + rage) + i * 1.9f), up, fold;
                if (down) { up = 8 + 2 * wave; fold = 6; }
                else if (boss.Mood == BossMood.Stun) { up = -14 + 16 * wave; fold = 34 + 14 * Mathf.Sin(now * 6 + i); }
                else if (ride) { up = beam ? 4 : -38 + 7 * Mathf.Sin(now * 6 + i); fold = beam ? 3 : 22; }
                else if (aim) { up = beam ? -14 + 2 * Mathf.Sin(now * 40 + i) : -58; fold = beam ? 14 : 50; }
                else if (swat && i == 0) { float k = 1 - (float)(boss.Bite / 0.9); up = k < 0.75f ? -82 : Mathf.Lerp(-82, 8, (k - 0.75f) * 4); fold = k < 0.75f ? 42 : 4; }
                else { up = -52 + 7 * wave; fold = 88 + 9 * Mathf.Sin(now * 2.6f + i * 2.3f); }
                float quick = Damp(swat && i == 0 ? 22 : 9, dt);
                raise[i] = Mathf.Lerp(raise[i], up, quick);
                bend[i] = Mathf.Lerp(bend[i], fold, quick);
                float trail = Mathf.Clamp(-spin * 0.05f, -11, 11);
                shoulders[i].localRotation = Quaternion.Euler(0, i * 60 + trail * 0.4f, 0) * Quaternion.Euler(raise[i], 0, 0);
                elbows[i].localRotation = Quaternion.Euler(bend[i], trail, 0);
                seats[i].localRotation = Quaternion.Euler(-raise[i] - bend[i], 0, spin * 0.12f + wave * 4);
            }
        }
    }

    /// <summary>La Taupe : une taupinière qui file, puis un buste qui jaillit de son trou.</summary>
    public sealed class MolePuppet : BeastPuppet
    {
        private const float Depth = 3.3f, PawY = 1.15f, PawX = 1.05f;
        private static Mesh torso, paw, hole, trail;
        private readonly Mole boss;
        private readonly Transform body, ring, heap;
        private readonly Transform[] paws = new Transform[2];
        private float height, speed, dazed, open, nod;

        public MolePuppet(Mole mole, Library look, Transform parent) : base("Taupe", mole, look, parent)
        {
            boss = mole;
            body = Piece("Buste", Bake(ref torso, "Taupe", Beasts.MoleBody), Vector3.down * Depth);
            for (int i = 0; i < 2; i++) paws[i] = Piece("Patte", Bake(ref paw, "Patte de taupe", Beasts.MolePaw), new Vector3(i == 0 ? PawX : -PawX, PawY, 0.25f), body);
            ring = Piece("Trou", Bake(ref hole, "Trou", Beasts.MoleHole), Vector3.zero);
            heap = Piece("Taupinière", Bake(ref trail, "Taupinière", Beasts.MoleTrail), Vector3.zero);
        }

        protected override void Move(float dt)
        {
            float now = Time.time;
            bool under = boss.Hidden, digging = boss.Mood == BossMood.Run, asleep = boss.Mood == BossMood.Asleep, stunned = boss.Mood == BossMood.Stun;
            dazed = Mathf.MoveTowards(dazed, stunned ? 1 : 0, dt * 5);
            open = Mathf.MoveTowards(open, digging ? 0 : 1, dt * 4);
            // ressort simple : le buste dépasse sa hauteur puis revient
            float goal = under ? 0 : asleep || boss.Hp <= 0 ? 0.62f : 1;
            float step = Mathf.Min(dt, 0.033f);
            speed += ((goal - height) * (under ? 260 : 420) - speed * (under ? 34 : 19)) * step;
            height = Mathf.Max(0, height + speed * step);
            Root.SetLocalPositionAndRotation(At(Critter), Facing(Critter.Angle));
            bool seen = !under || height > 0.06f;
            if (body.gameObject.activeSelf != seen) body.gameObject.SetActive(seen);
            if (heap.gameObject.activeSelf != digging) heap.gameObject.SetActive(digging);
            if (ring.gameObject.activeSelf != open > 0) ring.gameObject.SetActive(open > 0);
            float shiver = boss.Mood == BossMood.Aim ? 1 + 0.05f * Mathf.Sin(now * 46) : 1;
            ring.localScale = new Vector3(open * shiver, Mathf.Max(0.01f, open), open * shiver);
            heap.localScale = Vector3.one * Mathf.Clamp01((float)boss.T * 4);
            heap.localRotation = Quaternion.Euler(Mathf.Sin(now * 21) * 4, Mathf.Sin(now * 13) * 7, Mathf.Sin(now * 17) * 6);
            if (!seen) return;
            float stretch = Mathf.Clamp(speed * 0.05f, -0.16f, 0.24f), breath = Mathf.Sin(now * (asleep ? 1.6f : 3.2f)) * 0.025f;
            body.localPosition = new Vector3(0, (height - 1) * Depth, 0);
            body.localScale = new Vector3(1 - stretch * 0.5f - breath, 1 + stretch + breath, 1 - stretch * 0.5f - breath);
            nod = Mathf.Lerp(nod, asleep ? 16 : boss.Bite > 0 ? -12 : 0, Damp(9, dt));
            body.localRotation = Quaternion.Euler(nod + 9 * dazed * Mathf.Sin(now * 4), Mathf.Sin(now * 1.9f) * 7 * (1 - dazed), 14 * dazed * Mathf.Sin(now * 5));
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1 : -1, slam = boss.Bite > 0 ? -95 : asleep ? 34 : -8 + 7 * Mathf.Sin(now * 3.2f + i);
                Quaternion pose = Quaternion.Euler(slam + 26 * dazed * Mathf.Sin(now * 7 + i * 2), side * (boss.Bite > 0 ? 8 : 38), 0);
                paws[i].localRotation = Quaternion.Slerp(paws[i].localRotation, pose, Damp(15, dt));
            }
        }
    }
}
