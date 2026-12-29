using Coop.Sim;
using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Nuage de Mizzle : il flotte au-dessus de sa flaque, pleut, et reste au bout de sa laisse.</summary>
    public sealed class CloudView
    {
        private const float Stiff = 9, TurnRate = 5, Bob = 0.12f, RainEvery = 0.05f, LeashWidth = 0.055f, Sag = 0.45f, LeashReach = 9, Collar = 0.36f;
        private const int Knots = 12;
        private static readonly Color[] Drops = Effects.Tints("#8fe0ff", "#4fb8ff", "#e6fbff");

        private readonly Transform body, hand;
        private readonly float height;
        private readonly LineRenderer leash;
        private Vector3 at;
        private float size = 1, turn, rain;
        private bool placed;

        public CloudView(Library look, Transform parent, HeroPuppet owner, float height = 2.35f)
        {
            this.height = height;
            hand = owner.Hand;
            body = Object.Instantiate(look.cloud, parent).transform;
            foreach (Renderer r in body.GetComponentsInChildren<Renderer>()) r.sharedMaterial = look.paint;
            var go = new GameObject("Laisse");
            go.transform.SetParent(parent, false);
            leash = go.AddComponent<LineRenderer>();
            leash.sharedMaterial = look.paint;
            leash.generateLightingData = true;
            leash.positionCount = Knots;
            leash.widthMultiplier = LeashWidth;
            leash.numCapVertices = 3;
            leash.startColor = leash.endColor = Hex("#8a3df0");
        }

        public bool Visible
        {
            set
            {
                if (body.gameObject.activeSelf == value) return;
                body.gameObject.SetActive(value);
                leash.gameObject.SetActive(value);
                if (!value) placed = false;
            }
        }

        /// <summary>Suit un point au sol. <paramref name="spread"/> est le rayon de la pluie, 0 pour un nuage sec.</summary>
        public void Tick(Vector3 ground, float heading, float scale, float spread, float dt, float time, Effects effects)
        {
            Vector3 goal = ground + Vector3.up * (height + (scale - 1) * 0.9f);
            if (!placed) { at = goal; turn = heading; size = scale; placed = true; }
            Vector3 before = at;
            at = Vector3.Lerp(at, goal, Damp(Stiff, dt));
            size = Mathf.Lerp(size, scale, Damp(6, dt));
            turn = Mathf.LerpAngle(turn * Mathf.Rad2Deg, heading * Mathf.Rad2Deg, Damp(TurnRate, dt)) * Mathf.Deg2Rad;
            float pace = dt > 0 ? Mathf.Clamp01((at - before).magnitude / dt / 10) : 0, breath = Mathf.Sin(time * 2.6f) * 0.03f;
            body.SetLocalPositionAndRotation(at + Vector3.up * Mathf.Sin(time * 1.9f) * Bob, Facing(turn) * Quaternion.Euler(pace * 12, 0, Mathf.Sin(time * 1.3f) * 4) * Puppet.Upright);
            body.localScale = new Vector3(1 + breath, 1 - breath, 1 + breath) * size;
            Hold(body.position + Vector3.down * Collar * size);
            if (spread > 0) Rain(ground, spread, dt, effects);
        }

        private void Hold(Vector3 collar)
        {
            Vector3 from = hand.position;
            float far = Vector3.Distance(from, collar), slack = Sag * Mathf.Clamp01(1 - far / LeashReach);
            for (int i = 0; i < Knots; i++)
            {
                float t = i / (Knots - 1f);
                leash.SetPosition(i, Vector3.Lerp(from, collar, t) + Vector3.down * slack * 4 * t * (1 - t));
            }
        }

        private void Rain(Vector3 ground, float spread, float dt, Effects effects)
        {
            rain -= dt;
            if (rain > 0) return;
            rain = RainEvery;
            int drops = Mathf.Max(1, Mathf.RoundToInt(spread * 0.7f));
            for (int i = 0; i < drops; i++)
            {
                Vector2 spot = Random.insideUnitCircle * (spread * 0.55f);
                effects.Drop(ground + new Vector3(spot.x, 0, spot.y), at.y - 0.3f, Drops);
            }
        }
    }
}
