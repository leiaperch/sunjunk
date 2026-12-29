using Coop.Sim;
using Coop.UI;
using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Vue de haut qui suit le joueur et garde sa cible dans le cadre.</summary>
    public sealed class CameraRig : IStage
    {
        public const float Fov = 38;
        private const float Tilt = 0.93f, Back = 19.5f, TallBack = 10.5f, Keep = 0.45f, Near = 24, MostToward = 0.32f, Follow = 5, Calm = 1.8f, PunchIn = 0.1f, PunchOut = 5, KickOut = 11, MostKick = 0.55f;

        public readonly Camera Camera;
        private Vector2 look;
        private float shake, punch;
        private Vector3 kick;

        public CameraRig(Camera camera)
        {
            Camera = camera;
            camera.fieldOfView = Fov;
            camera.nearClipPlane = 1;
            camera.farClipPlane = 170;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Scenery.Of(ArenaId.Dunes).Sky;
        }

        /// <summary>En portrait, la vue tourne d'un quart : la piste monte dans l'écran.</summary>
        public float Turn => Camera.aspect < 1 ? Mathf.PI / 2 : 0;
        /// <summary>Point du sol regardé.</summary>
        public Vector3 Focus { get; private set; }
        public float Distance => Back + Mathf.Max(0, 1 - Camera.aspect) * TallBack;

        public void Shake(float force) => shake = Mathf.Max(shake, force);

        /// <summary>Rapproche brièvement la vue sur un coup décisif.</summary>
        public void Punch(float force) => punch = Mathf.Max(punch, force);

        /// <summary>Pousse la vue dans le sens d'un coup, puis la laisse revenir.</summary>
        public void Kick(Vector3 way, float force) => kick = Vector3.ClampMagnitude(kick + way * force, MostKick);

        public void Tick(Hunt hunt, float dt, float time, bool snap = false)
        {
            Hero hero = hunt.Player ?? hunt.Heroes[0];
            float turn = Turn, back = Distance;
            var goal = new Vector2((float)hero.X, (float)hero.Z);
            Body target = Target(hunt, hero);
            float gap = target == null ? Near : (float)Geo.Distance(hero, target);
            if (gap < Near)
            {
                float half = back * Mathf.Tan(Fov * Mathf.Deg2Rad / 2) * Keep, angle = (float)Geo.AngleTo(hero, target) - turn;
                float most = Mathf.Min(half * Camera.aspect / Mathf.Max(0.01f, Mathf.Abs(Mathf.Cos(angle))), half / Mathf.Max(0.01f, Mathf.Abs(Mathf.Sin(angle))));
                goal = Vector2.Lerp(goal, new Vector2((float)target.X, (float)target.Z), Mathf.Min(MostToward, most / Mathf.Max(gap, 0.1f)));
            }
            look = snap ? goal : Vector2.Lerp(look, goal, Damp(Follow, dt));
            shake = Mathf.Max(0, shake - dt * Calm);
            punch *= 1 - Damp(PunchOut, dt);
            kick *= 1 - Damp(KickOut, dt);
            Focus = At(look.x, 0, look.y) + kick;
            Place(Focus, back * (1 - punch * PunchIn), Tilt, turn, shake * shake, time);
        }

        /// <summary>Ce que le joueur doit garder à l'œil : monstre, objectif ou adversaire.</summary>
        private static Body Target(Hunt hunt, Hero hero)
        {
            if (hunt.Foe) return hunt.Lizard;
            if (hunt.Quest != null) return hunt.Quest.Boss ?? hunt.Quest.Core;
            if (hunt.Versus == null) return null;
            Hero near = null;
            foreach (Hero h in hunt.Heroes)
                if (h.Side != hero.Side && h.Up && (near == null || Geo.Distance(hero, h) < Geo.Distance(hero, near))) near = h;
            return near;
        }

        /// <summary>Pose la caméra à `back` mètres de `focus`, inclinée de `tilt` radians.</summary>
        public void Place(Vector3 focus, float back, float tilt, float turn, float jolt = 0, float time = 0)
        {
            Vector3 bottom = At(-Mathf.Sin(turn), 0, Mathf.Cos(turn));
            Vector3 at = focus + bottom * (Mathf.Cos(tilt) * back) + Vector3.up * (Mathf.Sin(tilt) * back);
            Transform t = Camera.transform;
            t.position = at;
            t.LookAt(focus - bottom * 0.6f + Vector3.up * 0.8f);
            if (jolt > 0) t.position += new Vector3(Mathf.Sin(time * 71), Mathf.Sin(time * 83), 0) * jolt;
        }

        public bool Ground(Vector2 screen, out Vec at)
        {
            Ray ray = Camera.ScreenPointToRay(screen);
            at = default;
            if (ray.direction.y > -1e-3f) return false;
            Vector3 p = ray.origin - ray.direction * (ray.origin.y / ray.direction.y);
            at = new Vec(p.z, p.x);
            return true;
        }

        public bool Project(double x, double y, double z, out Vector2 screen)
        {
            Vector3 p = Camera.WorldToScreenPoint(At(x, y, z));
            screen = p;
            return p.z > 0 && p.x > 0 && p.y > 0 && p.x < Camera.pixelWidth && p.y < Camera.pixelHeight;
        }
    }
}
