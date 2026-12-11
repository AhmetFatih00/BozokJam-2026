using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using KullerinYolu.Bootstrap;
using KullerinYolu.Chapters;
using KullerinYolu.Choices;
using KullerinYolu.Core;
using KullerinYolu.Soldiers;

namespace KullerinYolu.Editor
{
    public static class KullerinYoluSetupTool
    {
        private const string ChaptersFolder = "Assets/ScriptableObjects/Chapters";
        private const string ChoicesFolder = "Assets/ScriptableObjects/Choices";
        private const string SoldiersFolder = "Assets/ScriptableObjects/Soldiers";
        private const string MainScenePath = "Assets/Scenes/KullerinYolu_Main.unity";

        [MenuItem("Küllerin Yolu/1. Tüm Bölümleri ve Seçimleri Oluştur (ScriptableObjects)")]
        public static void GenerateAllScriptableObjects()
        {
            EnsureFolder("Assets/ScriptableObjects");
            EnsureFolder(ChaptersFolder);
            EnsureFolder(ChoicesFolder);
            EnsureFolder(SoldiersFolder);

            List<ChapterData> chapters = ChapterCatalog.CreateDefaultChapters();
            for (int i = 0; i < chapters.Count; i++)
            {
                ChapterData ch = chapters[i];
                string assetPath = $"{ChaptersFolder}/{i:00}_{ch.Id}.asset";
                SaveOrReplaceAsset(ch, assetPath);
            }

            List<ChoiceEventData> choices = ChoiceCatalog.CreateDefaultChoices();
            for (int i = 0; i < choices.Count; i++)
            {
                ChoiceEventData c = choices[i];
                string assetPath = $"{ChoicesFolder}/{c.ChoiceId}.asset";
                SaveOrReplaceAsset(c, assetPath);
            }

            SaveOrReplaceAsset(
                SoldierData.CreateRuntimePreset("Sadık Muhafız", SoldierBehaviorState.Neutral, 0.85f, 0.75f),
                $"{SoldiersFolder}/Soldier_Loyal.asset");
            SaveOrReplaceAsset(
                SoldierData.CreateRuntimePreset("Korkmuş Asker", SoldierBehaviorState.Neutral, 0.25f, 0.20f),
                $"{SoldiersFolder}/Soldier_Fearful.asset");
            SaveOrReplaceAsset(
                SoldierData.CreateRuntimePreset("Hain Yoldaş", SoldierBehaviorState.Neutral, 0.10f, 0.20f),
                $"{SoldiersFolder}/Soldier_Betrayer.asset");
            SaveOrReplaceAsset(
                SoldierData.CreateRuntimePreset("Fedakâr Kıdemli", SoldierBehaviorState.Ally, 1.0f, 1.0f, 140f, 16f),
                $"{SoldiersFolder}/Soldier_Sacrifice.asset");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Küllerin Yolu] Tüm Bölüm, Seçim ve Asker ScriptableObject varlıkları oluşturuldu.");
        }

        [MenuItem("Küllerin Yolu/2. Oynanabilir Sahneyi Kur ve Aç (KullerinYolu_Main)")]
        public static void CreateAndOpenPlayableScene()
        {
            GenerateAllScriptableObjects();

            List<ChapterData> loadedChapters = LoadAllAssetsAt<ChapterData>(ChaptersFolder);
            List<ChoiceEventData> loadedChoices = LoadAllAssetsAt<ChoiceEventData>(ChoicesFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Main Camera
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(3.5f, 1.8f, -10f);
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.6f;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.13f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<CameraFollow2D>();

            // Global 2D Light for URP 2D
            GameObject lightObj = new GameObject("Global Light 2D");
            Light2D globalLight = lightObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1f;

            // EventSystem with New Input System UI Module
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();

            // Bootstrapper wired to ScriptableObjects
            GameObject rootObj = new GameObject("KullerinYolu_Root");
            KullerinYoluBootstrap bootstrap = rootObj.AddComponent<KullerinYoluBootstrap>();
            bootstrap.SetAssets(loadedChapters, loadedChoices);

            EnsureFolder("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AddSceneToBuildSettings(MainScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Küllerin Yolu] Oynanabilir sahne hazır: {MainScenePath}. Play tuşuna basarak oynayabilirsiniz!");
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string parent = Path.GetDirectoryName(folderPath).Replace("\\", "/");
            string name = Path.GetFileName(folderPath);
            if (!AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, name);
        }

        private static void SaveOrReplaceAsset(Object asset, string path)
        {
            Object existing = AssetDatabase.LoadAssetAtPath<Object>(path);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.CreateAsset(asset, path);
        }

        private static List<T> LoadAllAssetsAt<T>(string folder) where T : Object
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder });
            List<T> items = new List<T>();
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                T asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null) items.Add(asset);
            }
            return items;
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].path == scenePath)
                {
                    list[i].enabled = true;
                    EditorBuildSettings.scenes = list.ToArray();
                    return;
                }
            }
            list.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
