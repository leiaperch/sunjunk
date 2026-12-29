using System.IO;
using Coop.Game;
using UnityEditor;
using UnityEngine;

namespace Coop.EditorTools
{
    /// <summary>Photographie les champions et le lézard pour les menus.</summary>
    public static class Portraits
    {
        private const int Size = 512, PreyWidth = 640, PreyHeight = 208;
        /// <summary>Direction du soleil : de face, un peu haut, du côté de l'appareil.</summary>
        private static readonly Vector3 Lamp = new Vector3(0.9f, 0.75f, 1);
        private const string Folder = "Assets/Portraits";
        /// <summary>Hauteur visée au-dessus de l'os de la tête et recul, dans l'ordre des champions.</summary>
        private static readonly float[] Lift = { 0.2f, 0.12f, 0.16f, 0.16f, 0.14f, 0.12f, 0.16f, 0.14f }, Reach = { 1.75f, 1.45f, 1.4f, 1.4f, 1.45f, 1.45f, 1.45f, 1.6f };

        public static void Run()
        {
            Bake(AssetDatabase.LoadAssetAtPath<Library>("Assets/Settings/Library.asset"));
            AssetDatabase.SaveAssets();
        }

        public static void Bake(Library look)
        {
            Directory.CreateDirectory(Folder);
            look.portraits = new Texture2D[look.heroes.Length];
            var holder = new GameObject("Studio");
            var mood = new Mood(holder.transform);
            mood.Aim(0, 100, 200);
            holder.GetComponentInChildren<Light>().transform.rotation = Quaternion.LookRotation(-Lamp);
            var camera = new GameObject("Photo").AddComponent<Camera>();
            camera.transform.SetParent(holder.transform);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.fieldOfView = 26;
            camera.nearClipPlane = 0.1f;
            // Le premier rendu sort sans matière tant que ses shaders se compilent : il est refait.
            Shoot(look.heroes[0], camera, 0, $"{Folder}/{(Sim.HeroId)0}.png");
            for (int i = 0; i < look.heroes.Length; i++)
            {
                string path = $"{Folder}/{(Sim.HeroId)i}.png";
                Shoot(look.heroes[i], camera, i, path);
                look.portraits[i] = Import(path);
            }
            look.prey = Prey(look.lizard, camera);
            Object.DestroyImmediate(holder);
            EditorUtility.SetDirty(look);
        }

        private static Texture2D Import(string path)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.mipmapEnabled = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.CompressedLQ;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Le lézard de trois quarts, en bandeau.</summary>
        private static Texture2D Prey(Library.Model model, Camera camera)
        {
            const string path = Folder + "/Lezard.png";
            GameObject go = Object.Instantiate(model.prefab);
            go.transform.rotation = Puppet.Upright * go.transform.rotation;
            Animation anim = go.GetComponentInChildren<Animation>();
            anim.GetClip("repos").SampleAnimation(anim.gameObject, 0.4f);
            foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) r.sharedMaterial = model.body;
            Transform head = null;
            foreach (Transform t in go.GetComponentsInChildren<Transform>()) if (t.name == "tete") head = t;
            Vector3 look = head.position + new Vector3(-0.2f, 0.35f, -0.3f);
            camera.backgroundColor = new Color(1, 0.42f, 0.62f);
            camera.transform.position = look + new Vector3(3.6f, 1.1f, 5.4f);
            camera.transform.LookAt(look);
            Photograph(camera, PreyWidth, PreyHeight, path);
            Object.DestroyImmediate(go);
            return Import(path);
        }

        private static void Shoot(Library.Model model, Camera camera, int i, string path)
        {
            GameObject go = Object.Instantiate(model.prefab);
            go.transform.rotation = Puppet.Upright * go.transform.rotation;
            go.GetComponentInChildren<Animation>().GetClip("repos").SampleAnimation(go.GetComponentInChildren<Animation>().gameObject, 0.4f);
            var skin = new Material(model.body);
            foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.sharedMaterial = r.name == "Arme" ? model.gear : skin;
                r.enabled = r.name != "Arme" && r.name != "Tenue" && r.name != "Linge";
            }
            Face.On(go.transform, (Sim.HeroId)i, skin);
            Transform head = null;
            foreach (Transform t in go.GetComponentsInChildren<Transform>()) if (t.name == "head") head = t;
            Vector3 look = head != null ? head.position + Vector3.up * Lift[i] : Vector3.up * 1.6f;
            camera.backgroundColor = Pointers.Team[i];
            camera.transform.position = look + new Vector3(0.5f, 0.1f, Reach[i]);
            camera.transform.LookAt(look);
            Photograph(camera, Size, Size, path);
            Object.DestroyImmediate(go);
        }

        private static void Photograph(Camera camera, int width, int height, string path)
        {
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            picture.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;
            File.WriteAllBytes(path, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(target);
        }
    }
}
