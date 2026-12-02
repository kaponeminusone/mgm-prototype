#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace MM.EditorTools
{
    /// <summary>
    /// Paso 1 de la configuración: agrega los paquetes del proyecto.
    /// Uso en batch: Unity.exe -batchmode -projectPath kiosk-unity -executeMethod MM.EditorTools.PackageSetup.Run
    /// </summary>
    public static class PackageSetup
    {
        static readonly string[] Packages =
        {
            "com.unity.render-pipelines.universal",
            "com.unity.inputsystem",
            "com.unity.ugui",
            "com.unity.test-framework",
            "com.unity.nuget.newtonsoft-json",
            "com.unity.cloud.gltfast",
            "https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.3.0",
        };

        static AddAndRemoveRequest _req;

        [MenuItem("MM/Setup/1. Instalar paquetes")]
        public static void Run()
        {
            Debug.Log("[MM] Agregando paquetes...");
            _req = Client.AddAndRemove(Packages, null);
            EditorApplication.update += Poll;
        }

        static void Poll()
        {
            if (_req == null || !_req.IsCompleted) return;
            EditorApplication.update -= Poll;
            if (_req.Status == StatusCode.Success)
            {
                foreach (var p in _req.Result) Debug.Log($"[MM] paquete: {p.name} {p.version}");
                Debug.Log("[MM] PAQUETES OK");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"[MM] Error de paquetes: {_req.Error?.message}");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }
    }
}
#endif
