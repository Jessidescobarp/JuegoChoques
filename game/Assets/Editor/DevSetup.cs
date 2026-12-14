using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace JuegoChoques.EditorTools
{
    /// <summary>Ajustes de desarrollo: permite HTTP local y entra en Play si existe Temp/play.request.</summary>
    [InitializeOnLoad]
    static class DevSetup
    {
        const string PlayRequest = "Temp/play.request";

        static DevSetup()
        {
            EditorApplication.delayCall += AllowHttp;
            EditorApplication.update += CheckPlayRequest;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        static void AllowHttp()
        {
            Debug.Log($"[DevSetup] HTTP antes: {PlayerSettings.insecureHttpOption}");
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
            AssetDatabase.SaveAssets();
        }

        static void CheckPlayRequest()
        {
            if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(PlayRequest)) return;
            File.Delete(PlayRequest);
            EditorApplication.isPlaying = true;
        }

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            Debug.Log($"[DevSetup] {state}");
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            var request = UnityWebRequest.Get("http://localhost:5080/leaderboard");
            request.SendWebRequest().completed += _ =>
            {
                Debug.Log($"[DevSetup] API: {request.result} {request.responseCode} {request.error}");
                request.Dispose();
            };
        }
    }
}
