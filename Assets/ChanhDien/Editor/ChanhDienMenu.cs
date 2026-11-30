using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ChanhDien.EditorTools
{
    public static class ChanhDienMenu
    {
        const string ScenePath = "Assets/ChanhDien/ChanhDien.unity";

        [MenuItem("Tools/Chanh Dien/Tao va mo Scene Chanh Dien")]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.02f, 0.02f);
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();

            var root = new GameObject("ChanhDien");
            root.AddComponent<ChanhDienController>();
            root.AddComponent<TikTokBridgeClient>();
            root.AddComponent<KeyboardSimulator>();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);

            var list = EditorBuildSettings.scenes.ToList();
            if (!list.Any(s => s.path == ScenePath))
            {
                list.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = list.ToArray();
            }
            Debug.Log("[ChanhDien] Da tao " + ScenePath + ". Bam Play, dat Game view 1080x1920 (9:16). Phim 1-6 de thu su kien.");
        }
    }
}
