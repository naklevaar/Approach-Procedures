using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace ATPL.Core
{
    /// <summary>
    /// Highlights the Right Interactive Panel container (the "RoundRect12_Line" image border)
    /// for each slide with a continuous glowing pulse effect matching the UI Guide Tour / Next Button pulse.
    /// Pulses continuously throughout the entire time the user is on that particular slide.
    /// Smoothly transitions as the user navigates between slides.
    /// </summary>
    public class ATPL_InteractiveContainerPulseController : MonoBehaviour
    {
        public static ATPL_InteractiveContainerPulseController Instance { get; private set; }

        [System.Serializable]
        public class ContainerPulseEntry
        {
            public int slideId; // 1 to 15
            public string slideBodyName;
            public GameObject interactiveBody;
            public GameObject containerObj;
            public RectTransform containerRect;
            public Image containerImage;
            public Color baseColor;

            // Dual-wave expanding pulse visuals matching NextButton / GuideTour
            public GameObject overlayObj;
            public RectTransform overlayRect;
            public RectTransform wave1Rect;
            public Image wave1Image;
            public RectTransform wave2Rect;
            public Image wave2Image;
        }

        [Header("Containers (Auto-discovered per slide)")]
        [SerializeField] private List<ContainerPulseEntry> containerEntries = new List<ContainerPulseEntry>();

        [Header("Visual Tuning")]
        [Tooltip("Use the container image's color as the base pulse color (Cockpit Amber #FFA900).")]
        [SerializeField] private bool useContainerColor = true;
        [SerializeField] private Color defaultPulseColor = new Color(1f, 0.6627451f, 0f, 1f); // Cockpit Amber
        [SerializeField] private float pulseFrequency = 0.85f;
        [SerializeField] private float maxGrowPixels = 18f;
        [SerializeField] private float minAlpha = 0.50f;
        [SerializeField] private float maxAlpha = 1.0f;

        [Header("Runtime State")]
        [SerializeField] private bool isPulsing = true;
        [SerializeField] private int currentSlideId = 1;

        public bool IsPulsing
        {
            get => isPulsing;
            set => isPulsing = value;
        }

        public int CurrentSlideId => currentSlideId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitialize()
        {
            if (Instance == null && FindFirstObjectByType<ATPL_InteractiveContainerPulseController>() == null)
            {
                var systems = GameObject.Find("ATPL_Systems");
                if (systems != null)
                {
                    systems.AddComponent<ATPL_InteractiveContainerPulseController>();
                }
                else
                {
                    var go = new GameObject("ATPL_InteractiveContainerPulseController");
                    go.AddComponent<ATPL_InteractiveContainerPulseController>();
                }
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            FindAllContainers();
            SetupPulseOverlays();

            if (ATPL_MasterController.Instance != null)
            {
                ATPL_MasterController.Instance.OnSceneChanged += HandleSceneChanged;
                currentSlideId = ATPL_MasterController.Instance.CurrentScene != null ?
                    ATPL_MasterController.Instance.CurrentScene.id :
                    (ATPL_MasterController.Instance.CurrentSceneIndex + 1);
            }

            SyncCurrentSlideId();
        }

        private void OnDestroy()
        {
            if (ATPL_MasterController.Instance != null)
            {
                ATPL_MasterController.Instance.OnSceneChanged -= HandleSceneChanged;
            }

            // Restore colors
            for (int i = 0; i < containerEntries.Count; i++)
            {
                var entry = containerEntries[i];
                if (entry != null && entry.containerImage != null)
                {
                    entry.containerImage.color = entry.baseColor;
                }
            }

            if (Instance == this) Instance = null;
        }

        private void HandleSceneChanged()
        {
            SyncCurrentSlideId();
        }

        public void SyncCurrentSlideId()
        {
            if (ATPL_MasterController.Instance != null)
            {
                currentSlideId = ATPL_MasterController.Instance.CurrentScene != null ?
                    ATPL_MasterController.Instance.CurrentScene.id :
                    (ATPL_MasterController.Instance.CurrentSceneIndex + 1);
            }
        }

        /// <summary>
        /// Discovers all Right Interactive Body containers in the scene (Slides 1 to 15).
        /// </summary>
        public void FindAllContainers()
        {
            containerEntries.Clear();

            // Find RightSide / InteractiveDrawer
            var allImages = FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            for (int s = 1; s <= 15; s++)
            {
                string id2Digits = s.ToString("D2");
                string id1Digit = s.ToString();

                // 1. Locate InteractiveBody_SlideXX
                GameObject bodyGo = GameObject.Find($"InteractiveBody_Slide{id2Digits}") ??
                                    GameObject.Find($"InteractiveBody_Slide{id1Digit}") ??
                                    GameObject.Find($"InteractiveBody_{id2Digits}");

                if (bodyGo == null)
                {
                    // Search inactive objects
                    foreach (var img in allImages)
                    {
                        if (img == null) continue;
                        Transform p = img.transform;
                        while (p != null)
                        {
                            if (p.name.Equals($"InteractiveBody_Slide{id2Digits}", StringComparison.OrdinalIgnoreCase) ||
                                p.name.Equals($"InteractiveBody_Slide{id1Digit}", StringComparison.OrdinalIgnoreCase) ||
                                p.name.Equals($"InteractiveBody_{id2Digits}", StringComparison.OrdinalIgnoreCase))
                            {
                                bodyGo = p.gameObject;
                                break;
                            }
                            p = p.parent;
                        }
                        if (bodyGo != null) break;
                    }
                }

                if (bodyGo == null) continue;

                // 2. Find the container Image with "RoundRect12_Line" in this body
                Image targetImg = null;
                var imagesInBody = bodyGo.GetComponentsInChildren<Image>(true);

                // Priority A: Has sprite named "RoundRect12_Line"
                foreach (var img in imagesInBody)
                {
                    if (img != null && img.sprite != null && img.sprite.name.IndexOf("RoundRect12_Line", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        targetImg = img;
                        break;
                    }
                }

                // Priority B: Name contains "container" and has an image
                if (targetImg == null)
                {
                    foreach (var img in imagesInBody)
                    {
                        if (img != null && img.gameObject.name.IndexOf("container", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            targetImg = img;
                            break;
                        }
                    }
                }

                if (targetImg != null)
                {
                    Color baseCol = targetImg.color;
                    // Standardize amber if white/alpha was left from previous testing
                    if ((baseCol.r >= 0.95f && baseCol.g >= 0.95f && baseCol.b >= 0.95f) || baseCol.a < 0.6f)
                    {
                        baseCol = defaultPulseColor;
                        targetImg.color = defaultPulseColor;
                    }

                    var entry = new ContainerPulseEntry
                    {
                        slideId = s,
                        slideBodyName = bodyGo.name,
                        interactiveBody = bodyGo,
                        containerObj = targetImg.gameObject,
                        containerRect = targetImg.rectTransform,
                        containerImage = targetImg,
                        baseColor = baseCol
                    };

                    containerEntries.Add(entry);
                }
            }
        }

        /// <summary>
        /// Creates dual-wave pulse overlay gameobjects for each discovered container.
        /// </summary>
        public void SetupPulseOverlays()
        {
            if (containerEntries.Count == 0) FindAllContainers();

            for (int i = 0; i < containerEntries.Count; i++)
            {
                var entry = containerEntries[i];
                if (entry == null || entry.containerObj == null || entry.containerRect == null || entry.containerImage == null) continue;

                string overlayName = "ContainerPulseWaves_Overlay";
                Transform existing = entry.containerRect.Find(overlayName);

                if (existing != null)
                {
                    entry.overlayObj = existing.gameObject;
                    entry.overlayRect = entry.overlayObj.GetComponent<RectTransform>();
                    BindOverlayComponents(entry);
                }
                else
                {
                    entry.overlayObj = new GameObject(overlayName, typeof(RectTransform));
                    entry.overlayRect = entry.overlayObj.GetComponent<RectTransform>();
                    entry.overlayRect.SetParent(entry.containerRect, false);
                    entry.overlayRect.anchorMin = new Vector2(0.5f, 0.5f);
                    entry.overlayRect.anchorMax = new Vector2(0.5f, 0.5f);
                    entry.overlayRect.pivot = new Vector2(0.5f, 0.5f);
                    entry.overlayRect.anchoredPosition = Vector2.zero;
                    entry.overlayRect.sizeDelta = entry.containerRect.sizeDelta;

                    // Place as first sibling so expanding waves render behind container buttons and labels
                    entry.overlayObj.transform.SetAsFirstSibling();

                    Sprite spriteToUse = entry.containerImage.sprite;
                    float ppu = entry.containerImage.pixelsPerUnitMultiplier;

                    // 1. Pulse Wave 1
                    var w1Obj = new GameObject("PulseWave1", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    w1Obj.transform.SetParent(entry.overlayRect, false);
                    entry.wave1Rect = w1Obj.GetComponent<RectTransform>();
                    entry.wave1Rect.anchorMin = new Vector2(0.5f, 0.5f);
                    entry.wave1Rect.anchorMax = new Vector2(0.5f, 0.5f);
                    entry.wave1Rect.pivot = new Vector2(0.5f, 0.5f);
                    entry.wave1Rect.anchoredPosition = Vector2.zero;
                    entry.wave1Image = w1Obj.GetComponent<Image>();
                    entry.wave1Image.raycastTarget = false;
                    entry.wave1Image.sprite = spriteToUse;
                    entry.wave1Image.type = Image.Type.Sliced;
                    entry.wave1Image.pixelsPerUnitMultiplier = ppu > 0f ? ppu : 2.49f;
                    entry.wave1Image.color = entry.baseColor;

                    // 2. Pulse Wave 2
                    var wave2Obj = new GameObject("PulseWave2", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    wave2Obj.transform.SetParent(entry.overlayRect, false);
                    entry.wave2Rect = wave2Obj.GetComponent<RectTransform>();
                    entry.wave2Rect.anchorMin = new Vector2(0.5f, 0.5f);
                    entry.wave2Rect.anchorMax = new Vector2(0.5f, 0.5f);
                    entry.wave2Rect.pivot = new Vector2(0.5f, 0.5f);
                    entry.wave2Rect.anchoredPosition = Vector2.zero;
                    entry.wave2Image = wave2Obj.GetComponent<Image>();
                    entry.wave2Image.raycastTarget = false;
                    entry.wave2Image.sprite = spriteToUse;
                    entry.wave2Image.type = Image.Type.Sliced;
                    entry.wave2Image.pixelsPerUnitMultiplier = ppu > 0f ? ppu : 2.49f;
                    entry.wave2Image.color = entry.baseColor;
                }

                if (entry.overlayObj != null)
                {
                    entry.overlayObj.SetActive(false);
                }
            }
        }

        private void BindOverlayComponents(ContainerPulseEntry entry)
        {
            if (entry == null || entry.overlayRect == null) return;

            var w1 = entry.overlayRect.Find("PulseWave1");
            if (w1 != null)
            {
                entry.wave1Rect = w1.GetComponent<RectTransform>();
                entry.wave1Image = w1.GetComponent<Image>();
            }

            var w2 = entry.overlayRect.Find("PulseWave2");
            if (w2 != null)
            {
                entry.wave2Rect = w2.GetComponent<RectTransform>();
                entry.wave2Image = w2.GetComponent<Image>();
            }
        }

        private void Update()
        {
#if UNITY_EDITOR
            UpdateEditorDebug();
#endif

            if (!isPulsing) return;

            // Runtime slide detection fallback
            DetectActiveSlide();

            float time = Time.unscaledTime;
            float p1 = Mathf.Repeat(time * pulseFrequency, 1f);
            float p2 = Mathf.Repeat(time * pulseFrequency + 0.5f, 1f);

            float grow1 = 2f + p1 * maxGrowPixels;
            float grow2 = 2f + p2 * maxGrowPixels;

            float ringBreathAlpha = Mathf.Lerp(minAlpha, maxAlpha, 0.5f + 0.5f * Mathf.Sin(time * 3.8f));

            for (int i = 0; i < containerEntries.Count; i++)
            {
                var entry = containerEntries[i];
                if (entry == null || entry.containerObj == null) continue;

                // Only pulse if the container itself is currently active in the hierarchy
                // (which naturally respects slide switching AND drawer opening/closing)
                bool isSlideMatch = (entry.slideId == currentSlideId);
                bool shouldPulse = isSlideMatch && entry.containerObj.activeInHierarchy;

                if (!shouldPulse)
                {
                    if (entry.overlayObj != null && entry.overlayObj.activeSelf)
                    {
                        entry.overlayObj.SetActive(false);
                    }
                    if (entry.containerImage != null && entry.containerImage.color != entry.baseColor)
                    {
                        entry.containerImage.color = entry.baseColor;
                    }
                    continue;
                }

                // Active container: activate overlay and animate waves + line breathing
                if (entry.overlayObj != null && !entry.overlayObj.activeSelf)
                {
                    entry.overlayObj.SetActive(true);
                    entry.overlayObj.transform.SetAsFirstSibling();
                }

                Color pulseBaseColor = useContainerColor ? entry.baseColor : defaultPulseColor;

                Color c1 = pulseBaseColor;
                c1.a = (1f - p1) * 0.70f * pulseBaseColor.a;

                Color c2 = pulseBaseColor;
                c2.a = (1f - p2) * 0.50f * pulseBaseColor.a;

                // Animate breathing on the container's own RoundRect12_Line border
                if (entry.containerImage != null)
                {
                    entry.containerImage.color = new Color(pulseBaseColor.r, pulseBaseColor.g, pulseBaseColor.b, pulseBaseColor.a * ringBreathAlpha);
                }

                Vector2 baseSize = entry.containerRect.rect.size;
                if (baseSize.x <= 1f || baseSize.y <= 1f) baseSize = entry.containerRect.sizeDelta;

                // Animate expanding Wave 1
                if (entry.wave1Rect != null && entry.wave1Image != null)
                {
                    entry.wave1Rect.sizeDelta = new Vector2(baseSize.x + grow1 * 2f, baseSize.y + grow1 * 2f);
                    entry.wave1Image.color = c1;
                }

                // Animate expanding Wave 2
                if (entry.wave2Rect != null && entry.wave2Image != null)
                {
                    entry.wave2Rect.sizeDelta = new Vector2(baseSize.x + grow2 * 2f, baseSize.y + grow2 * 2f);
                    entry.wave2Image.color = c2;
                }
            }
        }

        private void DetectActiveSlide()
        {
            if (ATPL_MasterController.Instance != null && ATPL_MasterController.Instance.CurrentScene != null)
            {
                currentSlideId = ATPL_MasterController.Instance.CurrentScene.id;
                return;
            }

            // Fallback: check which interactive body is currently active
            for (int i = 0; i < containerEntries.Count; i++)
            {
                var entry = containerEntries[i];
                if (entry != null && entry.interactiveBody != null && entry.interactiveBody.activeInHierarchy)
                {
                    currentSlideId = entry.slideId;
                    return;
                }
            }
        }

#if UNITY_EDITOR
        private void UpdateEditorDebug()
        {
            // Debug Key 'K' toggles container pulse
            if (Input.GetKeyDown(KeyCode.K))
            {
                isPulsing = !isPulsing;
                Debug.Log($"[ContainerPulse] Debug Key 'K' toggled container pulse. IsPulsing: {isPulsing}, SlideId: {currentSlideId}");
            }
        }

        [MenuItem("Tools/ATPL/Setup Interactive Container Pulse Overlays", false, 160)]
        public static void SetupSceneContainerPulseOverlays()
        {
            Debug.Log("[ContainerPulse] Setting up interactive container pulse overlays across all slides...");

            var controller = FindFirstObjectByType<ATPL_InteractiveContainerPulseController>(FindObjectsInactive.Include);
            if (controller == null)
            {
                var systems = GameObject.Find("ATPL_Systems");
                if (systems != null)
                {
                    controller = systems.AddComponent<ATPL_InteractiveContainerPulseController>();
                }
                else
                {
                    var go = new GameObject("ATPL_InteractiveContainerPulseController");
                    controller = go.AddComponent<ATPL_InteractiveContainerPulseController>();
                }
            }

            controller.FindAllContainers();
            controller.SetupPulseOverlays();

            EditorUtility.SetDirty(controller);
            if (controller.gameObject != null) EditorUtility.SetDirty(controller.gameObject);

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"[ContainerPulse] Successfully configured pulse overlays for {controller.containerEntries.Count} slide containers!");
        }
#endif
    }
}
