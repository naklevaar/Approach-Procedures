using System;
using System.Collections.Generic;
using UnityEngine;

namespace ATPL.Core
{
    public class ATPL_MasterController : MonoBehaviour
    {
        public static ATPL_MasterController Instance { get; private set; }

        [Header("Scene References")]
        [SerializeField] private ATPL_UIManager uiManager;
        [SerializeField] private ATPL_CameraController cameraController;
        [SerializeField] private ATPL_AvionicsHUD avionicsHUD;
        [SerializeField] private ATPL_ProceduralDioramaManager dioramaManager;

        [Header("Curriculum State")]
        [SerializeField] private int currentSceneIndex = 0;
        [SerializeField] private int playerXP = 0;
        [SerializeField] private int safetyMargin = 100;
        [SerializeField] private bool[] completedScenes;

        [Header("Curriculum Scenes (Full Data Structure)")]
        [SerializeField] private List<ATPLSceneData> allScenes = new List<ATPLSceneData>();
        private bool hasInteractedWithCurrentSlide = false;

        public event Action OnSceneChanged;
        public event Action OnSlideRequirementStateChanged;

        public bool HasInteractedWithCurrentSlide => hasInteractedWithCurrentSlide;

        public void MarkSlideInteraction()
        {
            bool stateChanged = false;

            if (!hasInteractedWithCurrentSlide)
            {
                hasInteractedWithCurrentSlide = true;
                stateChanged = true;
            }

            if (completedScenes != null && currentSceneIndex >= 0 && currentSceneIndex < completedScenes.Length
                && !completedScenes[currentSceneIndex])
            {
                completedScenes[currentSceneIndex] = true;
                playerXP = Mathf.Clamp(playerXP + 100, 0, 1500);
                stateChanged = true;

                if (uiManager != null)
                {
                    uiManager.UpdateTelemetry(playerXP, safetyMargin, GetCurrentRank());
                    uiManager.UpdateLeftSidebar(currentSceneIndex, completedScenes);
                }
            }

            if (stateChanged)
            {
                OnSlideRequirementStateChanged?.Invoke();
            }
        }

        public int CurrentSceneIndex => currentSceneIndex;
        public int TotalScenes => allScenes != null ? allScenes.Count : 15;
        public int PlayerXP => playerXP;
        public int SafetyMargin => safetyMargin;
        public ATPLSceneData CurrentScene => allScenes != null && currentSceneIndex >= 0 && currentSceneIndex < allScenes.Count ? allScenes[currentSceneIndex] : null;

        public bool IsSceneCompleted(int index) => completedScenes != null && index >= 0 && index < completedScenes.Length && completedScenes[index];

        [Header("Cinematic Intro Integration")]
        [SerializeField] private bool playIntroOnStartup = true;
        private bool hasInitializedCurriculum = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            EnsureOptimizedAirportBeaconAnimator();
            Instance = this;

            if (allScenes == null || allScenes.Count == 0)
            {
                allScenes = ATPL_CurriculumDatabase.GetScenes();
            }
            completedScenes = new bool[allScenes.Count];

            if (playIntroOnStartup && FindFirstObjectByType<ATPL_CinematicIntroController>() == null)
            {
                gameObject.AddComponent<ATPL_CinematicIntroController>();
            }
        }

        private void EnsureOptimizedAirportBeaconAnimator()
        {
            GameObject airport = GameObject.Find("Optimized Airport with Backdrop Images");
            if (airport == null)
            {
                foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
                {
                    if (go != null && go.scene.isLoaded && go.name == "Optimized Airport with Backdrop Images")
                    {
                        airport = go;
                        break;
                    }
                }
            }
            if (airport != null && airport.GetComponent<CloudWatch.AirportAnimator>() == null)
            {
                var anim = airport.AddComponent<CloudWatch.AirportAnimator>();
                anim.EnsureBound();
            }
        }

        [ContextMenu("Reload Scenes from Database")]
        public void ReloadScenesFromDatabase()
        {
            allScenes = ATPL_CurriculumDatabase.GetScenes();
            completedScenes = new bool[allScenes != null ? allScenes.Count : 15];
        }

        private void Start()
        {
            FindReferencesIfMissing();
            var intro = FindFirstObjectByType<ATPL_CinematicIntroController>();
            if (playIntroOnStartup && intro != null && intro.enabled)
            {
                // Intro controller will call StartCurriculum() when user clicks "ENTER FLIGHT DECK"
                return;
            }

            StartCurriculum();
        }

        public void StartCurriculum()
        {
            if (hasInitializedCurriculum) return;
            hasInitializedCurriculum = true;
            RenderSettings.fog = false;
            LoadScene(0);
        }

