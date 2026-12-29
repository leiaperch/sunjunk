using System.IO;
using Coop.Game;
using UnityEditor;
using UnityEngine;

namespace Coop.EditorTools
{
    /// <summary>Photographie chaque visage de face, à plat, pour relever les yeux, les sourcils et la bouche. -coopOut dossier.</summary>
    public static class FaceBoard
    {
        private const int Size = 1000;
        /// <summary>Demi-côté du cadre, en mètres, et hauteur de son centre au-dessus de l'os de la tête.</summary>
        private const float Half = 0.2f, Lift = 0.12f;

        public static void Run()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            string folder = args[System.Array.IndexOf(args, "-coopOut") + 1];
            Directory.CreateDirectory(folder);
            Library look = AssetDatabase.LoadAssetAtPath<Library>("Assets/Settings/Library.asset");
            var holder = new GameObject("Studio");
            var mood = new Mood(holder.transform);
            mood.Aim(0, 100, 200);
            var camera = new GameObject("Photo").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.orthographic = true;
            camera.orthographicSize = Half;
            camera.nearClipPlane = 0.01f;
            for (int i = -1; i < look.heroes.Length; i++)
            {
                Library.Model model = look.heroes[Mathf.Max(0, i)];
                GameObject go = Object.Instantiate(model.prefab);
                go.transform.rotation = Puppet.Upright * go.transform.rotation;
                SkinnedMeshRenderer body = null;
                foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    r.enabled = r.name != "Arme" && r.name != "Tenue" && r.name != "Linge";
                    r.sharedMaterial = new Material(model.body);
                    if (r.enabled && (body == null || r.sharedMesh.vertexCount > body.sharedMesh.vertexCount)) body = r;
                }
                Transform head = System.Array.Find(go.GetComponentsInChildren<Transform>(), t => t.name == "head");
                Matrix4x4 rest = Face.Rest(body, head, go.transform);
                if (System.Array.IndexOf(args, "-coopEyes") >= 0) Face.On(go.transform, (Sim.HeroId)Mathf.Max(0, i), body.sharedMaterial).Settle();
                Matrix4x4 toWorld = (rest * head.worldToLocalMatrix).inverse;
                Vector3 ahead = toWorld.MultiplyVector(Vector3.forward).normalized, up = toWorld.MultiplyVector(Vector3.up).normalized, look0 = toWorld.MultiplyPoint(new Vector3(0, Lift, 0));
                Dump(body, rest * head.worldToLocalMatrix, Path.Combine(folder, $"{(Sim.HeroId)Mathf.Max(0, i)}.txt"));
                float scale = toWorld.MultiplyVector(Vector3.up).magnitude;
                camera.orthographicSize = Half * scale;
                camera.transform.SetPositionAndRotation(look0 + ahead * 0.8f, Quaternion.LookRotation(-ahead, up));
                holder.GetComponentInChildren<Light>().transform.rotation = Quaternion.LookRotation(-(ahead * 1.2f + up * 0.8f));
                Debug.Log($"[Visage] {(Sim.HeroId)Mathf.Max(0, i)} {body.name} sommets {body.sharedMesh.vertexCount} échelle {scale:0.000} tête {head.position}");
                Shot(camera, Path.Combine(folder, $"{(Sim.HeroId)Mathf.Max(0, i)}.png"));
                Object.DestroyImmediate(go);
            }
            EditorApplication.Exit(0);
        }

        /// <summary>Triangles de la tête : coordonnées de texture et place dans le repère du visage, un sommet par ligne.</summary>
        private static void Dump(SkinnedMeshRenderer body, Matrix4x4 toFace, string path)
        {
            var still = new Mesh();
            body.BakeMesh(still, true);
            Vector3[] places = still.vertices;
            Vector2[] uv = still.uv;
            Matrix4x4 m = toFace * body.transform.localToWorldMatrix;
            for (int k = 0; k < places.Length; k++) places[k] = m.MultiplyPoint(places[k]);
            using var file = new StreamWriter(path);
            int[] order = still.triangles;
            for (int k = 0; k < order.Length; k += 3)
            {
                if (places[order[k]].y < -0.12f) continue;
                for (int j = 0; j < 3; j++)
                {
                    Vector3 p = places[order[k + j]];
                    file.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} {1} {2} {3} {4}", uv[order[k + j]].x, uv[order[k + j]].y, p.x, p.y, p.z));
                }
            }
            Object.DestroyImmediate(still);
        }

        private static void Shot(Camera camera, string path)
        {
            var target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            RenderTexture.active = null;
            camera.targetTexture = null;
            File.WriteAllBytes(path, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(target);
        }
    }
}
