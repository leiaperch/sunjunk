using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Coop.EditorTools
{
    /// <summary>Importe les personnages : clips découpés d'après clips.json, textures compressées pour le téléphone.</summary>
    public sealed class ModelImport : AssetPostprocessor
    {
        private const string Root = "Assets/Models/", Pictures = "Assets/Ecrans/", Songs = "Assets/Musique/";
        private const string Faces = "Assets/Portraits/";
        private const float StillError = 1e-5f;

        /// <summary>À augmenter à chaque changement de réglage, pour relancer l'import.</summary>
        public override uint GetVersion() => 16;

        [Serializable] public sealed class Clip { public string name; public int first, last; public bool loop; public float fire; }
        [Serializable] public sealed class ClipFile { public int fps; public Clip[] clips; }

        public static ClipFile ReadClips(string folder) => JsonUtility.FromJson<ClipFile>(File.ReadAllText(Path.Combine(folder, "clips.json")));

        /// <summary>Musiques gardées compressées en mémoire : deux minutes de son décompressées pèseraient une vingtaine de Mo.</summary>
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Songs)) return;
            var importer = (AudioImporter)assetImporter;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.28f;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = true;
        }

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root)) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Legacy;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import;
            bool relief = File.Exists(assetPath.Replace(".fbx", "-relief.jpg"));
            // MikkTSpace coupe un tiers de sommets en plus pour la même image.
            importer.importTangents = relief ? ModelImporterTangents.CalculateLegacy : ModelImporterTangents.None;
            importer.importBlendShapes = false;
            importer.importCameras = importer.importLights = false;
            importer.isReadable = true; // BakeMesh pour les morceaux cassés
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.animationCompression = ModelImporterAnimationCompression.KeyframeReductionAndCompression;
            importer.animationRotationError = 0.25f;
            importer.animationPositionError = 0.1f;
            importer.animationScaleError = 0.5f;
        }

        /// <summary>Seul le corps porte une texture de relief : les autres pièces se passent de tangentes.</summary>
        private void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(Root) || !File.Exists(assetPath.Replace(".fbx", "-relief.jpg"))) return;
            foreach (SkinnedMeshRenderer skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skin.sharedMesh == null || skin.sharedMesh.name == "Corps") continue;
                skin.sharedMesh.tangents = null;
                MeshUtility.SetMeshCompression(skin.sharedMesh, ModelImporterMeshCompression.High);
            }
        }

        private void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Root)) return;
            var importer = (ModelImporter)assetImporter;
            ClipFile file = ReadClips(Path.GetDirectoryName(assetPath));
            var takes = importer.defaultClipAnimations;
            if (takes.Length == 0) return;
            var clips = new ModelImporterClipAnimation[file.clips.Length];
            for (int i = 0; i < clips.Length; i++)
            {
                Clip c = file.clips[i];
                clips[i] = new ModelImporterClipAnimation
                {
                    name = c.name, takeName = takes[0].takeName, firstFrame = c.first, lastFrame = c.last,
                    loopTime = c.loop, wrapMode = c.loop ? WrapMode.Loop : WrapMode.ClampForever,
                };
            }
            importer.clipAnimations = clips;
        }

        /// <summary>Un os immobile garde une clé par image à cause du bruit d'arrondi : deux clés suffisent.</summary>
        private void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (!assetPath.StartsWith(Root)) return;
            var bindings = new List<EditorCurveBinding>();
            var curves = new List<AnimationCurve>();
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
            {
                if (binding.propertyName.StartsWith("m_LocalRotation")) continue;
                Keyframe[] keys = AnimationUtility.GetEditorCurve(clip, binding).keys;
                if (keys.Length <= 2 || !Still(keys)) continue;
                bindings.Add(binding);
                curves.Add(AnimationCurve.Constant(keys[0].time, keys[keys.Length - 1].time, keys[0].value));
            }
            if (bindings.Count > 0) AnimationUtility.SetEditorCurves(clip, bindings.ToArray(), curves.ToArray());
        }

        private static bool Still(Keyframe[] keys)
        {
            foreach (Keyframe key in keys)
                if (Mathf.Abs(key.value - keys[0].value) > StillError) return false;
            return true;
        }

        private void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            if (assetPath.StartsWith(Pictures))
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = "Android", overridden = true, maxTextureSize = 2048,
                    format = TextureImporterFormat.ASTC_10x10,
                });
                return;
            }
            if (assetPath.StartsWith(Faces))
            {
                // Avec ses niveaux de détail, une image qui n'est pas une puissance de deux reste non compressée.
                if (assetPath.EndsWith("Lezard.png")) importer.mipmapEnabled = false;
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = "Android", overridden = true, maxTextureSize = 2048,
                    format = TextureImporterFormat.ASTC_10x10,
                });
                return;
            }
            if (!assetPath.StartsWith(Root)) return;
            bool relief = assetPath.EndsWith("-relief.jpg");
            if (relief) importer.textureType = TextureImporterType.NormalMap;
            // Le relief suit la définition de la couleur : au-delà, il alourdit l'APK sans se voir.
            int size = relief ? 1024 : 2048;
            importer.maxTextureSize = size;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true, maxTextureSize = size,
                format = relief ? TextureImporterFormat.ASTC_12x12 : Coarse(assetPath) ? TextureImporterFormat.ASTC_10x10 : TextureImporterFormat.ASTC_8x8,
            });
        }

        // Le corps du lézard fait 2048 pixels ; armes et vêtements restent petits à l'écran.
        private static bool Coarse(string path) => path.Contains("Lezard-corps") || path.Contains("-arme.") || path.Contains("-linge.") || path.Contains("-tenue.");
    }
}