        public void FindReferencesIfMissing()
        {
            if (uiManager == null) uiManager = FindFirstObjectByType<ATPL_UIManager>();
            if (cameraController == null) cameraController = FindFirstObjectByType<ATPL_CameraController>();
            if (avionicsHUD == null) avionicsHUD = FindFirstObjectByType<ATPL_AvionicsHUD>();
            if (dioramaManager == null) dioramaManager = FindFirstObjectByType<ATPL_ProceduralDioramaManager>();
        }

        public void NextSlide()
        {
            if (currentSceneIndex < allScenes.Count - 1)
            {
                LoadScene(currentSceneIndex + 1);
            }
            else
            {
                ShowClosingPanel();
            }
        }

        public bool IsClosingPanelActive => uiManager != null && uiManager.IsClosingPanelActive;

        public bool AreAllScenesCompleted()
        {
            if (completedScenes == null || allScenes == null || allScenes.Count == 0) return false;
            for (int i = 0; i < allScenes.Count; i++)
            {
                if (i >= completedScenes.Length || !completedScenes[i])
                    return false;
            }
            return true;
        }

        public void ShowClosingPanel()
        {
            if (uiManager != null)
            {
                uiManager.ShowClosingPanel();
            }
            if (ATPL_NextButtonPulseController.Instance != null)
            {
                ATPL_NextButtonPulseController.Instance.SetPulsing(false);
            }
        }

        // Steps 10 and 11: a lower Bloom clamp stops the big glow seen on Android WebGL.
        private void UpdateBloomClamp()
        {
            int id = CurrentScene != null ? CurrentScene.id : 0;
            float clamp = (id == 10 || id == 11) ? 10f : 65472f;

            foreach (var volume in FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None))
            {
                // .profile is a runtime copy, so the saved profile asset is not changed
                if (volume.profile.TryGet(out UnityEngine.Rendering.Universal.Bloom bloom))
                {
                    bloom.clamp.Override(clamp);
                }
            }
        }

        public void PrevSlide()
        {
            if (currentSceneIndex > 0)
            {
                LoadScene(currentSceneIndex - 1);
            }
        }

        public void JumpToSlide(int targetIndex)
        {
            if (targetIndex >= 0 && targetIndex < allScenes.Count)
            {
                LoadScene(targetIndex);
            }
        }

        public void ReloadCurrentScene()
        {
            LoadScene(currentSceneIndex);
        }

        public void ResetCourse()
        {
            completedScenes = new bool[allScenes != null ? allScenes.Count : 15];
            playerXP = 0;
            safetyMargin = 100;
            LoadScene(0);
        }

        private void LoadScene(int index)
        {
            currentSceneIndex = index;
            hasInteractedWithCurrentSlide = false;
            OnSlideRequirementStateChanged?.Invoke();
            ATPLSceneData data = allScenes[currentSceneIndex];

            // 1. Setup 3D Diorama (cleans up previous slide diorama and initializes new slide)
            if (dioramaManager != null)
            {
                dioramaManager.BuildDioramaForScene(data);
            }

            // 2. Switch Camera to scene default (with new slide diorama active)
            if (cameraController != null)
            {
                cameraController.SetCameraView(data.defaultCam, immediate: true);
            }
            if (uiManager != null)
            {
                uiManager.HighlightCameraViewButton(data.defaultCam);
            }

            // 3. Update HUD Avionics for this scene
            if (avionicsHUD != null)
            {
                avionicsHUD.UpdateForScene(data);
            }

            // 4. Update UI Display
            if (uiManager != null)
            {
                uiManager.UpdateDisplay(data, currentSceneIndex, allScenes.Count, completedScenes);
            }

            UpdateBloomClamp();

            OnSceneChanged?.Invoke();
        }

        public PilotRank GetCurrentRank()
        {
            if (playerXP >= 1300) return PilotRank.TRECheckAirman;
            if (playerXP >= 900) return PilotRank.LineCaptain;
            if (playerXP >= 500) return PilotRank.SeniorFO;
            return PilotRank.CadetFO;
        }

        public string GetRankTitle(PilotRank rank)
        {
            switch (rank)
            {
                case PilotRank.CadetFO: return "CADET FIRST OFFICER";
                case PilotRank.SeniorFO: return "SENIOR FIRST OFFICER";
                case PilotRank.LineCaptain: return "LINE CAPTAIN";
                case PilotRank.TRECheckAirman: return "TRE / CHECK AIRMAN";
                default: return "STUDENT PILOT";
            }
        }

        public void SetCameraMode(ATPLCameraView mode)
        {
            if (cameraController != null)
            {
                cameraController.SetCameraView(mode);
            }
            if (uiManager != null)
            {
                uiManager.HighlightCameraViewButton(mode);
            }
        }
    }
}

