using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FPVSim.PicoTools
{
    /// <summary>
    /// PicoFPV project setup and APK build (Unity 2022.3, PICO 4). The XR side (PICO loader, URP asset,
    /// input settings) comes ready from MrSaber's project and is not touched here. Batch mode:
    ///   Unity.exe -batchmode -projectPath . -executeMethod FPVSim.PicoTools.PicoSetup.BuildFromCommandLine -quit
    /// The game code itself comes from QuestFPV through Tools/sync_from_quest.py.
    /// </summary>
    public static class PicoSetup
    {
        const string Root = "Assets/FPVSim";
        const string ResDir = Root + "/Resources/FPV";
        const string ScenePath = Root + "/Scenes/Main.unity";
        const string BuildsDir = "Builds";
        static string ApkPath => BuildsDir + "/PicoFPV-" + PlayerSettings.bundleVersion + ".apk";

        [MenuItem("FPV/1. Projekt einrichten (PICO 4)", priority = 1)]
        public static void Setup()
        {
            EnsureFolders();
            ConfigurePlayer();
            CreateMaterials();
            CreateScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[FPV] PICO-Setup fertig.");
        }

        [MenuItem("FPV/2. APK bauen", priority = 2)]
        public static void BuildApk() { Build(); }

        public static void BuildFromCommandLine()
        {
            bool ok = false;
            try { Setup(); ok = Build(); }
            catch (Exception e) { Debug.LogError("[FPV] " + e); }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static void EnsureFolders()
        {
            foreach (var d in new[] { Root + "/Resources", ResDir, Root + "/Scenes" })
            {
                if (AssetDatabase.IsValidFolder(d)) continue;
                AssetDatabase.CreateFolder(Path.GetDirectoryName(d).Replace('\\', '/'), Path.GetFileName(d));
            }
        }

        static void ConfigurePlayer()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.companyName = "FPVSim";
            PlayerSettings.productName = "Pico FPV";
            PlayerSettings.SetApplicationIdentifier(android, "com.fpvsim.pico");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.forceInternetPermission = true;   // multiplayer (UDP); nothing else uses the net
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SplashScreen.show = false;
            // Unity 2022 Personal shows its splash anyway: at least calm and clean - black, light logo, no zoom
            // animation or blurred overlay (that zoom and blur looked like a bad photocopy on the PICO)
            PlayerSettings.SplashScreen.backgroundColor = Color.black;
            PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.LightOnDark;
            PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;
            PlayerSettings.SplashScreen.overlayOpacity = 0f;
            PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.UnityLogoBelow;
            ApplyAppIcon();
            PlayerSettings.runInBackground = true;
            PlayerSettings.gcIncremental = false;
        }

        /// <summary>Own app icon (Assets/FPVSim/Branding/AppIcon.png) instead of the Unity default, for every platform.</summary>
        static void ApplyAppIcon()
        {
            const string path = "Assets/FPVSim/Branding/AppIcon.png";
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) { Debug.LogWarning("[FPV] App-Icon fehlt: " + path); return; }
            if (imp.textureType != TextureImporterType.Default || imp.mipmapEnabled || imp.textureCompression != TextureImporterCompression.Uncompressed || imp.maxTextureSize != 1024)
            {
                imp.textureType = TextureImporterType.Default;
                imp.mipmapEnabled = false;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.maxTextureSize = 1024;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (icon == null) return;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            // Android ignores the default icon once its own icon slots exist - they were empty, so the APK kept Unity's
            // icon. The adaptive icon (the only Android kind in Unity 6): the icon as its background, an empty foreground.
            var clear = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/FPVSim/Branding/AppIconForeground.png");
            var android = NamedBuildTarget.Android;
            var adaptive = PlayerSettings.GetPlatformIcons(android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
            foreach (var ic in adaptive) ic.SetTextures(icon, clear != null ? clear : icon);
            PlayerSettings.SetPlatformIcons(android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, adaptive);
        }

        static Material MakeMat(string name, string shaderName, Action<Material> setup = null)
        {
            string path = ResDir + "/" + name + ".mat";
            var shader = Shader.Find(shaderName);
            if (shader == null) { Debug.LogError("[FPV] Shader fehlt: " + shaderName); return null; }
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader) { name = name }; setup?.Invoke(m); AssetDatabase.CreateAsset(m, path); }
            else if (m.shader != shader) { m.shader = shader; setup?.Invoke(m); EditorUtility.SetDirty(m); }
            return m;
        }

        // same list as QuestFPV's ProjectSetup (the materials come over with the sync; this only repairs shader links)
        static void CreateMaterials()
        {
            MakeMat("TMPWorld", "TextMeshPro/Mobile/Distance Field");
            MakeMat("TMPWorldOutline", "TextMeshPro/Mobile/Distance Field", m => m.EnableKeyword("OUTLINE_ON"));
            MakeMat("TMPOverlay", "TextMeshPro/Mobile/Distance Field Overlay");
            MakeMat("TMPOverlayOutline", "TextMeshPro/Mobile/Distance Field Overlay", m => m.EnableKeyword("OUTLINE_ON"));
            MakeMat("Lit", "Universal Render Pipeline/Simple Lit", m => { m.SetColor("_BaseColor", Color.white); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.2f); });
            MakeMat("Unlit", "FPV/Unlit");
            MakeMat("Transparent", "FPV/UnlitTransparent");
            MakeMat("Additive", "FPV/UnlitAdditive");
            MakeMat("Smoke", "FPV/Smoke");
            MakeMat("MRSurface", "FPV/MRSurface");
            MakeMat("UIOverlay", "FPV/UIOverlay");
            MakeMat("XRay", "FPV/XRayOutline");
            MakeMat("Grid", "FPV/Grid");
            MakeMat("Blueprint", "FPV/Blueprint");
            MakeMat("VoxelBlueprint", "FPV/VoxelBlueprint");
            MakeMat("VaporwaveSky", "Skybox/VaporwaveGrid");
            MakeMat("CloudVoidSky", "Skybox/CloudVoid");
            MakeMat("CloudGen", "Hidden/FPV/CloudGen");
            MakeMat("StereoScreen", "FPV/StereoScreen");
            MakeMat("Skybox", "Skybox/Procedural");
        }

        static void CreateScene()
        {
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("FPV Game").AddComponent<FpvGame>();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            if (!Application.isBatchMode && SceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
        }

        static bool Build()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            Directory.CreateDirectory(BuildsDir);
            // Named after the QuestFPV state the code was synced from (Tools/quest_version.txt, written by the sync):
            // fpv114 on both headsets. Another PICO build of the same state: fpv114.1, .2, ...
            // versionCode = quest code * 100 + n, so every build installs over the previous one.
            string questVer = "fpv0"; int questCode = 0;
            try
            {
                var parts = File.ReadAllText("Tools/quest_version.txt").Trim().Split(' ');
                questVer = parts[0]; questCode = int.Parse(parts[1]);
            }
            catch (Exception e) { Debug.LogWarning("[FPV] Tools/quest_version.txt fehlt (erst syncen): " + e.Message); }
            int prev = PlayerSettings.Android.bundleVersionCode;
            int n = prev / 100 == questCode ? prev % 100 + 1 : 0;
            int code = questCode * 100 + n;
            if (code <= prev) code = prev + 1;
            PlayerSettings.Android.bundleVersionCode = code;
            PlayerSettings.bundleVersion = n == 0 ? questVer : questVer + "." + n;
            AssetDatabase.SaveAssets();
            EditorUserBuildSettings.buildAppBundle = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = ApkPath,
                target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android, options = BuildOptions.None
            });
            bool ok = report.summary.result == BuildResult.Succeeded && File.Exists(ApkPath);
            if (!ok) { Debug.LogError("[FPV] Build fehlgeschlagen: " + report.summary.result + " (" + report.summary.totalErrors + " Fehler)"); return false; }
            Debug.Log("[FPV] APK gebaut: " + Path.GetFullPath(ApkPath) + " (" + new FileInfo(ApkPath).Length / (1024 * 1024) + " MB, versionCode " + code + ")");
            foreach (var f in Directory.GetFiles(BuildsDir, "*.apk"))
                if (Path.GetFullPath(f) != Path.GetFullPath(ApkPath)) File.Delete(f);   // only the newest stays
            if (Environment.GetEnvironmentVariable("PICOFPV_NO_PUSH") != "1") Push(Path.GetFullPath(ApkPath));
            return true;
        }

        /// <summary>Copies the APK into the Download folder of a USB-connected PICO (MTP, no ADB). None connected is fine.</summary>
        /// <summary>Runs the copy script and waits at most 5 min: the output is read asynchronously, so the timeout
        /// really works (a blocking ReadToEnd waited for the script's end, however long it hung).</summary>
        static string RunScript(System.Diagnostics.Process p, out int exit)
        {
            var sb = new System.Text.StringBuilder();
            p.OutputDataReceived += (_, e) => { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); };
            p.BeginOutputReadLine();
            if (!p.WaitForExit(5 * 60 * 1000)) { try { p.Kill(); } catch (Exception) { } exit = -1; }
            else { p.WaitForExit(); exit = p.ExitCode; }   // the second wait lets the last output lines arrive
            p.Dispose();
            lock (sb) return sb.ToString();
        }

        static void Push(string apk)
        {
            string script = Path.GetFullPath("Tools/PushApkToPico.ps1");
            if (Application.platform != RuntimePlatform.WindowsEditor || !File.Exists(script)) return;
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo("powershell.exe",
                    "-NoProfile -ExecutionPolicy Bypass -File \"" + script + "\" -ApkPath \"" + apk + "\"")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
                var p = System.Diagnostics.Process.Start(psi);
                if (p == null) return;
                string output = RunScript(p, out int exit);
                Debug.Log("[FPV] APK auf PICO kopieren (exit " + exit + "):\n" + output);
            }
            catch (Exception e) { Debug.LogWarning("[FPV] Push auf PICO übersprungen: " + e.Message); }
        }
    }
}
