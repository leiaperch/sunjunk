using System.Collections.Generic;
using UnityEngine;

namespace Coop.Game
{
    /// <summary>Morceaux arrachés au lézard : ils volent, rebondissent et restent au sol.</summary>
    public sealed class Debris
    {
        private sealed class Piece
        {
            public Transform T;
            public Vector3 Speed, Axis;
            public float Spin, Low;
        }

        private const float Gravity = 26, Bounce = 0.42f;
        private readonly List<Piece> pieces = new List<Piece>();
        private readonly Transform parent;

        public Debris(Transform parent) => this.parent = parent;

        public void Throw(SkinnedMeshRenderer source, Material material, Vector3 away)
        {
            var mesh = new Mesh { name = source.name };
            source.BakeMesh(mesh, true);
            Vector3[] points = mesh.vertices;
            Vector3 middle = mesh.bounds.center;
            for (int i = 0; i < points.Length; i++) points[i] -= middle;
            mesh.vertices = points;
            mesh.RecalculateBounds();
            Transform t = World.Solid(source.name, mesh, material, parent).transform;
            t.SetPositionAndRotation(source.transform.TransformPoint(middle), source.transform.rotation);
            t.localScale = source.transform.lossyScale;
            away.y = 0;
            pieces.Add(new Piece { T = t, Speed = away.normalized * 6.5f + Vector3.up * 11, Axis = Vector3.Cross(Vector3.up, away + Vector3.forward * 0.3f).normalized, Spin = 520, Low = 0.35f });
        }

        public void Tick(float dt)
        {
            foreach (Piece p in pieces)
            {
                if (p.Spin <= 0) continue;
                p.Speed += Vector3.down * (Gravity * dt);
                p.T.position += p.Speed * dt;
                p.T.Rotate(p.Axis, p.Spin * dt, Space.World);
                if (p.T.position.y > p.Low || p.Speed.y > 0) continue;
                p.T.position = new Vector3(p.T.position.x, p.Low, p.T.position.z);
                p.Speed = new Vector3(p.Speed.x * 0.5f, -p.Speed.y * Bounce, p.Speed.z * 0.5f);
                p.Spin = p.Speed.y < 1.6f ? 0 : p.Spin * 0.5f;
            }
        }
    }
}
