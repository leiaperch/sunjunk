using System.Collections.Generic;
using Coop.Sim;
using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Objets de mission : tacot, accumulateur, batteries, arrivée et machine solaire.</summary>
    public sealed class Goals
    {
        public static readonly Color Ours = Hex("#29a9ff"), Theirs = Hex("#ff3b5c");

        /// <summary>Vrai pour un champion du camp d'en face, vu du joueur.</summary>
        public static bool Rival(Hunt hunt, Hero hero) => hunt.Versus != null && hero != null && hero.Side != (hunt.Player?.Side ?? 0);
        private static readonly Color Idle = Hex("#fff13a"), Off = Hex("#9a86c8");
        private const float WheelRadius = 0.55f, FullCharge = 1.75f, CellTurn = 70, CellSize = 1.15f;
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static Mesh cart, wheel, station, charge, sun, cell, goal;

        private readonly Hunt hunt;
        private readonly Library look;
        private readonly Transform parent, core, fill, spin;
        private readonly Transform[] wheels = new Transform[3];
        private readonly List<Transform> cells = new List<Transform>();
        private readonly Material coat;
        private readonly Mark ring;
        private float flash, roll, level;

        public Goals(Hunt hunt, Library look, Transform parent)
        {
            this.hunt = hunt;
            this.look = look;
            this.parent = parent;
            Quest quest = hunt.Quest;
            bool machine = hunt.Versus != null && !hunt.Versus.Duel;
            if (!machine && quest?.Core == null) return;
            coat = new Material(look.paint);
            core = new GameObject("Objectif").transform;
            core.SetParent(parent, false);
            core.localPosition = At(machine ? hunt.Map.First.Center : quest.Core.Position);
            float radius = machine ? (float)Versus.MachineRadius : quest.Mode == ModeId.Convoy ? (float)Quest.PushRange : 0;
            if (radius > 0) ring = new Mark(parent, look.mark, FlatShapes.Ring(0.94f, 1), Things.Clear(Idle, 0.8f), null, 3);
            if (!machine && quest.Mode == ModeId.Convoy)
            {
                Piece(Bake(ref cart, "Tacot", Beasts.Cart), Vector3.zero, core);
                for (int i = 0; i < 3; i++) wheels[i] = Piece(Bake(ref wheel, "Roue", Beasts.Wheel), new Vector3(i == 0 ? 0 : i == 1 ? 1.05f : -1.05f, WheelRadius, i == 0 ? 1.35f : -1.25f), core);
                Transform end = Piece(Bake(ref goal, "Arrivée", Beasts.Goal), Vector3.zero, parent);
                end.SetPositionAndRotation(At(quest.Goal), Facing(quest.GoalAngle));
                return;
            }
            Piece(Bake(ref station, "Accumulateur", Beasts.Station), Vector3.zero, core);
            fill = Piece(Bake(ref charge, "Charge", Beasts.Charge), Vector3.up * 0.6f, core);
            spin = Piece(Bake(ref sun, "Soleil", Beasts.Sun), Vector3.up * 3.15f, core);
        }

        private static Mesh Bake(ref Mesh kept, string name, System.Action<MeshKit> shape)
        {
            if (kept != null) return kept;
            var kit = new MeshKit();
            shape(kit);
            return kept = kit.Build(name);
        }

        private Transform Piece(Mesh mesh, Vector3 at, Transform under)
        {
            Transform t = World.Solid(mesh.name, mesh, coat, under).transform;
            t.localPosition = at;
            return t;
        }

        public void Gnaw() => flash = 0.7f;

        /// <summary>Couleur du camp qui tient la zone, vue par le joueur.</summary>
        private Color Holder(Hold hold)
        {
            if (hold == Hold.Shaded) return Off;
            if (hold != Hold.Left && hold != Hold.Right) return Idle;
            return (hold == Hold.Left ? 0 : 1) == (hunt.Player?.Side ?? 0) ? Ours : Theirs;
        }

        public void Tick(float dt, float time)
        {
            if (core == null) return;
            flash = Mathf.Max(0, flash - dt * 4);
            coat.SetColor(FlashId, new Color(1, 0.25f, 0.35f, flash));
            if (hunt.Quest != null) Mission(hunt.Quest, dt, time);
            else Machine(hunt.Versus, dt, time);
        }

        private void Machine(Versus versus, float dt, float time)
        {
            Color colour = Holder(versus.Hold);
            ring.Colour = Things.Clear(colour, 0.85f);
            ring.Place(core.localPosition + Vector3.up * 0.1f, Quaternion.identity, Vector3.one * ((float)Versus.MachineRadius * (1 + (versus.Hold == Hold.Nobody ? 0 : Mathf.Sin(time * 6) * 0.015f))));
            Fill((float)System.Math.Max(versus.Charge[0], versus.Charge[1]), versus.Hold == Hold.Left || versus.Hold == Hold.Right, versus.Hold == Hold.Shaded, dt);
        }

        private void Mission(Quest quest, float dt, float time)
        {
            if (quest.Mode == ModeId.Convoy)
            {
                Cart(quest, dt, time);
                return;
            }
            Fill((float)quest.Progress, quest.Moving, quest.Sheltered, dt);
            Batteries(quest, dt, time);
        }

        private void Cart(Quest quest, float dt, float time)
        {
            float jolt = quest.Moving ? Mathf.Sin(time * 22) * 0.035f : 0;
            Vector3 at = At(quest.Core);
            roll += Vector3.Distance(at, core.localPosition - Vector3.up * core.localPosition.y) / WheelRadius * Mathf.Rad2Deg;
            core.localPosition = at + Vector3.up * jolt;
            core.localRotation = Facing(quest.Angle) * Quaternion.Euler(jolt * 30, 0, Mathf.Sin(time * 13) * (quest.Moving ? 1.2f : 0));
            foreach (Transform w in wheels) w.localRotation = Quaternion.Euler(roll, 0, 0);
            ring.Colour = Things.Clear(quest.Moving ? Hex("#7dff5a") : Idle, 0.7f);
            ring.Place(at + Vector3.up * 0.1f, Quaternion.identity, Vector3.one * (float)Quest.PushRange);
        }

        private void Fill(float share, bool charging, bool shaded, float dt)
        {
            level = Mathf.Lerp(level, share, Damp(6, dt));
            fill.localScale = new Vector3(1, Mathf.Max(0.04f, level) * FullCharge, 1);
            spin.Rotate(0, dt * (shaded ? 8 : charging ? 150 : 40), 0, UnityEngine.Space.Self);
            spin.localScale = Vector3.one * Mathf.Lerp(spin.localScale.x, shaded ? 0.6f : 1, Damp(5, dt));
        }

        private void Batteries(Quest quest, float dt, float time)
        {
            while (cells.Count < quest.Cells.Count) cells.Add(Piece(Bake(ref cell, "Batterie", Beasts.Cell), Vector3.zero, parent));
            for (int i = 0; i < cells.Count; i++)
            {
                bool shown = i < quest.Cells.Count && !quest.Cells[i].Done;
                if (cells[i].gameObject.activeSelf != shown) cells[i].gameObject.SetActive(shown);
                if (!shown) continue;
                Cell c = quest.Cells[i];
                float y = c.Holder != null ? 2.35f : c.Thief != null ? 1.45f : 0.15f + Mathf.Abs(Mathf.Sin(time * 2.6f + i)) * 0.28f;
                Vector3 goalAt = At(c, y);
                cells[i].localPosition = dt <= 0 ? goalAt : Vector3.Lerp(cells[i].localPosition, goalAt, Damp(22, dt));
                cells[i].localRotation = Quaternion.Euler(c.Loose ? 14 : 0, time * CellTurn + i * 50, 0);
                cells[i].localScale = Vector3.one * (c.Holder != null ? 0.8f : CellSize);
            }
        }
    }
}
