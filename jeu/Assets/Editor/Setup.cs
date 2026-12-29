using System.Collections.Generic;
using System.IO;
using System.Linq;
using Coop.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Coop.EditorTools
{
    /// <summary>Met le projet en place : réglages, matières, bibliothèque et scène.</summary>
    public static class Setup
    {
        private const string Settings = "Assets/Settings", ScenePath = "Assets/Scenes/Jeu.unity";
        private static readonly string[] Heroes = { "Roz", "Magpie", "Carom", "Drip", "Bumper", "Lido", "Glare", "Mizzle" };

        public static void Run()
        {
            Directory.CreateDirectory(Settings);
            Directory.CreateDirectory("Assets/Scenes");
            Project();
            foreach (string folder in Directory.GetDirectories("Assets/Models"))
            {
                string name = Path.GetFileName(folder);
                foreach (string file in Directory.GetFiles(folder).Where(f => !f.EndsWith(".meta")))
                    AssetDatabase.ImportAsset(file.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
            }
            Library look = Books();
            Portraits.Bake(look);
            Scene(look);
            AssetDatabase.SaveAssets();
            Debug.Log("[Coop] projet en place");
        }

        private static void Project()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.companyName = "Altaxia";
            PlayerSettings.productName = "Sunjunk";
            var file = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            file.FindProperty("activeInputHandler").intValue = 1;
            file.ApplyModifiedPropertiesWithoutUndo();
            UniversalRenderPipelineAsset asset = Load<UniversalRenderPipelineAsset>("Rendu", () =>
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, Settings + "/Rendu-passes.asset");
                ResourceReloader.ReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
                return UniversalRenderPipelineAsset.Create(renderer);
            });
            asset.supportsHDR = false;
            asset.msaaSampleCount = 4;
            asset.shadowDistance = 62;
            asset.shadowCascadeCount = 1;
            asset.supportsCameraDepthTexture = asset.supportsCameraOpaqueTexture = false;
            asset.useSRPBatcher = true;
            asset.mainLightShadowmapResolution = 2048;
            EditorUtility.SetDirty(asset);
            GraphicsSettings.defaultRenderPipeline = asset;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
                QualitySettings.skinWeights = SkinWeights.FourBones;
                QualitySettings.globalTextureMipmapLimit = 0;
            }
        }

        /// <summary>Met à jour les matières et la bibliothèque sans réimporter les modèles.</summary>
        public static void Looks()
        {
            AssetDatabase.Refresh();
            Books();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Texture de données : valeurs lues telles quelles, sans conversion de couleur.</summary>
        private static Texture2D Relief(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.sRGBTexture)
            {
                importer.sRGBTexture = false;
                importer.alphaIsTransparency = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Library Books()
        {
            var look = Load<Library>("Library", ScriptableObject.CreateInstance<Library>);
            look.heroes = Heroes.Select(Model).ToArray();
            look.lizard = Model("Lezard");
            look.cloud = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Nuage/Nuage.fbx");
            look.paint = Paint("Peinture", "Coop/Paint");
            look.sand = Paint("Sable", "Coop/Sand");
            look.water = Paint("Eau", "Coop/Water");
            look.loading = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Ecrans/Chargement.jpg");
            look.homeMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Musique/Accueil.ogg");
            look.huntMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Musique/Chasse.ogg");
            look.poolsMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Musique/Mares.ogg");
            look.yardMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Musique/Casse.ogg");
            look.bossMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Musique/Monstre.ogg");
            look.duelMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Musique/Duel.ogg");
            look.mark = Paint("Marque", "Coop/Mark");
            look.puff = Paint("Bouffee", "Coop/Puff");
            look.puff.enableInstancing = true;
            look.wave = Paint("Onde", "Coop/Wave");
            look.wave.enableInstancing = true;
            look.glow = Paint("Halo", "Coop/Glow");
            look.streak = Paint("Trait", "Coop/Glow");
            look.streak.SetFloat("_Streak", 1);
            look.streak.SetFloat("_Core", 1);
            look.streak.SetFloat("_Pull", 0.8f);
            look.energy = Paint("Energie", "Coop/Energy");
            look.smoke = Paint("Fumee", "Coop/Smoke");
            look.smoke.SetTexture("_MainTex", Relief("Assets/Textures/Fumee.png"));
            look.liquid = Paint("Liquide", "Coop/Liquid");
            look.scorch = Paint("Brulure", "Coop/Scorch");
            look.puddle = Paint("Flaque", "Coop/Puddle");
            look.trail = Paint("Trainee", "Coop/Trail");
            foreach (Material m in new[] { look.glow, look.streak, look.energy, look.smoke, look.liquid }) m.enableInstancing = true;
            look.title = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Bungee.ttf");
            look.body = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Barlow-SemiBold.ttf");
            look.strong = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Barlow-ExtraBold.ttf");
            EditorUtility.SetDirty(look);
            return look;
        }

        private static Library.Model Model(string name)
        {
            string folder = "Assets/Models/" + name;
            ModelImport.Clip[] fires = ModelImport.ReadClips(folder).clips.Where(c => c.fire > 0).ToArray();
            return new Library.Model
            {
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{name}.fbx"),
                body = Skin(folder, name, "corps"), gear = Skin(folder, name, "arme"), costume = Skin(folder, name, "tenue"), linen = Skin(folder, name, "linge"),
                fireClips = fires.Select(c => c.name).ToArray(), fireTimes = fires.Select(c => c.fire).ToArray(),
            };
        }

        private static Material Skin(string folder, string name, string part)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{name}-{part}.jpg");
            if (texture == null) return null;
            Material m = Paint($"{name}-{part}", "Coop/Paint");
            m.SetTexture("_BaseMap", texture);
            if (name == "Lezard") return m;
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{name}-{(part == "corps" ? "relief" : part + "-relief")}.jpg"));
            m.EnableKeyword("COOP_RELIEF");
            return m;
        }

        private static Material Paint(string name, string shader)
        {
            Material m = Load(name, () => new Material(Shader.Find(shader)), ".mat");
            m.shader = Shader.Find(shader);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static T Load<T>(string name, System.Func<T> make, string kind = ".asset") where T : Object
        {
            string path = $"{Settings}/{name}{kind}";
            var found = AssetDatabase.LoadAssetAtPath<T>(path);
            if (found != null) return found;
            T made = make();
            AssetDatabase.CreateAsset(made, path);
            return made;
        }

        private static void Scene(Library look)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var eye = new GameObject("Caméra") { tag = "MainCamera" };
            var camera = eye.AddComponent<Camera>();
            eye.AddComponent<AudioListener>();
            var extra = eye.AddComponent<UniversalAdditionalCameraData>();
            extra.renderPostProcessing = false;
            extra.antialiasing = AntialiasingMode.None;
            var game = new GameObject("Jeu").AddComponent<Game.Game>();
            game.Prepare(look, camera);
            EditorUtility.SetDirty(game);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
