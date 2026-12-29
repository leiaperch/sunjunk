using UnityEngine;

namespace Coop.Game
{
    /// <summary>Particules d'une même forme, dessinées en un seul lot.</summary>
    public sealed class Swarm
    {
        public struct Grain
        {
            public Vector3 At, Speed, Axis;
            public Color Colour;
            public float Size, T, Life, Turn, Spin;
        }

        /// <summary>Manière de bouger : frottement, chute, rebond, étirement dans le sens du vol.</summary>
        public struct Motion
        {
            public float Drag, Fall, Bounce, Stretch, Grow;
            /// <summary>Fumée : grossit et se dissipe au lieu de rétrécir.</summary>
            public bool Soft;
        }

        private static readonly int ColourId = Shader.PropertyToID("_BaseColor");
        private readonly Grain[] grains;
        private readonly Matrix4x4[] places;
        private readonly Vector4[] tints;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private readonly Mesh mesh;
        private readonly RenderParams how;
        private readonly Motion motion;
        private int count;

        public Swarm(Mesh mesh, Material look, int most, Motion motion, Bounds bounds)
        {
            this.mesh = mesh;
            this.motion = motion;
            grains = new Grain[most];
            places = new Matrix4x4[most];
            tints = new Vector4[most];
            how = new RenderParams(look) { worldBounds = bounds, matProps = block };
        }

        public void Clear() => count = 0;

        public void Add(in Grain g)
        {
            if (count < grains.Length) grains[count++] = g;
        }

        public void Tick(float dt)
        {
            int kept = 0;
            float slow = Mathf.Exp(-motion.Drag * dt);
            for (int i = 0; i < count; i++)
            {
                Grain g = grains[i];
                g.T += dt;
                if (g.T >= g.Life) continue;
                Move(ref g, dt, slow);
                grains[kept] = g;
                float k = g.T / g.Life, size = Mathf.Max(0.001f, g.Size * Mathf.Min(1, k * 7) * (motion.Soft ? 1 : 1 - k * k) * (1 + motion.Grow * Mathf.Sqrt(k)));
                places[kept] = Matrix4x4.TRS(g.At, Turned(g), Shape(g, size));
                Color tint = g.Colour;
                tint.a = motion.Soft ? 1 - k : Mathf.Min(1, (1 - k) * 2.5f);
                tints[kept++] = tint;
            }
            count = kept;
            if (count == 0) return;
            block.SetVectorArray(ColourId, tints);
            Graphics.RenderMeshInstanced(how, mesh, 0, places, count);
        }

        private void Move(ref Grain g, float dt, float slow)
        {
            g.Speed.y -= motion.Fall * dt;
            g.At += g.Speed * dt;
            g.Speed *= slow;
            g.Turn += g.Spin * dt;
            float floor = g.Size * 0.3f;
            if (g.At.y >= floor) return;
            g.At.y = floor;
            g.Speed = new Vector3(g.Speed.x * 0.6f, -g.Speed.y * motion.Bounce, g.Speed.z * 0.6f);
            g.Spin *= 0.5f;
        }

        private Quaternion Turned(in Grain g) =>
            motion.Stretch > 0 && g.Speed.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(g.Speed) : Quaternion.AngleAxis(g.Turn, g.Axis);

        private Vector3 Shape(in Grain g, float size) =>
            motion.Stretch > 0 ? new Vector3(size, size, size + g.Speed.magnitude * motion.Stretch) : Vector3.one * size;
    }
}
