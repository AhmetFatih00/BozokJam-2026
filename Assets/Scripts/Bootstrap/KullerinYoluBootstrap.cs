using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using KullerinYolu.Audio;
using KullerinYolu.Chapters;
using KullerinYolu.Choices;
using KullerinYolu.Core;
using KullerinYolu.Player;
using KullerinYolu.UI;

namespace KullerinYolu.Bootstrap
{
    public class KullerinYoluBootstrap : MonoBehaviour
    {
        [Header("Optional Prebuilt Assets")]
        [SerializeField] private List<ChapterData> chapters = new List<ChapterData>();
        [SerializeField] private List<ChoiceEventData> choices = new List<ChoiceEventData>();
        [SerializeField] private bool autoStartCampaign = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAllStatics()
        {
            GameManager.ResetStaticState();
            ChapterManager.ResetStaticState();
            ChoiceManager.ResetStaticState();
            GameUIManager.ResetStaticState();
            SoundManager.ResetStaticState();
            ProceduralSpriteFactory.ResetCache();
            PixelSpriteLibrary.ResetStaticState();
            FloatingText2D.ResetStaticState();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrapOnPlay()
        {
            if (FindAnyObjectByType<KullerinYoluBootstrap>() == null)
            {
                GameObject go = new GameObject("KullerinYolu_AutoBootstrap");
                go.AddComponent<KullerinYoluBootstrap>();
            }
        }

        public void SetAssets(List<ChapterData> chapterList, List<ChoiceEventData> choiceList)
        {
            chapters = chapterList ?? new List<ChapterData>();
            choices = choiceList ?? new List<ChoiceEventData>();
        }

        private void Awake()
        {
            EnsureGameManager();
            EnsureSoundManager();
            EnsureChoiceManager();
            EnsureChapterManager();
            EnsureEventSystem();
            EnsureCamera();
            EnsureKnight();
            EnsureUI();
        }

        private void Start()
        {
            if (autoStartCampaign && ChapterManager.Instance != null)
            {
                ChapterManager.Instance.StartCampaign(true);
            }
            else if (GameManager.Instance != null)
            {
                GameManager.Instance.SetGameState(GameState.MainMenu);
            }
        }

        private void EnsureGameManager()
        {
            if (FindAnyObjectByType<GameManager>() == null)
            {
                GameObject go = new GameObject("GameManager");
                go.AddComponent<GameManager>();
            }
        }

        private void EnsureSoundManager()
        {
            if (FindAnyObjectByType<SoundManager>() == null)
            {
                GameObject go = new GameObject("SoundManager");
                go.AddComponent<SoundManager>();
            }
        }

        private void EnsureChoiceManager()
        {
            ChoiceManager mgr = FindAnyObjectByType<ChoiceManager>();
            if (mgr == null)
            {
                GameObject go = new GameObject("ChoiceManager");
                mgr = go.AddComponent<ChoiceManager>();
            }

            if (choices != null && choices.Count > 0)
            {
                mgr.SetConfiguredChoices(choices);
            }
        }

        private void EnsureChapterManager()
        {
            ChapterManager mgr = FindAnyObjectByType<ChapterManager>();
            if (mgr == null)
            {
                GameObject go = new GameObject("ChapterManager");
                mgr = go.AddComponent<ChapterManager>();
            }

            if (chapters != null && chapters.Count > 0)
            {
                mgr.SetChapters(chapters);
            }
            mgr.EnsureChaptersLoaded();
        }

        private void EnsureEventSystem()
        {
            EventSystem es = FindAnyObjectByType<EventSystem>();
            InputSystemUIInputModule uiModule;
            if (es == null)
            {
                GameObject go = new GameObject("EventSystem");
                es = go.AddComponent<EventSystem>();
                uiModule = go.AddComponent<InputSystemUIInputModule>();
            }
            else
            {
                uiModule = es.GetComponent<InputSystemUIInputModule>();
                if (uiModule == null)
                {
                    uiModule = es.gameObject.AddComponent<InputSystemUIInputModule>();
                }
            }

            if (uiModule != null && uiModule.actionsAsset == null)
            {
                uiModule.AssignDefaultActions();
            }
        }

        private void EnsureCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = FindAnyObjectByType<Camera>();
            }

            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            cam.orthographic = true;
            cam.orthographicSize = 4.6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.13f, 1f);

            if (cam.GetComponent<CameraFollow2D>() == null)
            {
                cam.gameObject.AddComponent<CameraFollow2D>();
            }
        }

        private void EnsureKnight()
        {
            KnightController2D knight = FindAnyObjectByType<KnightController2D>();
            if (knight == null)
            {
                GameObject knightObj = new GameObject("Knight_Player");
                knightObj.transform.position = new Vector3(2.2f, 0.1f, 0f);
                knight = knightObj.AddComponent<KnightController2D>();
            }

            CameraFollow2D cam = FindAnyObjectByType<CameraFollow2D>();
            if (cam != null && knight != null)
            {
                cam.SetTarget(knight.transform);
            }
        }

        private void EnsureUI()
        {
            GameUIManager ui = FindAnyObjectByType<GameUIManager>();
            if (ui == null)
            {
                GameObject uiObj = new GameObject("GameUIManager");
                ui = uiObj.AddComponent<GameUIManager>();
            }
            ui.WireEvents();
        }
    }
}
