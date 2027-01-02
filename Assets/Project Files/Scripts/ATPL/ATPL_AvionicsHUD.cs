using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ATPL.Core
{
    public class ATPL_AvionicsHUD : MonoBehaviour
    {
        [Header("HSI Modal Container")]
        [Tooltip("The root GameObject for the HSI Modal. Explicitly enabled for Slide 05 only.")]
        [SerializeField] private GameObject hsiModalRoot;

        [Header("Target Tracking")]
        [SerializeField] private Transform aircraftTransform;
        [SerializeField] private Vector3 runwayThresholdPos = new Vector3(-842f, 135f, 316f);

        [Header("HSI UI Components")]
        [SerializeField] private RectTransform compassRose;
        [SerializeField] private RectTransform localizerNeedle;
        [SerializeField] private RectTransform glideslopeNeedle;
        [SerializeField] private GameObject glideslopeOutFlag;
        [SerializeField] private TextMeshProUGUI dmeText;
        [SerializeField] private TextMeshProUGUI radAltText;
        [SerializeField] private TextMeshProUGUI minimaText;
        [SerializeField] private TextMeshProUGUI headingText;

        [Header("Instrument Tuning")]
        [SerializeField] private float maxLocDeflectionPx = 50f;
        [SerializeField] private float maxGsDeflectionPx = 50f;
        [SerializeField] private float runwayInboundHeading = 180f;
        [Tooltip("Displayed magnetic heading base on Slide 05 HSI_Modal (e.g. 250°).")]
        [SerializeField] private float displayHeadingBase = 250f;

        private bool gsFailed = false;
        private bool useDirectNeedleDrive = false;
        private float directLocDots = 0f;
        private float directGsDots = 0f;
        private int currentSceneId = 1;

        private void Awake()
        {
            FindHsiModalIfMissing();
            FindAircraftIfMissing();
            if (hsiModalRoot != null)
            {
                hsiModalRoot.SetActive(false);
            }
        }

        private void Start()
        {
            FindHsiModalIfMissing();
            FindAircraftIfMissing();
            if (hsiModalRoot != null && currentSceneId != 5)
            {
                hsiModalRoot.SetActive(false);
            }
        }

        public void FindHsiModalIfMissing()
        {
            if (hsiModalRoot != null) return;

            hsiModalRoot = GameObject.Find("HSI_Modal");
            if (hsiModalRoot == null)
            {
                var allTrans = Resources.FindObjectsOfTypeAll<Transform>();
                foreach (var t in allTrans)
                {
                    if (t.name == "HSI_Modal")
                    {
                        hsiModalRoot = t.gameObject;
                        break;
                    }
                }
            }

            if (hsiModalRoot != null)
            {
                if (compassRose == null)
                {
                    var cr = hsiModalRoot.transform.Find("CompassDial/CompassRose") ?? hsiModalRoot.transform.Find("CompassRose");
                    if (cr != null) compassRose = cr.GetComponent<RectTransform>();
                }
                if (localizerNeedle == null)
                {
                    var ln = hsiModalRoot.transform.Find("CompassDial/LOCNeedle") ?? hsiModalRoot.transform.Find("LOCNeedle");
                    if (ln != null) localizerNeedle = ln.GetComponent<RectTransform>();
                }
                if (glideslopeNeedle == null)
                {
                    var gn = hsiModalRoot.transform.Find("CompassDial/GSNeedle") ?? hsiModalRoot.transform.Find("GSNeedle");
                    if (gn != null) glideslopeNeedle = gn.GetComponent<RectTransform>();
                }
                if (glideslopeOutFlag == null)
                {
                    var gf = hsiModalRoot.transform.Find("CompassDial/GS_OUT_Flag") ?? hsiModalRoot.transform.Find("GS_OUT_Flag");
                    if (gf != null) glideslopeOutFlag = gf.gameObject;
                }
                if (headingText == null)
                {
                    var ht = hsiModalRoot.transform.Find("HdgText");
                    if (ht != null) headingText = ht.GetComponent<TextMeshProUGUI>();
                }
                if (dmeText == null)
                {
                    var dt = hsiModalRoot.transform.Find("DMEText");
                    if (dt != null) dmeText = dt.GetComponent<TextMeshProUGUI>();
                }
                if (radAltText == null)
                {
                    var rt = hsiModalRoot.transform.Find("RadAltText");
                    if (rt != null) radAltText = rt.GetComponent<TextMeshProUGUI>();
                }
                if (minimaText == null)
                {
                    var mt = hsiModalRoot.transform.Find("MinimaText");
                    if (mt != null) minimaText = mt.GetComponent<TextMeshProUGUI>();
                }
            }
        }

        public void FindAircraftIfMissing()
        {
            if (aircraftTransform != null && aircraftTransform.gameObject.activeInHierarchy) return;

            // Search for active aircraft across all slides
            GameObject[] candidates = new GameObject[]
            {
                GameObject.Find("Low Poly Filler Flight_for_slide_05"),
                GameObject.Find("Low Poly Filler Flight_for_slide_04"),
                GameObject.Find("Low Poly Filler Flight_ for_slide_03"),
                GameObject.Find("Low Poly Filler Flight"),
                GameObject.Find("Low Poly Filler Flight (5)")
            };

            foreach (var c in candidates)
            {
                if (c != null && c.activeInHierarchy)
                {
                    aircraftTransform = c.transform;
                    break;
                }
            }
        }

        public void SetActiveAircraft(Transform target)
        {
            aircraftTransform = target;
        }

        public void SetRunwayThreshold(Vector3 threshold)
        {
            runwayThresholdPos = threshold;
        }

        public void SetDirectNeedles(float locDots, float gsDots, bool failed)
        {
            useDirectNeedleDrive = true;
            directLocDots = locDots;
            directGsDots = gsDots;
            SetGlideslopeFailure(failed);
        }

        public void ClearDirectNeedles()
        {
            useDirectNeedleDrive = false;
        }

        public void UpdateForScene(ATPLSceneData scene)
        {
            if (scene == null) return;
            currentSceneId = scene.id;

            FindHsiModalIfMissing();

            // EXPLICIT REQUIREMENT: HSI_Modal is enabled EXCLUSIVELY for Slide 05, disabled for all other slides
            bool isSlide05 = (scene.id == 5);
            if (hsiModalRoot != null)
            {
                hsiModalRoot.SetActive(isSlide05);
            }

            if (isSlide05)
            {
                SetGlideslopeFailure(false);
                if (minimaText != null)
                {
                    minimaText.gameObject.SetActive(false);
                }
            }
            else
            {
                ClearDirectNeedles();
                SetGlideslopeFailure(false);
            }
        }

        public void SetMinimaText(string text)
        {
            if (minimaText != null)
            {
                minimaText.text = text;
            }
        }

        public void SetGlideslopeFailure(bool failed)
        {
            gsFailed = failed;
            if (glideslopeOutFlag != null)
            {
                glideslopeOutFlag.SetActive(failed);
            }
            if (glideslopeNeedle != null)
            {
                glideslopeNeedle.gameObject.SetActive(!failed);
            }

            if (minimaText != null && currentSceneId == 5)
            {
                minimaText.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            // Explicit requirement: HSI_Modal is enabled EXCLUSIVELY for Slide 05
            if (currentSceneId != 5)
            {
                if (hsiModalRoot != null && hsiModalRoot.activeSelf)
                {
                    hsiModalRoot.SetActive(false);
                }
                return;
            }

            if (hsiModalRoot != null && !hsiModalRoot.activeSelf)
            {
                hsiModalRoot.SetActive(true);
            }

            if (aircraftTransform == null || !aircraftTransform.gameObject.activeInHierarchy)
            {
                FindAircraftIfMissing();
                if (aircraftTransform == null) return;
            }

            Vector3 pos = aircraftTransform.position;

            // 1. Precise Magnetic Heading & Compass Rose
            float currentHeading = displayHeadingBase;
            var s05 = FindFirstObjectByType<Slide05_ILSGlideslopeController>();
            if (s05 != null && s05.IsSlide05Active)
            {
                currentHeading = displayHeadingBase + (s05.FinalHeading - 180f);
            }
            else
            {
                currentHeading = aircraftTransform.eulerAngles.y;
            }

            if (compassRose != null)
            {
                // Align compass rose relative to inbound runway track
                compassRose.localEulerAngles = new Vector3(0f, 0f, currentHeading - displayHeadingBase);
            }
            if (headingText != null)
            {
                headingText.text = $"<b>HDG:</b> <color=#FCD34D>{Mathf.RoundToInt(currentHeading):000}°</color>";
            }

            // 2. High-Precision DME Distance Calculation (1 Unit = 1 Meter, 1852m = 1 NM)
            float distMeters = Vector3.Distance(new Vector3(pos.x, 0f, pos.z), new Vector3(runwayThresholdPos.x, 0f, runwayThresholdPos.z));
            float distNM = distMeters / 1852f;
            if (dmeText != null)
            {
                dmeText.text = $"<b>DME:</b> <color=#38BDF8>{distNM:F1} NM</color>";
            }

            // 3. Precision Radio Altimeter (1 Meter = 3.28084 Feet) with Dynamic Color Warning
            float heightMeters = Mathf.Max(0f, pos.y - runwayThresholdPos.y);
            float heightFeet = heightMeters * 3.28084f;
            if (radAltText != null)
            {
                float warnFloor = gsFailed ? 450f : 200f; // Alert floor turns amber below minima
                string col = heightFeet <= warnFloor ? "#F59E0B" : "#10B981";
                radAltText.text = $"<b>RAD ALT:</b> <color={col}>{Mathf.RoundToInt(heightFeet):N0} FT</color>";
            }

            // 4. Localizer Needle Deflection (+/- 2.5 dots full scale)
            if (localizerNeedle != null)
            {
                float locDeflection;
                if (useDirectNeedleDrive)
                {
                    // Full scale = 2.5 dots. Aircraft Right of course (+dots) -> Needle deflects Left (-X, Fly Left)
                    locDeflection = -Mathf.Clamp(directLocDots / 2.5f, -1f, 1f);
                }
                else
                {
                    float lateralOffset = pos.x - runwayThresholdPos.x;
                    locDeflection = Mathf.Clamp(-lateralOffset / 60f, -1f, 1f);
                }
                localizerNeedle.anchoredPosition = new Vector2(locDeflection * maxLocDeflectionPx, 0f);
            }

            // 5. Glideslope Needle Deflection (+/- 2.0 dots full scale) & Red Flag
            if (glideslopeNeedle != null && !gsFailed)
            {
                float gsDeflection;
                if (useDirectNeedleDrive)
                {
                    // Full scale = 2.0 dots. Aircraft Above glidepath (+dots) -> Needle deflects Down (-Y, Fly Down)
                    gsDeflection = -Mathf.Clamp(directGsDots / 2.0f, -1f, 1f);
                }
                else
                {
                    float idealHeight = distMeters * 0.0524f; // 3 deg slope
                    float verticalOffset = heightMeters - idealHeight;
                    gsDeflection = Mathf.Clamp(-verticalOffset / 20f, -1f, 1f);
                }
                glideslopeNeedle.anchoredPosition = new Vector2(0f, gsDeflection * maxGsDeflectionPx);
            }
        }
    }
}
