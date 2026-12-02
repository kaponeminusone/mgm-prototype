#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MM.EditorTools
{
    /// <summary>
    /// Paso 2: URP "Kiosco", ajustes del reproductor, escena principal y builds.
    /// Batch: -executeMethod MM.EditorTools.ProjectConfigure.ConfigureAndBuildAll
    /// </summary>
    public static class ProjectConfigure
    {
        const string SettingsDir = "Assets/MM/Settings";
        const string ScenePath = "Assets/MM/Scenes/Kiosk.unity";
        // Las builds van fuera del disco C (casi lleno). MM_BUILD_ROOT la cambia; sin D: se usa Builds/ del proyecto.
        public static string BuildRoot =>
            System.Environment.GetEnvironmentVariable("MM_BUILD_ROOT") is { Length: > 0 } r ? r
            : Directory.Exists("D:/") ? "D:/MGM-Builds" : "Builds";
        public static string BuildWin => $"{BuildRoot}/Win/MagicMirror.exe";
        public static string BuildLinux => $"{BuildRoot}/Linux/MagicMirror.x86_64";

        [MenuItem("MM/Setup/2. Configurar proyecto")]
        public static void Configure()
        {
            Directory.CreateDirectory(SettingsDir);
            Directory.CreateDirectory("Assets/MM/Scenes");
            Directory.CreateDirectory("Assets/StreamingAssets");

            // --- URP recortado para GPUs Intel pequeñas ---
            var rdPath = $"{SettingsDir}/URP-Kiosk-Renderer.asset";
            var rpPath = $"{SettingsDir}/URP-Kiosk.asset";
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rdPath);
            if (rd == null)
            {
                rd = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rd, rdPath);
            }
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rpPath);
            if (rp == null)
            {
                rp = UniversalRenderPipelineAsset.Create(rd);
                AssetDatabase.CreateAsset(rp, rpPath);
            }
            var so = new SerializedObject(rp);
            SetBool(so, "m_SupportsHDR", false);
            SetInt(so, "m_MSAA", 1);
            SetFloat(so, "m_RenderScale", 1f);
            SetBool(so, "m_MainLightShadowsSupported", false);
            SetBool(so, "m_AdditionalLightShadowsSupported", false);
            SetBool(so, "m_RequireDepthTexture", false);
            SetBool(so, "m_RequireOpaqueTexture", false);
            so.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = rp;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = null; // usar el por defecto
            }

            // --- Reproductor ---
            PlayerSettings.companyName = "MagicMirror";
            PlayerSettings.productName = "MagicMirror";
            PlayerSettings.defaultScreenWidth = 1080;
            PlayerSettings.defaultScreenHeight = 1920;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64,
                new[] { GraphicsDeviceType.OpenGLCore, GraphicsDeviceType.Vulkan });
            var ps = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
            SetInt(ps, "activeInputHandler", 2); // ambos: Input System + Input Manager
            ps.ApplyModifiedPropertiesWithoutUndo();

            // --- Config por defecto ---
            var cfgPath = "Assets/StreamingAssets/kiosk.json";
            if (!File.Exists(cfgPath)) File.WriteAllText(cfgPath, new MM.KioskConfig().ToJson());

            // --- Escena principal ---
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 9.6f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                camGo.transform.position = new Vector3(0, 0, -10);
                new GameObject("KioskApp").AddComponent<MM.KioskApp>();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            SetupUI();
            AssetDatabase.SaveAssets();
            Debug.Log("[MM] CONFIGURACION OK");
        }

        /// <summary>Tema por defecto de UI Toolkit + PanelSettings 1080×1920 en Resources/UI.</summary>
        [MenuItem("MM/Setup/3. Configurar UI")]
        public static void SetupUI()
        {
            const string dir = "Assets/MM/Resources/UI";
            Directory.CreateDirectory(dir);
            var tssPath = $"{dir}/MMTheme.tss";
            if (!File.Exists(tssPath))
            {
                File.WriteAllText(tssPath, "@import url(\"unity-theme://default\");\n");
                AssetDatabase.ImportAsset(tssPath);
            }
            var psPath = $"{dir}/MMPanel.asset";
            var ps = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.PanelSettings>(psPath);
            if (ps == null)
            {
                ps = ScriptableObject.CreateInstance<UnityEngine.UIElements.PanelSettings>();
                AssetDatabase.CreateAsset(ps, psPath);
            }
            ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.ThemeStyleSheet>(tssPath);
            ps.scaleMode = UnityEngine.UIElements.PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1080, 1920);
            ps.screenMatchMode = UnityEngine.UIElements.PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 1f;
            ps.sortingOrder = 10;
            EditorUtility.SetDirty(ps);
            AssetDatabase.SaveAssets();
            Debug.Log($"[MM] UI OK · tema {(ps.themeStyleSheet != null ? "sí" : "NO")}");
        }

        [MenuItem("MM/Build/Windows")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, BuildWin);

        [MenuItem("MM/Build/Linux")]
        public static void BuildLinuxPlayer() => Build(BuildTarget.StandaloneLinux64, BuildLinux);

        public static void ConfigureAndBuildAll()
        {
            Configure();
            BuildWindows();
            BuildLinuxPlayer();
        }

        public static void ConfigureAndBuildWindows()
        {
            Configure();
            BuildWindows();
        }

        static void Build(BuildTarget target, string path)
        {
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            Debug.Log($"[MM] BUILD {target} → {path}: {s.result} · {s.totalSize / (1024 * 1024)} MB · {s.totalTime.TotalSeconds:0} s · errores {s.totalErrors}");
            if (s.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(2);
        }

        static void SetBool(SerializedObject so, string n, bool v) { var p = so.FindProperty(n); if (p != null) p.boolValue = v; else Debug.LogWarning($"[MM] sin propiedad {n}"); }
        static void SetInt(SerializedObject so, string n, int v) { var p = so.FindProperty(n); if (p != null) p.intValue = v; else Debug.LogWarning($"[MM] sin propiedad {n}"); }
        static void SetFloat(SerializedObject so, string n, float v) { var p = so.FindProperty(n); if (p != null) p.floatValue = v; else Debug.LogWarning($"[MM] sin propiedad {n}"); }
    }
}
#endif
