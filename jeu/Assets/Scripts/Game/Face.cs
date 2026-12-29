using Coop.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>
    /// Visage d'un champion : yeux dessinés par le shader, paupières, regard, sourcils et bouche.
    /// Le repère de la tête est droit, en mètres : x vers sa droite, y vers le haut, z devant.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public sealed class Face : MonoBehaviour
    {
        public enum Mood { Calm, Happy, Fierce, Pain, Out }

        /// <summary>Repères relevés sur la planche de FaceBoard, œil droit du champion en premier.</summary>
        private readonly struct Plan
        {
            public readonly Vector4 Eye0, Eye1, Tone, Brow0, Brow1, Mouth;
            public readonly float Lash, Wing, Frown;

            public Plan(Vector3 eye0, Vector3 eye1, float half, float tall, string iris, Vector4 brow0, Vector4 brow1, Vector4 mouth, float lash, float wing, float frown)
            {
                Eye0 = new Vector4(eye0.x, eye0.y, eye0.z, half);
                Eye1 = new Vector4(eye1.x, eye1.y, eye1.z, half);
                Color tone = Hex(iris).linear;
                Tone = new Vector4(tone.r, tone.g, tone.b, tall);
                Brow0 = brow0;
                Brow1 = brow1;
                Mouth = mouth;
                Lash = lash * LashScale;
                Wing = wing * WingScale;
                Frown = frown;
            }
        }

        private const float Pixel = 0.0004f, BlinkTime = 0.17f, Ease = 11, GazeEase = 26, MostLook = 0.95f, SmileOdds = 0.2f, LashScale = 0.72f, WingScale = 0.4f;
        private static readonly int[] Ids = System.Array.ConvertAll(new[] { "_FaceX", "_FaceY", "_FaceZ", "_Eye0", "_Eye1", "_EyeTone", "_EyeDo", "_Gaze", "_Brow0", "_Brow1", "_BrowDo", "_Mouth", "_MouthDo" }, Shader.PropertyToID);

        /// <summary>Un tracé par champion. Sourcils (dedans, dehors) et coins de la bouche en pixels de la planche.</summary>
        private static readonly Plan[] Plans =
        {
            new Plan(new Vector3(0.0530f, 0.0750f, 0.1235f), new Vector3(-0.0445f, 0.0750f, 0.1260f), 0.0200f, 0.66f, "#b0651e", At(438, 585, 325, 545), At(530, 585, 640, 535), At(365, 785, 650, 752), 0.17f, 0.10f, 0.0065f),
            new Plan(new Vector3(0.0505f, 0.0785f, 0.0800f), new Vector3(-0.0440f, 0.0785f, 0.0860f), 0.0228f, 0.74f, "#2f9e8f", At(445, 555, 335, 520), At(535, 555, 655, 512), At(425, 752, 590, 722), 0.21f, 0.34f, 0.0060f),
            new Plan(new Vector3(0.0448f, 0.0965f, 0.1034f), new Vector3(-0.0448f, 0.0985f, 0.1067f), 0.0212f, 0.68f, "#c07a1c", At(440, 505, 320, 488), At(540, 500, 660, 470), At(395, 705, 625, 662), 0.20f, 0.30f, 0.0040f),
            new Plan(new Vector3(0.0455f, 0.1150f, 0.1215f), new Vector3(-0.0440f, 0.1155f, 0.1200f), 0.0192f, 0.62f, "#2a86c9", At(450, 465, 330, 440), At(545, 470, 655, 425), At(395, 675, 625, 630), 0.16f, 0.06f, 0.0060f),
            new Plan(new Vector3(0.0465f, 0.1250f, 0.0914f), new Vector3(-0.0432f, 0.1254f, 0.0925f), 0.0205f, 0.72f, "#8a5a2c", At(440, 428, 325, 438), At(550, 430, 665, 445), At(412, 668, 600, 640), 0.15f, 0.05f, 0.0010f),
            new Plan(new Vector3(0.0455f, 0.1502f, 0.0932f), new Vector3(-0.0408f, 0.1508f, 0.0938f), 0.0188f, 0.60f, "#3f7fb8", At(455, 390, 320, 345), At(530, 392, 670, 345), At(392, 608, 625, 545), 0.16f, 0.06f, 0.0068f),
            new Plan(new Vector3(0.0448f, 0.1232f, 0.1638f), new Vector3(-0.0455f, 0.1250f, 0.1637f), 0.0195f, 0.60f, "#3c9c6a", At(460, 445, 330, 430), At(535, 432, 650, 408), At(392, 692, 602, 655), 0.17f, 0.10f, 0.0050f),
            new Plan(new Vector3(0.0440f, 0.1085f, 0.1023f), new Vector3(-0.0428f, 0.1090f, 0.1017f), 0.0225f, 0.84f, "#b86a2a", At(440, 455, 330, 445), At(550, 455, 655, 440), At(408, 705, 602, 650), 0.18f, 0.18f, 0.0005f),
        };

        private Plan plan;
        private Material skin;
        private Matrix4x4 rest;
        private Transform head;
        private Vector2 gaze, drift;
        private Vector3 target;
        private float blink = -1, untilBlink = 1, untilDrift, shown = 1, squint, happy, inner, outer, smile, jaw, held;
        private bool watching;
        private Mood mood, brief;

        /// <summary>Pose un visage sur un modèle.</summary>
        public static Face On(Transform model, HeroId id, Material skin)
        {
            SkinnedMeshRenderer body = null;
            foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name == "Corps") body = r;
            Transform bone = System.Array.Find(model.GetComponentsInChildren<Transform>(true), t => t.name == "head");
            if (body == null || bone == null) return null;
            var face = model.gameObject.AddComponent<Face>();
            face.plan = Plans[(int)id];
            face.head = bone;
            face.skin = skin;
            face.rest = Rest(body, bone, model);
            face.untilBlink = Random.Range(0.6f, 3f);
            skin.SetVector(Ids[3], face.plan.Eye0);
            skin.SetVector(Ids[4], face.plan.Eye1);
            skin.SetVector(Ids[5], face.plan.Tone);
            skin.SetVector(Ids[8], face.plan.Brow0);
            skin.SetVector(Ids[9], face.plan.Brow1);
            skin.SetVector(Ids[11], face.plan.Mouth);
            face.Settle();
            return face;
        }

        /// <summary>Passage de l'os de la tête au repère droit, d'après la pose de repos du modèle.</summary>
        /// <param name="root">Racine du modèle, déjà tournée face à +Z.</param>
        public static Matrix4x4 Rest(SkinnedMeshRenderer body, Transform head, Transform root)
        {
            Matrix4x4 bind = body.sharedMesh.bindposes[System.Array.IndexOf(body.bones, head)].inverse;
            Matrix4x4 upright = Matrix4x4.Rotate(root.localRotation) * root.worldToLocalMatrix * body.transform.localToWorldMatrix * bind;
            return Matrix4x4.Translate(-(Vector3)upright.GetColumn(3)) * upright;
        }

        private static Vector4 At(float ax, float ay, float bx, float by) => new Vector4(-(ax - 500) * Pixel, 0.12f + (500 - ay) * Pixel, -(bx - 500) * Pixel, 0.12f + (500 - by) * Pixel);

        /// <summary>Humeur de fond.</summary>
        public void Feel(Mood next) => mood = next;

        /// <summary>Mimique passagère, par-dessus l'humeur de fond.</summary>
        public void Flash(Mood next, float seconds)
        {
            brief = next;
            held = seconds;
        }

        /// <summary>Suit un point du monde des yeux.</summary>
        public void Watch(Vector3 point)
        {
            target = point;
            watching = true;
        }

        /// <summary>Pose aussitôt l'expression du moment, sans fondu.</summary>
        public void Settle()
        {
            Express(1);
            Send();
        }

        /// <summary>Axe du regard et haut du crâne, dans le repère de l'os de la tête.</summary>
        public Vector3 Ahead => rest.inverse.MultiplyVector(Vector3.forward).normalized;

        private void OnEnable() => RenderPipelineManager.beginContextRendering += Track;

        private void OnDisable() => RenderPipelineManager.beginContextRendering -= Track;

        /// <summary>Lit la tête juste avant le rendu : la racine a pu bouger depuis la pose des os.</summary>
        private void Track(ScriptableRenderContext context, System.Collections.Generic.List<Camera> cameras) => Send();

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            held -= dt;
            Blink(dt);
            Look(dt);
            Express(Damp(Ease, dt));
        }

        private void Blink(float dt)
        {
            untilBlink -= dt;
            if (untilBlink <= 0)
            {
                blink = 0;
                untilBlink = Random.value < 0.16f ? 0.26f : Random.Range(1.8f, 4.6f);
            }
            if (blink >= 0 && (blink += dt / BlinkTime) >= 1) blink = -1;
        }

        /// <summary>Le regard saute d'un point à l'autre autour de sa cible, comme un vrai.</summary>
        private void Look(float dt)
        {
            untilDrift -= dt;
            if (untilDrift <= 0)
            {
                untilDrift = Random.Range(0.5f, 2.1f);
                if (mood == Mood.Calm && held <= 0 && Random.value < SmileOdds) Flash(Mood.Happy, Random.Range(0.8f, 1.6f));
                drift = Random.value < 0.3f ? new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(-0.3f, 0.25f)) : Random.insideUnitCircle * 0.1f;
            }
            Vector2 goal = drift;
            if (watching)
            {
                Vector3 at = (rest * head.worldToLocalMatrix).MultiplyPoint3x4(target) - new Vector3(0, plan.Eye0.y, 0);
                float ahead = Mathf.Max(0.2f * at.magnitude, at.z);
                goal += Vector2.ClampMagnitude(new Vector2(at.x, at.y) / ahead * 1.5f, MostLook);
            }
            gaze = Vector2.Lerp(gaze, Vector2.ClampMagnitude(goal, 1), Damp(GazeEase, dt));
        }

        private void Express(float k)
        {
            Mood now = held > 0 && mood != Mood.Out ? brief : mood;
            float calm = plan.Frown, open = 0.8f, tight = 0.1f, joy = 0.14f, rise = 0.0008f, grin = 0.0022f, drop = 0, lift = calm;
            switch (now)
            {
                case Mood.Happy: open = 0.88f; tight = 0.15f; joy = 0.75f; rise = 0.0045f; lift = calm + 0.003f; grin = 0.0062f; drop = 0.0035f; break;
                case Mood.Fierce: open = 0.9f; tight = 0.5f; joy = 0; rise = 0.001f; lift = calm * 0.15f - 0.002f; grin = 0.0005f; drop = 0.003f; break;
                case Mood.Pain: open = 0.02f; tight = 0.7f; joy = 0; rise = -0.002f; lift = -0.001f; grin = -0.005f; drop = 0.005f; break;
                case Mood.Out: open = 0; tight = 0; joy = 0; rise = -0.001f; lift = calm + 0.003f; grin = -0.002f; drop = 0.004f; break;
            }
            shown = Mathf.Lerp(shown, open, k);
            squint = Mathf.Lerp(squint, tight, k);
            happy = Mathf.Lerp(happy, joy, k);
            inner = Mathf.Lerp(inner, lift, k);
            outer = Mathf.Lerp(outer, rise, k);
            smile = Mathf.Lerp(smile, grin, k);
            jaw = Mathf.Lerp(jaw, drop, k);
        }

        private void Send()
        {
            if (head == null) return;
            Matrix4x4 m = rest * head.worldToLocalMatrix;
            skin.SetVector(Ids[0], m.GetRow(0));
            skin.SetVector(Ids[1], m.GetRow(1));
            skin.SetVector(Ids[2], m.GetRow(2));
            float lids = blink < 0 ? shown : shown * Mathf.Abs(2 * blink - 1), brow = gaze.y * 0.0022f + (lids - shown) * 0.0012f;
            skin.SetVector(Ids[6], new Vector4(lids, lids, squint, happy));
            skin.SetVector(Ids[7], new Vector4(gaze.x, gaze.y, plan.Lash, plan.Wing));
            skin.SetVector(Ids[10], new Vector4(inner + brow, outer + brow, inner + brow, outer + brow * 1.4f));
            skin.SetVector(Ids[12], new Vector4(smile, smile * 0.8f, jaw, 0));
        }
    }
}
