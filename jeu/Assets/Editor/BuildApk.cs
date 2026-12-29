using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Coop.EditorTools
{
    /// <summary>Construit l'APK de test : Unity -batchmode -quit -buildTarget Android -executeMethod Coop.EditorTools.BuildApk.Run.</summary>
    public static class BuildApk
    {
        private const string Output = "Builds/Sunjunk.apk", ApplicationId = "com.altaxia.sunjunk";
        private const int MinSdk = 24, TargetSdk = 36;

        public static void Run()
        {
            Configure();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Models" }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            KeepShaders("UI/Default", "Sprites/Default");
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            BuildSummary summary = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Jeu.unity" },
                locationPathName = Output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
            }).summary;
            Debug.Log($"[Coop] {summary.result}, {summary.totalErrors} erreurs, {summary.outputPath}");
            if (summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        private static void Configure()
        {
            NamedBuildTarget android = NamedBuildTarget.Android;
            PlayerSettings.productName = "Sunjunk";
            PlayerSettings.SetApplicationIdentifier(android, ApplicationId);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            Slim(android);
            PlayerSettings.Android.minifyRelease = true;
            // La partie en ligne ouvre un WebSocket, y compris en ws:// vers un serveur de la maison.
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)MinSdk;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)TargetSdk;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Ecrans/Icone.png") }, IconKind.Any);
            // Le jeu a son propre écran de chargement.
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            EditorUserBuildSettings.buildAppBundle = false;
        }

        /// <summary>Retire le code inutilisé ; Assets/link.xml garde ce qui est appelé par réflexion.</summary>
        internal static void Slim(NamedBuildTarget target)
        {
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.High);
            PlayerSettings.SetIl2CppCodeGeneration(target, Il2CppCodeGeneration.OptimizeSize);
        }

        /// <summary>L'interface naît à l'exécution : rien dans la scène ne retient ses shaders.</summary>
        private static void KeepShaders(params string[] names)
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            SerializedProperty list = settings.FindProperty("m_AlwaysIncludedShaders");
            foreach (string name in names)
            {
                Shader shader = Shader.Find(name);
                if (shader == null) throw new InvalidOperationException("Shader introuvable : " + name);
                bool present = false;
                for (int i = 0; i < list.arraySize; i++) present |= list.GetArrayElementAtIndex(i).objectReferenceValue == shader;
                if (present) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
