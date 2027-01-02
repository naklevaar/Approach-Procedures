using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ATPL.Core
{
    public class ATPL_UIManager : MonoBehaviour
    {
        public static ATPL_UIManager Instance { get; private set; }

        [Header("Top Bar")]
        [SerializeField] private TextMeshProUGUI rankText;
        [SerializeField] private Image xpFill;
        [SerializeField] private TextMeshProUGUI xpText;
        [SerializeField] private Image safetyMarginFill;
        [SerializeField] private TextMeshProUGUI safetyMarginText;
        [SerializeField] private TextMeshProUGUI phaseText;

        [Header("Camera Quick Bar")]
        [SerializeField] private GameObject cameraQuickBarRoot;
        [SerializeField] private Button btnCamToggle;
        [SerializeField] private GameObject camToggleOutline;
        private RectTransform cameraQuickBarRect;
        private CanvasGroup cameraQuickBarCanvasGroup;
        private Vector2 cameraQuickBarOpenPos;
        private bool hasCachedCameraBarPos;
        private bool isCameraBarOpen;
        private Coroutine cameraBarAnimCoroutine;
        [SerializeField] private Button btnCamCockpit;
        [SerializeField] private Button btnCamSide;
        [SerializeField] private Button btnCamTop;
        [SerializeField] private Button btnCamPlane;
        [SerializeField] private Button btnPlayPause;
        [SerializeField] private TextMeshProUGUI btnPlayPauseText;

        [Header("Camera Quick Bar - Highlights")]
        [SerializeField] private GameObject imgCamCockpitHighlight;
        [SerializeField] private GameObject imgCamSideHighlight;
        [SerializeField] private GameObject imgCamTopHighlight;
        [SerializeField] private GameObject imgCamPlaneHighlight;
        [SerializeField] private GameObject imgCamPlayPauseHighlight;

        [Header("Left Sidebar (Curriculum Cards)")]
        [SerializeField] private Transform leftScrollContent;
        [SerializeField] private GameObject sceneCardPrefab;
        private List<GameObject> spawnedCards = new List<GameObject>();

        [Header("Right Drawer - Tabs")]
        [SerializeField] private Button tabBtnLab;
        [SerializeField] private Button tabBtnVO;
        [SerializeField] private Button tabBtnCrew;
        [SerializeField] private GameObject tabContentLab;
        [SerializeField] private GameObject tabContentVO;
        [SerializeField] private GameObject tabContentCrew;

        [Header("Right Drawer - Lab Content")]
        [SerializeField] private TextMeshProUGUI labTitleText;
        [SerializeField] private TextMeshProUGUI labFigRefText;
        [SerializeField] private TextMeshProUGUI labSubtitleText;
        [SerializeField] private GameObject slide01ScenarioPanel;
        [SerializeField] private Button btnS1Clear;
        [SerializeField] private Button btnS1Fog;
        [SerializeField] private Button btnS1Night;
        [SerializeField] private Button btnS1Parallel;
        [SerializeField] private GameObject slide02ControlsPanel;
        [SerializeField] private Slider sliderS2Angle;
        [SerializeField] private TextMeshProUGUI sliderS2AngleVal;
        [SerializeField] private Slider sliderS2Point3Z;
        [SerializeField] private TextMeshProUGUI sliderS2Point3ZVal;
        [SerializeField] private Button btnS2HighlightDA;
        [SerializeField] private Button btnS2HighlightMDA;
        [SerializeField] private GameObject imgS2DAHighlight;
        [SerializeField] private GameObject imgS2MDAHighlight;
        [SerializeField] private GameObject sliderGroup1;
        [SerializeField] private TextMeshProUGUI sliderLabel1;
        [SerializeField] private Slider slider1;
        [SerializeField] private TextMeshProUGUI sliderVal1;
        [SerializeField] private GameObject sliderGroup2;
        [SerializeField] private TextMeshProUGUI sliderLabel2;
        [SerializeField] private Slider slider2;
        [SerializeField] private TextMeshProUGUI sliderVal2;
        [SerializeField] private TextMeshProUGUI labFormulaText;

        [Header("Slide 03 - Speed Categories & Turn Radii")]
        [SerializeField] private GameObject slide03ControlsPanel;
        [SerializeField] private Button btnCatA;
        [SerializeField] private Button btnCatB;
        [SerializeField] private Button btnCatC;
        [SerializeField] private Button btnCatD;
        [SerializeField] private Button btnCatE;
        [SerializeField] private GameObject slide03ChartPanel;
        [SerializeField] private Image[] catRowImages = new Image[5];
        [SerializeField] private Image[] catRowHighlights = new Image[5];
        [SerializeField] private Button[] catRowButtons = new Button[5];
        [SerializeField] private TextMeshProUGUI[] catRowTexts = new TextMeshProUGUI[5];
        private Button[] catButtonsList = new Button[5];

        [Header("Slide 03 Modern Interactive Drawer & Table")]
        private Button[] slide03CatButtons = new Button[5];
        private GameObject[] slide03CatButtonHighlights = new GameObject[5];
        private GameObject[] slide03TableHighlights = new GameObject[5];

        private static readonly Color[] CatColors = new Color[5]
        {
            new Color(0.13f, 0.77f, 0.37f, 1f), // A: Green
            new Color(0.22f, 0.74f, 0.97f, 1f), // B: Cyan
            new Color(0.96f, 0.62f, 0.04f, 1f), // C: Amber
            new Color(0.66f, 0.33f, 0.97f, 1f), // D: Purple
            new Color(0.94f, 0.27f, 0.27f, 1f)  // E: Red
        };

        [Header("Slide 04 - 25 NM MSA Sectors UI")]
        [SerializeField] private GameObject slide04ControlsPanel;
        [SerializeField] private Button btnSectorNE;
        [SerializeField] private Button btnSectorSE;
        [SerializeField] private Button btnSectorSW;
        [SerializeField] private Button btnSectorNW;
        [SerializeField] private TextMeshProUGUI slide04InfoText;
        private Button[] sectorButtonsList = new Button[5];
        private Image[] sectorBtnHighlights = new Image[5];
        private TextMeshProUGUI[] sectorBtnTexts = new TextMeshProUGUI[5];
        private Button[] slide04SectorButtons = new Button[5];
        private GameObject[] slide04SectorButtonHighlights = new GameObject[5];
        private GameObject[] slide04TableHighlights = new GameObject[5];
        private GameObject slide04WorldSpaceImagesRoot;
        private GameObject[] slide04WorldSpaceBadges = new GameObject[5];

        private static readonly Color[] SectorColors = new Color[4]
        {
            new Color(0.12f, 0.85f, 1.00f, 1f), // 0: NE - Cyan
            new Color(1.00f, 0.65f, 0.10f, 1f), // 1: SE - Amber
            new Color(0.92f, 0.35f, 0.95f, 1f), // 2: SW - Magenta
            new Color(0.15f, 0.92f, 0.45f, 1f)  // 3: NW - Emerald
        };

        [Header("Slide 05 - ILS Localizer & Glideslope Beams UI")]
        [SerializeField] private GameObject slide05ControlsPanel;
        [SerializeField] private Slider sliderS5Localizer;
        [SerializeField] private TextMeshProUGUI sliderS5LocVal;
        [SerializeField] private Slider sliderS5Glideslope;
        [SerializeField] private TextMeshProUGUI sliderS5GsVal;
        [SerializeField] private Button btnS5CenterLine;
        [SerializeField] private Image btnS5CenterLineImg;
        [SerializeField] private Image btnS5CenterLineFrame;
        [SerializeField] private GameObject btnS5CenterLineHighlight;
        [SerializeField] private TextMeshProUGUI btnS5CenterLineText;
        [SerializeField] private Button btnS5TriggerGsOut;
        [SerializeField] private Image btnS5TriggerGsOutImg;
        [SerializeField] private Image btnS5TriggerGsOutFrame;
        [SerializeField] private GameObject btnS5TriggerGsOutHighlight;
        [SerializeField] private TextMeshProUGUI btnS5TriggerGsOutText;
        [SerializeField] private TextMeshProUGUI slide05InfoText;
        private GameObject slide05WorldSpaceImagesRoot;
        private GameObject wsImageS5Localizer;
        private GameObject wsImageS5Glideslope;
        private GameObject wsImageS5GlideslopeOut;

        [Header("Slide 06 - Precision Approach Categories UI")]
        [SerializeField] private GameObject slide06ControlsPanel;
        [SerializeField] private Button[] catButtons6 = new Button[5];
        [SerializeField] private Image[] catBtnBgs6 = new Image[5];
        [SerializeField] private TextMeshProUGUI[] catBtnTexts6 = new TextMeshProUGUI[5];
        [SerializeField] private GameObject slide06TablePanel;
        [SerializeField] private Image[] catRowBgs6 = new Image[5];
        [SerializeField] private TextMeshProUGUI[] catRowTexts6 = new TextMeshProUGUI[5];
        [SerializeField] private TextMeshProUGUI slide06InfoText;

        [Header("Slide 06 Category Images (Inspector Configurable)")]
        [Tooltip("Assign 5 GameObjects/Images (Index 0 = CAT I, 1 = CAT II, 2 = CAT IIIA, 3 = CAT IIIB, 4 = CAT IIIC). Clicking a CAT button enables that image!")]
        [SerializeField] private GameObject[] slide06CategoryImages = new GameObject[5];
        [Tooltip("Assign 5 UI Image components (Index 0 = CAT I, 1 = CAT II, etc.)")]
        [SerializeField] private Image[] slide06CategoryUIImages = new Image[5];
        [Tooltip("Optional: Single Image component to display active category sprite")]
        [SerializeField] private Image slide06TargetCategoryImage;
        [SerializeField] private Sprite[] slide06CategorySprites = new Sprite[5];
        private GameObject[] catBtnHighlights6 = new GameObject[5];
        private Image[] catBtnFrames6 = new Image[5];
        private GameObject[] catTableHighlights6 = new GameObject[5];
        private GameObject slide06WorldSpaceImagesRoot;
        private GameObject[] wsImageS6Cats = new GameObject[5];

        [Header("Slide 07 - VOR & Circling Approaches VM(C) UI")]
        [SerializeField] private GameObject slide07ControlsPanel;
        [SerializeField] private Button btnS7DirectVor;
        [SerializeField] private Button btnS7CircleSouth;
        [SerializeField] private Button btnS7LostVisual;
        [SerializeField] private Button btnS7SideAuto;
        [SerializeField] private Button btnS7Side1;
        [SerializeField] private Button btnS7Side2;
        [SerializeField] private Button btnS7Side3;
        [SerializeField] private Button btnS7Side4;
        [SerializeField] private GameObject slide07SideCamRow;
        [SerializeField] private Image imgS7DirectVorBg;
        [SerializeField] private Image imgS7CircleSouthBg;
        [SerializeField] private Image imgS7LostVisualBg;
        [SerializeField] private TextMeshProUGUI txtS7DirectVor;
        [SerializeField] private TextMeshProUGUI txtS7CircleSouth;
        [SerializeField] private TextMeshProUGUI txtS7LostVisual;
        [SerializeField] private TextMeshProUGUI slide07StatusText;
        private GameObject btnS7DirectVorHighlight;
        private GameObject btnS7CircleSouthHighlight;
        private GameObject btnS7LostVisualHighlight;
        private Image btnS7DirectVorFrame;
        private Image btnS7CircleSouthFrame;
        private Image btnS7LostVisualFrame;
        private GameObject slide07WorldSpaceImagesRoot;

        [Header("Slide 08 - Approach Ban (1,000 ft Gate) UI")]
        [SerializeField] private GameObject slide08ControlsPanel;
        [SerializeField] private Slider sliderS8AircraftAlt;
        [SerializeField] private TextMeshProUGUI txtS8AircraftAltVal;
        [SerializeField] private Slider sliderS8ReportedRVR;
        [SerializeField] private TextMeshProUGUI txtS8ReportedRVRVal;
        [SerializeField] private Image imgS8StatusBadge;
        [SerializeField] private TextMeshProUGUI txtS8StatusBadge;
        [SerializeField] private Button btnS8Cleared;
        [SerializeField] private Button btnS8ApproachBan;
        [SerializeField] private Button btnS8Below1000Continuation;
        [SerializeField] private Button btnS8PlayOut;
        private Image imgS8PlayOutBg;
        private TextMeshProUGUI txtS8PlayOut;
        private Slide08_ApproachBanController subscribedSlide08;
        private GameObject btnS8ClearedHighlight;
        private GameObject btnS8ApproachBanHighlight;
        private GameObject btnS8Below1000Highlight;
        private Image btnS8ClearedFrame;
        private Image btnS8ApproachBanFrame;
        private Image btnS8Below1000Frame;
        private GameObject slide08WorldSpaceImagesRoot;

        [Header("Slide 08 Screen Space Images")]
        [SerializeField] private GameObject slide08ScreenSpaceImagesRoot;
        [SerializeField] private GameObject imgS8RvrMinima;
        [SerializeField] private GameObject imgS8Below1000ft;
        [SerializeField] private GameObject imgS8ApproachBanActive;

        [Header("Slide 09 - Procedure Design & Characteristics UI")]
        [SerializeField] private GameObject slide09ControlsPanel;
        [SerializeField] private Slider sliderS09ObstacleLateralOffset;
        [SerializeField] private TextMeshProUGUI txtS09ObstacleLateralOffsetVal;
        [SerializeField] private Slider sliderS09AlongTrackPosition;
        [SerializeField] private TextMeshProUGUI txtS09AlongTrackPositionVal;
        [SerializeField] private Button btnS09LockTower;
        [SerializeField] private Image imgS09LockTowerBg;
        [SerializeField] private GameObject btnS09LockTowerHighlight;
        [SerializeField] private TextMeshProUGUI txtS09LockTowerVal;
        [SerializeField] private Image imgS09StatusBadge;
        [SerializeField] private TextMeshProUGUI txtS09StatusBadge;
        [SerializeField] private TextMeshProUGUI txtS09CalculationCard;

        [Header("Slide 10 - Navigation Aids, Fixes & Tolerances UI")]
        [SerializeField] private GameObject slide10ControlsPanel;
        [SerializeField] private Button btnS10AidNDB;
        [SerializeField] private Image imgS10AidNDBBg;
        [SerializeField] private TextMeshProUGUI txtS10AidNDBLabel;
        [SerializeField] private Button btnS10AidVOR;
        [SerializeField] private Image imgS10AidVORBg;
        [SerializeField] private TextMeshProUGUI txtS10AidVORLabel;
        [SerializeField] private Button btnS10AidILS;
        [SerializeField] private Image imgS10AidILSBg;
        [SerializeField] private TextMeshProUGUI txtS10AidILSLabel;
        [SerializeField] private Slider sliderS10DistanceNM;
        [SerializeField] private TextMeshProUGUI txtS10DistanceNMVal;
        [SerializeField] private Image imgS10StatusBadge;
        [SerializeField] private TextMeshProUGUI txtS10StatusBadge;
        [SerializeField] private TextMeshProUGUI txtS10CalculationCard;

        [Header("Slide 10 World Space Images")]
        [SerializeField] private GameObject slide10WorldSpaceImagesRoot;
        [SerializeField] private GameObject wsImageS10Bexil;
        [SerializeField] private GameObject wsImageS10Kopor;
        [SerializeField] private GameObject wsImageS10Delta;
        [Tooltip("If true, shows text inside Slide10_world_space_images placards. If false, hides child text in Slide10_world_space_images.")]
        [SerializeField] private bool showSlide10WorldSpaceTexts = true;

        [Header("Slide 11 - Standard Terminal Arrival (STAR) UI")]
        [SerializeField] private GameObject slide11ControlsPanel;
        [SerializeField] private Slider sliderS11Progress;
        [SerializeField] private TextMeshProUGUI txtS11ProgressVal;
        [SerializeField] private TextMeshProUGUI txtS11ActiveLegVal;
        [SerializeField] private TextMeshProUGUI txtS11TelemetryVal;
        [SerializeField] private Image imgS11StatusBadge;
        [SerializeField] private TextMeshProUGUI txtS11StatusBadge;

        [Header("Slide 12 - 5 Approach Segments UI")]
        [SerializeField] private GameObject slide12ControlsPanel;
        [SerializeField] private Button btnS12Arrival;
        [SerializeField] private Button btnS12Initial;
        [SerializeField] private Button btnS12Intermediate;
        [SerializeField] private Button btnS12Final;
        [SerializeField] private Button btnS12Missed;
        [SerializeField] private GameObject btnS12ArrivalHighlight;
        [SerializeField] private GameObject btnS12InitialHighlight;
        [SerializeField] private GameObject btnS12IntermediateHighlight;
        [SerializeField] private GameObject btnS12FinalHighlight;
        [SerializeField] private GameObject btnS12MissedHighlight;
        private bool slide12IsArrivalSelected = false;
        [SerializeField] private Image imgS12ArrivalHighlight;
        [SerializeField] private Image imgS12InitialHighlight;
        [SerializeField] private Image imgS12IntermediateHighlight;
        [SerializeField] private Image imgS12FinalHighlight;
        [SerializeField] private Image imgS12MissedHighlight;
        [SerializeField] private TextMeshProUGUI txtS12ActiveSegmentVal;
        [SerializeField] private TextMeshProUGUI txtS12TelemetryVal;
        [SerializeField] private TextMeshProUGUI txtS12MocVal;

        [Header("Slide 13 - System Minima & Minima Calculations UI")]
        [SerializeField] private GameObject slide13ControlsPanel;
        [SerializeField] private Button[] btnS13Facilities = new Button[6];
        [SerializeField] private Image[] imgS13FacilityHighlights = new Image[6];
        [SerializeField] private GameObject[] slide13FacilityButtonHighlights = new GameObject[6];
        [SerializeField] private Slider sliderS13ObstacleHeight;
        [SerializeField] private TextMeshProUGUI txtS13ObstacleHeightVal;
        [SerializeField] private Slider sliderS13GroundSpeed;
        [SerializeField] private TextMeshProUGUI txtS13GroundSpeedVal;
        [SerializeField] private Button btnS13ThresholdDatum;
        [SerializeField] private TextMeshProUGUI txtS13ThresholdDatumVal;
        [SerializeField] private Image imgS13ThresholdDatumBg;
        [SerializeField] private TextMeshProUGUI txtS13CalculationCard;

        [Header("Slide 14 - Track Reversals & Procedure Turns UI")]
        [SerializeField] private GameObject slide14ControlsPanel;
        [SerializeField] private Button[] btnS14Procedures = new Button[4];
        [SerializeField] private Image[] imgS14ProcedureHighlights = new Image[4];
        [SerializeField] private GameObject[] slide14ProcedureButtonHighlights = new GameObject[4];
        [SerializeField] private Button[] btnS14Categories = new Button[2];
        [SerializeField] private Image[] imgS14CategoryHighlights = new Image[2];
        [SerializeField] private Slider sliderS14Speed;
        [SerializeField] private TextMeshProUGUI txtS14SpeedVal;
        [SerializeField] private Button btnS14Replay;
        [SerializeField] private Image imgS14ReplayBg;
        [SerializeField] private TextMeshProUGUI txtS14CalculationCard;
        [SerializeField] private TextMeshProUGUI txtS14ActiveProcVal;

        [Header("Slide 15 - Missed Approach Segments UI")]
        [SerializeField] private GameObject slide15ControlsPanel;
        [SerializeField] private Button btnS15FlyToMAPt;
        [SerializeField] private Image imgS15FlyToMAPtBg;
        [SerializeField] private GameObject btnS15FlyToMAPtHighlight;
        [SerializeField] private Button btnS15TurnEarly;
        [SerializeField] private Image imgS15TurnEarlyBg;
        [SerializeField] private GameObject btnS15TurnEarlyHighlight;
        [SerializeField] private Slider sliderS15GoAroundDist;
        [SerializeField] private TextMeshProUGUI txtS15GoAroundDistVal;
        [SerializeField] private Slider sliderS15ClimbGradient;
        [SerializeField] private TextMeshProUGUI txtS15ClimbGradientVal;
        [SerializeField] private TextMeshProUGUI txtS15CalculationCard;
        [SerializeField] private TextMeshProUGUI txtS15ModeVal;
        [SerializeField] private TextMeshProUGUI txtS15PhaseVal;

        [Header("Slide 16 - RNAV Basic-T Arrival UI")]
        [SerializeField] private GameObject slide16ControlsPanel;
        [SerializeField] private Button btnS16Lpv;
        [SerializeField] private Image imgS16LpvBg;
        [SerializeField] private GameObject btnS16LpvHighlight;
        [SerializeField] private Button btnS16LnavVnav;
        [SerializeField] private Image imgS16LnavVnavBg;
        [SerializeField] private GameObject btnS16LnavVnavHighlight;
        [SerializeField] private Button btnS16Lnav;
        [SerializeField] private Image imgS16LnavBg;
        [SerializeField] private GameObject btnS16LnavHighlight;
        [SerializeField] private Button btnS16Right;
        [SerializeField] private Image imgS16RightBg;
        [SerializeField] private GameObject btnS16RightHighlight;
        [SerializeField] private Button btnS16Left;
        [SerializeField] private Image imgS16LeftBg;
        [SerializeField] private GameObject btnS16LeftHighlight;
        [SerializeField] private Button btnS16Center;
        [SerializeField] private Image imgS16CenterBg;
        [SerializeField] private GameObject btnS16CenterHighlight;
        [SerializeField] private Slider sliderS16Speed;
        [SerializeField] private TextMeshProUGUI txtS16SpeedVal;
        [SerializeField] private TextMeshProUGUI txtS16CalculationCard;
        [SerializeField] private TextMeshProUGUI txtS16RouteVal;
        [SerializeField] private TextMeshProUGUI txtS16MinimaVal;

        [Header("Right Drawer - VO Content")]
        [SerializeField] private TextMeshProUGUI voTranscriptText;
        [SerializeField] private Button btnReplayVO;

        [Header("Voice Over Audio")]
        [SerializeField] private AudioSource voAudioSource;
        [SerializeField] private AudioClip[] slideVoiceClips = new AudioClip[16];
        private bool wasAudioPausedByButton = false;

        [Header("Slide Text Content (Editable in Inspector)")]
        [Tooltip("Slide theory & transcript text content (Element 1 = Slide 01, Element 2 = Slide 02, etc.). Editable directly in inspector without touching code.")]
        [TextArea(3, 10)]
        [SerializeField] private string[] slideTextContents = new string[16];

        [Header("Slide 05 Dynamic Voice Clips")]
        [SerializeField] private AudioClip voSlide05Initial;
        [SerializeField] private AudioClip voSlide05RedGlideslope;

        [Header("Slide 06 Dynamic Voice Clips")]
        [SerializeField] private AudioClip[] voSlide06Categories = new AudioClip[5];

        [Header("Slide 11 Dynamic Voice Clips")]
        [SerializeField] private AudioClip voSlide11Initial;
        [SerializeField] private AudioClip voSlide11IafToIf;
        [SerializeField] private AudioClip voSlide11IfToFaf;
        [SerializeField] private AudioClip voSlide11FafToMapt;
        [SerializeField] private AudioClip voSlide11DhToHolding;

        [Header("Slide 13 Dynamic Voice Clips")]
        [SerializeField] private AudioClip voSlide13Initial;
        [SerializeField] private AudioClip voSlide13Turn45;
        [SerializeField] private AudioClip voSlide13Turn80;
        [SerializeField] private AudioClip voSlide13Base;
        [SerializeField] private AudioClip voSlide13Racetrack;

        [Header("Slide 14 Dynamic Voice Clips")]
        [SerializeField] private AudioClip voSlide14Initial;
        [SerializeField] private AudioClip voSlide14EarlyTurn;

        [Header("Slide 15 Dynamic Voice Clips")]
        [SerializeField] private AudioClip[] voSlide15Minima = new AudioClip[3];

        [Header("Slide 05 Dynamic Text Content (Editable in Inspector)")]
        [TextArea(2, 6)]
        [SerializeField] private string textSlide05Initial;
        [TextArea(2, 6)]
        [SerializeField] private string textSlide05RedGlideslope;

        [Header("Slide 06 Dynamic Text Content (Editable in Inspector)")]
        [TextArea(2, 6)]
        [SerializeField] private string textSlide06Initial;
        [TextArea(2, 6)]
        [SerializeField] private string[] textSlide06Categories = new string[5];

        [Header("Slide 11 Dynamic Text Content (Editable in Inspector)")]
        [TextArea(2, 6)]
        [SerializeField] private string textSlide11Initial;
        [TextArea(2, 6)]
        [SerializeField] private string textSlide11IafToIf;
        [TextArea(2, 6)]
        [SerializeField] private string textSlide11IfToFaf;
        [TextArea(2, 6)]
        [SerializeField] private string textSlide11FafToMapt;
        [TextArea(2, 6)]
        [SerializeField] private string textSlide11DhToHolding;

        [Header("Slide 13 Dynamic Text Content (Editable in Inspector)")]
        [TextArea(2, 6)]
        [SerializeField] private string textSlide13Initial;
        [TextArea(2, 6)]
        [SerializeField] private string textSlide13Turn45;
        [TextArea(2, 6)]
        [SerializeField] private string textSlide13Turn80;
        [TextArea(2, 6)]
        [SerializeField] private string textSlide13Base;
        [TextArea(2, 6)]
        [SerializeField] private string textSlide13Racetrack;

        [Header("Slide 14 Dynamic Text Content (Editable in Inspector)")]
        [TextArea(2, 6)]
        [SerializeField] private string textSlide14Initial;
        [TextArea(2, 6)]
        [SerializeField] private string textSlide14EarlyTurn = "It is not advised to turn before MAPt to avoid terrain/obstacle.";

        [Header("Slide 15 Dynamic Text Content (Editable in Inspector)")]
        [TextArea(2, 6)]
        [SerializeField] private string textSlide15Lpv = "LPV (Localizer Performance with Vertical Guidance): Uses SBAS satellite augmentation to provide precision-like angular lateral and vertical guidance down to a Decision Altitude (DA) of 200 ft, with course sensitivity narrowing as you approach the runway.";
        [TextArea(2, 6)]
        [SerializeField] private string textSlide15LnavVnav = "LNAV/VNAV (Approach with Vertical Guidance \u2014 APV): Combines 2D lateral GNSS guidance with barometric vertical navigation (Baro-VNAV) to fly a stabilized 3\u00b0 glidepath down to a Decision Altitude (DA) of 350 ft, subject to cold-temperature corrections.";
        [TextArea(2, 6)]
        [SerializeField] private string textSlide15Lnav = "LNAV (2D Non-Precision Approach): Provides lateral GNSS guidance only with no vertical glidepath, flown to a Minimum Descent Altitude (MDA) hard floor of 480 ft where the crew must level off or go around if visual references are not acquired.";

        [Header("Right Drawer - Crew Roles")]
        [SerializeField] private TextMeshProUGUI pfRoleText;
        [SerializeField] private TextMeshProUGUI pmRoleText;
        [SerializeField] private TextMeshProUGUI atcRoleText;


        [Header("Modern UI - Left Introduction Drawer")]
        [SerializeField] private GameObject leftDrawerHeader;
        [SerializeField] private Button btnLeftDropdownToggle;
        [SerializeField] private TextMeshProUGUI txtLeftHeading;
        [SerializeField] private GameObject imgLeftChevronDown;
        [SerializeField] private GameObject imgLeftChevronUp;
        [SerializeField] private GameObject introPanel;
        [SerializeField] private TextMeshProUGUI txtIntroTitle;
        [SerializeField] private TextMeshProUGUI txtIntroNumber;
        [SerializeField] private TextMeshProUGUI txtIntroTheory;
        [SerializeField] private TMP_Text guideExplanationText;

        [Header("ModuleUI VO Button, Panel & Live Anim")]
        [SerializeField] private Button voToggleButton;
        [SerializeField] private GameObject voTextPanelRoot;
        [SerializeField] private Animator liveAnimAnimator;
        [SerializeField] private Button tabExplanationButton;
        [SerializeField] private Button tabAboutButton;
        [SerializeField] private float voPanelGapAbovePanel = 12f;
        [SerializeField] private float voPanelAnimDuration = 0.28f;
        [Tooltip("Editable per-slide Definitions shown when Tab_About is clicked (Element 0 = Slide 01 .. Element 13 = Slide 14)")]
        [TextArea(3, 6)]
        [SerializeField] private string[] slideAboutDefinitions = new string[]
        {
            "<b>RVR (Runway Visual Range):</b> The range over which the pilot of an aircraft on the centreline of a runway can see the runway surface markings or the lights delineating the runway.\n<b>Decision Height (DH):</b> A specified height in a 3D instrument approach operation at which a missed approach must be initiated if the required visual reference has not been established.",
            "<b>Straight-In Approach:</b> An instrument approach in which the final approach track is aligned within 30° of the runway centreline.\n<b>DA/H vs MDA/H:</b> Decision Altitude/Height applies to 3D approaches (with glideslope); Minimum Descent Altitude/Height applies to 2D non-precision approaches.",
            "<b>IAF (Initial Approach Fix):</b> The fix where the instrument approach procedure begins.\n<b>Visual Segment:</b> The final portion of an approach flown by external visual reference after acquiring the runway environment at or above DA/MDA.",
            "<b>MSA (Minimum Sector Altitude):</b> The lowest altitude providing at least 1,000 ft (300 m) of Minimum Obstacle Clearance (MOC) within 25 NM of the homing facility.\n<b>MOC:</b> Minimum Obstacle Clearance vertical buffer above the highest obstacle in the sector.",
            "<b>ILS Localizer (LOC):</b> Provides lateral centerline guidance (typically ±2.5°).\n<b>ILS Glideslope (GS):</b> Provides vertical descent guidance (typically 3.0°), giving precision 3D guidance down to CAT I/II/III Decision Height.",
            "<b>CDFA (Continuous Descent Final Approach):</b> Flying a non-precision final approach as a continuous descent without level-off at MDA/H.\n<b>Dive & Drive:</b> Descending to MDA early and flying level until the MAPt, which increases workload and CFIT risk.",
            "<b>Circling Approach:</b> An extension of an instrument approach procedure providing visual circling manoeuvring to align with a runway not suitable for a straight-in landing.\n<b>Visual Contact:</b> Must be maintained continuously; loss of visual reference requires an immediate missed approach.",
            "<b>Approach Ban (EASA CAT.OP.MPA.305):</b> An approach may not be continued below 1,000 ft AAL if reported RVR is below the required minimum (550 m CAT I).\n<b>Below 1,000 ft:</b> If RVR drops below minima after passing 1,000 ft AAL, the pilot may continue to DA/H.",
            "<b>Primary Area:</b> Central 50% of the protected corridor width receiving full 100% MOC.\n<b>Secondary Area:</b> Outer 25% on each side where MOC tapers linearly from 100% at the inner edge to 0% at the outer boundary.",
            "<b>STAR (Standard Terminal Arrival Route):</b> A designated IFR arrival route linking a significant point (usually on an ATS route) with a point from which a published instrument approach procedure can be commenced (typically the IAF).",
            "<b>Five Approach Segments:</b> Arrival (en-route to IAF), Initial (IAF to IF), Intermediate (IF to FAF), Final (FAF to MAPt/runway), and Missed Approach (MAPt to holding/en-route).",
            "<b>OCH (Obstacle Clearance Height):</b> The lowest height above aerodrome/threshold elevation used in establishing compliance with obstacle clearance criteria.\n<b>System Minima:</b> The lowest DH/MDH permitted for a given aid regardless of lower OCH; the higher value governs.",
            "<b>Procedure Turn / Base Turn:</b> A reversal manoeuvre used to reverse direction onto the inbound track (45°/180°, 80°/260°, or Base Turn) when no direct alignment is available.",
            "<b>Missed Approach Segments:</b> Initial (MAPt to SOC), Intermediate (SOC to point where 50 m MOC is reached; straight track), and Final (50 m MOC to missed approach altitude; turns permitted).",
            "<b>RNAV Basic-T (GNSS):</b> A T-shaped approach layout with Left, Center, and Right IAFs feeding the IF/FAF, enabling straight-in RNP/RNAV approaches without conventional ground-based reversal procedures."
        };
        [Header("Bottom Learning Panel (StepTitle & TaskDescription)")]
        [SerializeField] private GameObject bottomLearningPanel;
        [SerializeField] private TMP_Text txtBottomStepTitle;
        [SerializeField] private TMP_Text txtBottomTaskDescription;
        [Tooltip("Editable per-slide TaskDescription prompts (Element 0 = Slide 01 .. Element 14 = Slide 15)")]
        [TextArea(2, 4)]
        [SerializeField] private string[] slideTaskDescriptions = new string[]
        {
            "Click the 4 scenario buttons (Clear View, Fog View, Night View, Parallel Runways) to observe how low-visibility and night cues affect approach framing.",
            "Switch between DA (Precision) and MDA (Non-Precision) modes, and drag the Track Offset Angle and Point 3 sliders to inspect Straight-In vs Circling limits.",
            "Click each Aircraft Speed Category button (Cat A through Cat E) to compare approach speeds (Vat), turn radii, and protected airspace widths.",
            "Select each MSA Sector button to inspect the controlling obstacle, 1,000 ft MOC buffer, and protected entry racetrack.",
            "Drag the Localizer and Glideslope sliders to displace the aircraft/path, click Centerline to re-align, or click Trigger GS Out to simulate Glideslope Failure.",
            "Click each ILS Category button (CAT I, CAT II, CAT IIIA, CAT IIIB, CAT IIIC) to compare Decision Height (DH), RVR minima, and runway lighting.",
            "Click Direct VOR, Circle South, and Lost Visual to observe straight-in landing, visual circling, and missed approach on loss of visual contact.",
            "Wait for the pause at the 1,000 ft Gate, adjust Altitude & RVR, click Play Out, then at the DA/DH Gate answer whether you can see the runway.",
            "Drag the Obstacle Lateral Offset slider to move the tower between Primary (100% MOC) and Secondary (tapered MOC) areas, and orbit/zoom in Side View.",
            "Drag the STAR Progress slider (or watch the flight) to step through LOREL, BEXIL, KOPOR, and IAF DELTA where the STAR terminates.",
            "Click Initial, Intermediate, Final, and Missed Approach buttons to inspect each segment's protected airspace and flight profile.",
            "Switch between Precision and Non-Precision modes and adjust the OCH slider to see whether OCH or System Minima governs the final DA/DH or MDA/MDH.",
            "Click 45°/180°, 80°/260°, Base Turn, and Racetrack buttons to compare procedure turn geometry, live heading, and runway rollout.",
            "Switch between Standard Missed Approach (3 Phases) and Early Turn Hazard to compare safe obstacle clearance against an unlawful early turn.",
            "Click Left IAF, Center IAF, and Right IAF buttons to watch how RNAV Basic-T routes the aircraft into the IF/FAF without a procedure turn."
        };
        private RectTransform voToggleButtonRect;
        private RectTransform voTextPanelRect;
        private CanvasGroup voTextPanelCanvasGroup;
        private Vector2 voToggleButtonOriginalPos;
        private Vector2 voTextPanelOpenPos;
        private bool hasCachedVoPositions = false;
        private bool isVoPanelOpen = true;
        private bool isAboutTabActive = false;
        private string currentVoExplanationText = string.Empty;
        private Coroutine voPanelAnimCoroutine;
        private bool isAutoBindingLeftUI = false;
        private bool hasAttemptedLeftUiBind = false;
        private bool isUpdatingFormulaText = false;

        private struct SlideButtonHighlightBinding
        {
            public GameObject highlightObj;
            public TMP_Text[] tmpTexts;
            public Color[] origTmpColors;
            public UnityEngine.UI.Text[] legacyTexts;
            public Color[] origLegacyColors;
        }
        private readonly List<SlideButtonHighlightBinding> activeSlideButtonBindings = new List<SlideButtonHighlightBinding>();
        private readonly Dictionary<TMP_Text, Color> originalSlideBtnTmpColors = new Dictionary<TMP_Text, Color>();
        private readonly Dictionary<UnityEngine.UI.Text, Color> originalSlideBtnLegacyColors = new Dictionary<UnityEngine.UI.Text, Color>();
        private GameObject lastBoundSlideBody = null;

        // Slide 03 Show_Table toggle references
        private GameObject slide03TableObj;
        private Button btnS3ShowTable;
        private GameObject imgS3ShowTableHighlight;
        private GameObject txtS3ShowTableLabel;
        private GameObject txtS3HideTableLabel;
        private bool isSlide03TableVisible = false;
        [UnityEngine.Serialization.FormerlySerializedAs("btnIntroReadAloud")]
        [SerializeField] private Button btnSkipVO;
        [SerializeField] private Button btnIntroReadAloud;
        [SerializeField] private bool isLeftDrawerOpen = true;
        [SerializeField] private GameObject lowerStatusBox;
        [SerializeField] private TextMeshProUGUI txtLowerStatus;

        [Header("HSI Modal (Slide 05 Exclusive)")]
        [SerializeField] private GameObject hsiModal;

        [Header("Live Readings Settings")]
        [Tooltip("Global font size for all live reading text components across all slides. Adjust here in the Inspector to fit your UI layout.")]
        [Range(10f, 32f)]
        [SerializeField] private float liveReadingsFontSize = 18f;

        [Tooltip("If true, does not override font sizes in code, preserving whatever font size is set directly on each TMP component in the Unity Inspector.")]
        [SerializeField] private bool useComponentFontSize = false;

        [Header("Modern UI - Right Interactive Drawer")]
        [SerializeField] private GameObject interactiveDrawerHeader;
        [SerializeField] private Button btnInteractiveDropdownToggle;
        [SerializeField] private RectTransform imgDropdownChevron;
        [SerializeField] private GameObject imgDropdownChevronUp;
        [SerializeField] private GameObject interactiveDrawerBody;
        [SerializeField] private bool isInteractiveDrawerOpen = true;

        [Header("Modern UI - Slide 01 Scenario Buttons & Highlights")]
        [SerializeField] private GameObject imgS1ClearHighlight;
        [SerializeField] private GameObject imgS1FogHighlight;
        [SerializeField] private GameObject imgS1NightHighlight;
        [SerializeField] private GameObject imgS1ParallelHighlight;

        [Header("Modern UI - Slide 02 Live Readings")]
        [SerializeField] private GameObject slide02LiveReadingsPanel;
        [SerializeField] private TextMeshProUGUI txtS2LiveAngle;
        [SerializeField] private TextMeshProUGUI txtS2LiveClassification;
        [SerializeField] private TextMeshProUGUI txtS2LiveMinimaGate;

        [Header("Right Drawer - Sticky Navigation")]
        [SerializeField] private Button btnPrevScene;
        [SerializeField] private Button btnNextScene;

        [Header("Closing Panel")]
        [SerializeField] private GameObject closingPanel;
        [SerializeField] private Button btnRestartModule;
        [SerializeField] private AudioClip closingVoiceClip;

        private bool hasCompletedCourse = false;
        public bool IsClosingPanelActive => closingPanel != null && closingPanel.activeSelf;

        public void EnsureClosingPanelBound()
        {
            if (closingPanel == null)
            {
                var uiRoot = GameObject.Find("ATPL_UI_Root");
                if (uiRoot != null)
                {
                    var tr = uiRoot.transform.Find("Closing_Panel");
                    if (tr != null) closingPanel = tr.gameObject;
                }
            }

            if (closingPanel == null)
            {
                var allTransforms = GetComponentsInChildren<Transform>(true);
                foreach (var t in allTransforms)
                {
                    if (t.name == "Closing_Panel" || t.name == "ClosingPanel")
                    {
                        closingPanel = t.gameObject;
                        break;
                    }
                }
            }

            if (closingPanel == null)
            {
                var rootObjs = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
                foreach (var root in rootObjs)
                {
                    var trs = root.GetComponentsInChildren<Transform>(true);
                    foreach (var t in trs)
                    {
                        if (t.name == "Closing_Panel" || t.name == "ClosingPanel")
                        {
                            closingPanel = t.gameObject;
                            break;
                        }
                    }
                    if (closingPanel != null) break;
                }
            }

            if (closingPanel != null)
            {
                if (btnRestartModule == null)
                {
                    var buttons = closingPanel.GetComponentsInChildren<Button>(true);
                    foreach (var b in buttons)
                    {
                        if (b.name.Equals("Restart", StringComparison.OrdinalIgnoreCase) ||
                            b.name.IndexOf("Restart", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            btnRestartModule = b;
                            break;
                        }
                    }
                    if (btnRestartModule == null && buttons.Length > 0)
                    {
                        btnRestartModule = buttons[0];
                    }
                }

                if (btnRestartModule != null)
                {
                    btnRestartModule.onClick.RemoveListener(RestartModule);
                    btnRestartModule.onClick.AddListener(RestartModule);
                }
            }
        }

        public void ShowClosingPanel()
        {
            hasCompletedCourse = true;
            StopVoiceOver();
            if (liveAnimAnimator != null) liveAnimAnimator.speed = 0f;
            MHCockpit.ModuleUI.HamburgerMenu.CloseActive();
            DisableModuleUIInteraction();

            EnsureClosingPanelBound();
            if (closingPanel != null)
            {
                HideOtherPanelsForClosing();
                closingPanel.SetActive(true);
                closingPanel.transform.SetAsLastSibling();
                var closingCg = closingPanel.GetComponent<CanvasGroup>();
                if (closingCg == null) closingCg = closingPanel.AddComponent<CanvasGroup>();
                closingCg.ignoreParentGroups = true;
                closingCg.interactable = true;
                closingCg.blocksRaycasts = true;
                PlayClosingVoiceOver();
                Debug.Log("[ATPL_UIManager] Closing_Panel enabled successfully.");
            }
            else
            {
                Debug.LogWarning("[ATPL_UIManager] ShowClosingPanel called but Closing_Panel was not found!");
            }
        }

        private void DisableModuleUIInteraction()
        {
            GameObject canvasScreenSpace = GameObject.Find("Canvas Screen Space");
            MHCockpit.ModuleUI.ModuleUIRoot moduleRoot = canvasScreenSpace != null
                ? canvasScreenSpace.GetComponentInChildren<MHCockpit.ModuleUI.ModuleUIRoot>(true)
                : null;
            if (moduleRoot == null)
            {
                moduleRoot = FindFirstObjectByType<MHCockpit.ModuleUI.ModuleUIRoot>();
            }
            if (moduleRoot == null) return;

            var cg = moduleRoot.GetComponent<CanvasGroup>();
            if (cg == null) cg = moduleRoot.gameObject.AddComponent<CanvasGroup>();
            cg.interactable = false;
            cg.blocksRaycasts = false;

            foreach (var ks in moduleRoot.GetComponentsInChildren<MHCockpit.ModuleUI.KeyboardShortcuts>(true))
            {
                ks.enabled = false;
            }
        }

        private void HideOtherPanelsForClosing()
        {
            if (closingPanel == null) return;

            var keepChain = new HashSet<Transform>();
            Transform curr = closingPanel.transform;
            while (curr != null)
            {
                keepChain.Add(curr);
                curr = curr.parent;
            }

            // Disable all sibling UI panels along the ancestor chain up to Canvas Screen Space / ModuleUI
            curr = closingPanel.transform;
            while (curr != null && curr.parent != null)
            {
                Transform parent = curr.parent;
                for (int i = 0; i < parent.childCount; i++)
                {
                    Transform sibling = parent.GetChild(i);
                    if (sibling != null && !keepChain.Contains(sibling))
                    {
                        sibling.gameObject.SetActive(false);
                    }
                }
                if (parent.name == "Canvas Screen Space" || parent.GetComponent<Canvas>() != null)
                {
                    break;
                }
                curr = parent;
            }

            // Also ensure any known panel roots outside that hierarchy are hidden
            if (leftDrawerHeader != null) leftDrawerHeader.SetActive(false);
            if (interactiveDrawerBody != null) interactiveDrawerBody.SetActive(false);
            if (interactiveDrawerHeader != null) interactiveDrawerHeader.SetActive(false);
            if (voTextPanelRoot != null) voTextPanelRoot.SetActive(false);
            if (voToggleButton != null) voToggleButton.gameObject.SetActive(false);
            if (bottomLearningPanel != null) bottomLearningPanel.SetActive(false);
            if (cameraBarAnimCoroutine != null)
            {
                StopCoroutine(cameraBarAnimCoroutine);
                cameraBarAnimCoroutine = null;
            }
            isCameraBarOpen = false;
            if (cameraQuickBarRoot != null) cameraQuickBarRoot.SetActive(false);
            if (btnCamToggle != null) btnCamToggle.gameObject.SetActive(false);

            var s16 = FindFirstObjectByType<Slide16_RNAVBasicTController>();
            if (s16 != null) s16.DeactivateSlide16();

            var slide15Img = GameObject.Find("Slide15_image") ?? GameObject.Find("Slide15_images") ?? GameObject.Find("Slide15_Image");
            if (slide15Img != null) slide15Img.SetActive(false);
        }

        private void PlayClosingVoiceOver()
        {
            if (closingVoiceClip == null)
            {
#if UNITY_EDITOR
                closingVoiceClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/New_UI/Closing_VO.mp3");
#endif
                if (closingVoiceClip == null)
                {
                    closingVoiceClip = Resources.Load<AudioClip>("Closing_VO")
                                    ?? Resources.Load<AudioClip>("Voice_clips/Closing_VO");
                }
            }
            if (closingVoiceClip == null) return;

            EnsureVoiceAudioSource();
            if (voAudioSource != null)
            {
                voAudioSource.Stop();
                voAudioSource.clip = closingVoiceClip;
                voAudioSource.volume = PlayerPrefs.GetInt("ModuleUI.Muted", 0) == 1 ? 0f : 1f;
                voAudioSource.Play();
            }
        }

        public void RestartModule()
        {
            StopVoiceOver();
            Debug.Log("[ATPL_UIManager] Restart button clicked - reloading scene to reset module...");
            var activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(activeScene.name))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(activeScene.name);
            }
            else if (activeScene.buildIndex >= 0)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(activeScene.buildIndex);
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("ATPL_Training_Engine");
            }
        }

        private int activeTabIndex = 0; // 0 = Lab, 1 = VO, 2 = Crew
        private ATPLSceneData activeSceneData;
        public ATPLSceneData ActiveSceneData => activeSceneData;

        private void Awake()
        {
            Instance = this;
            EnsureYellowModuleUIActive();
            SetupButtonListeners();
            AutoBindLeftSideUI();
            AutoBindRightSideUI();
            AutoBindCameraBar();
            AutoBindVoButtonAndPanel();
            AutoBindBottomLearningPanel();
            EnforceAllPanelsWidth();
            EnsureVoiceAudioSource();
            EnsureAllVoiceClipsLoaded();
            EnsureClosingPanelBound();
            if (closingPanel != null) closingPanel.SetActive(false);
        }

        private void Start()
        {
            AutoBindLeftSideUI();
            AutoBindRightSideUI();
            AutoBindCameraBar();
            AutoBindVoButtonAndPanel();
            AutoBindBottomLearningPanel();
            EnforceAllPanelsWidth();
            EnsureVoiceAudioSource();
            EnsureAllVoiceClipsLoaded();
            EnsureClosingPanelBound();
            if (closingPanel != null && !hasCompletedCourse) closingPanel.SetActive(false);
        }

        private void OnDisable()
        {
            StopVoiceOver();
        }

        private Sprite LoadUISprite(string baseName, string guid = null)
        {
            Sprite spr = Resources.Load<Sprite>("Approach_UI/" + baseName);
            if (spr == null) spr = Resources.Load<Sprite>("Approach_UI/" + baseName.Trim());
            if (spr != null) return spr;

#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(guid))
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(path))
                {
                    spr = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (spr != null) return spr;
                }
            }
            spr = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/New_UI/Approach_procedures_UI(new)/" + baseName + ".png");
            if (spr == null) spr = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/New_UI/Approach_procedures_UI(new)/" + baseName.Trim() + ".png");
            if (spr != null) return spr;
#endif
            return null;
        }

        private Coroutine dropdownAnimCoroutine = null;
        private bool collapsedBySlide07LostVisual = false;

        public void ToggleInteractiveDrawer()
        {
            collapsedBySlide07LostVisual = false;
            SetInteractiveDrawerOpen(!isInteractiveDrawerOpen, true);
        }

        public void SetInteractiveDrawerOpen(bool open, bool animated = true)
        {
            isInteractiveDrawerOpen = open;

            if (dropdownAnimCoroutine != null)
            {
                StopCoroutine(dropdownAnimCoroutine);
                dropdownAnimCoroutine = null;
            }

            // Immediately swap chevron images without changing rotation
            if (imgDropdownChevron != null)
            {
                imgDropdownChevron.localEulerAngles = Vector3.zero;
                imgDropdownChevron.gameObject.SetActive(open);
            }
            if (imgDropdownChevronUp != null)
            {
                imgDropdownChevronUp.SetActive(!open);
            }

            if (interactiveDrawerBody == null) return;

            if (!animated)
            {
                interactiveDrawerBody.SetActive(open);
                RectTransform rt = interactiveDrawerBody.GetComponent<RectTransform>();
                if (rt != null) rt.localScale = open ? Vector3.one : new Vector3(1f, 0f, 1f);

                CanvasGroup cg = interactiveDrawerBody.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = open ? 1f : 0f;
                    cg.interactable = open;
                    cg.blocksRaycasts = open;
                }
                return;
            }

            dropdownAnimCoroutine = StartCoroutine(AnimateInteractiveDropdownRoutine(open));
        }

        private System.Collections.IEnumerator AnimateInteractiveDropdownRoutine(bool open)
        {
            if (interactiveDrawerBody == null) yield break;

            CanvasGroup cg = interactiveDrawerBody.GetComponent<CanvasGroup>();
            if (cg == null) cg = interactiveDrawerBody.AddComponent<CanvasGroup>();

            RectTransform rt = interactiveDrawerBody.GetComponent<RectTransform>();

            // Ensure pivot is top-center (0.5, 1) so it rolls down from underneath the header
            if (rt != null && (Mathf.Abs(rt.pivot.x - 0.5f) > 0.01f || Mathf.Abs(rt.pivot.y - 1f) > 0.01f))
            {
                Vector2 diff = new Vector2(0.5f, 1f) - rt.pivot;
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition += new Vector2(diff.x * rt.rect.width, diff.y * rt.rect.height);
            }

            if (open)
            {
                interactiveDrawerBody.SetActive(true);
            }

            // Swap chevron images without rotation
            if (imgDropdownChevron != null)
            {
                imgDropdownChevron.localEulerAngles = Vector3.zero;
                imgDropdownChevron.gameObject.SetActive(open);
            }
            if (imgDropdownChevronUp != null)
            {
                imgDropdownChevronUp.SetActive(!open);
            }

            float duration = 0.28f;
            float elapsed = 0f;

            float startScaleY = rt != null ? rt.localScale.y : (open ? 0f : 1f);
            float targetScaleY = open ? 1f : 0f;

            float startAlpha = cg.alpha;
            float targetAlpha = open ? 1f : 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // DOTween-style cubic ease-out: 1 - (1 - t)^3
                float ease = 1f - Mathf.Pow(1f - t, 3f);

                if (rt != null)
                {
                    rt.localScale = new Vector3(1f, Mathf.Lerp(startScaleY, targetScaleY, ease), 1f);
                }
                cg.alpha = Mathf.Lerp(startAlpha, targetAlpha, ease);

                yield return null;
            }

            if (rt != null)
            {
                rt.localScale = open ? Vector3.one : new Vector3(1f, 0f, 1f);
            }
            cg.alpha = targetAlpha;
            cg.interactable = open;
            cg.blocksRaycasts = open;

            if (imgDropdownChevron != null)
            {
                imgDropdownChevron.localEulerAngles = Vector3.zero;
                imgDropdownChevron.gameObject.SetActive(open);
            }
            if (imgDropdownChevronUp != null)
            {
                imgDropdownChevronUp.SetActive(!open);
            }

            if (!open)
            {
                interactiveDrawerBody.SetActive(false);
            }

            dropdownAnimCoroutine = null;
        }

        private Coroutine leftDropdownAnimCoroutine = null;

        public void ToggleLeftDrawer()
        {
            SetLeftDrawerOpen(!isLeftDrawerOpen, true);
        }

        public void SetLeftDrawerOpen(bool open, bool animated = true)
        {
            isLeftDrawerOpen = open;

            if (leftDropdownAnimCoroutine != null)
            {
                StopCoroutine(leftDropdownAnimCoroutine);
                leftDropdownAnimCoroutine = null;
            }

            if (imgLeftChevronDown != null) imgLeftChevronDown.SetActive(open);
            if (imgLeftChevronUp != null) imgLeftChevronUp.SetActive(!open);

            if (introPanel == null) return;

            if (!animated)
            {
                introPanel.SetActive(open);
                RectTransform rt = introPanel.GetComponent<RectTransform>();
                if (rt != null) rt.localScale = open ? Vector3.one : new Vector3(1f, 0f, 1f);

                CanvasGroup cg = introPanel.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = open ? 1f : 0f;
                    cg.interactable = open;
                    cg.blocksRaycasts = open;
                }
                return;
            }

            leftDropdownAnimCoroutine = StartCoroutine(AnimateLeftDropdownRoutine(open));
        }

        private System.Collections.IEnumerator AnimateLeftDropdownRoutine(bool open)
        {
            if (introPanel == null) yield break;

            CanvasGroup cg = introPanel.GetComponent<CanvasGroup>();
            if (cg == null) cg = introPanel.AddComponent<CanvasGroup>();

            RectTransform rt = introPanel.GetComponent<RectTransform>();

            // Ensure pivot is top-center (0.5, 1) so it rolls down from underneath the header
            if (rt != null && (Mathf.Abs(rt.pivot.x - 0.5f) > 0.01f || Mathf.Abs(rt.pivot.y - 1f) > 0.01f))
            {
                Vector2 diff = new Vector2(0.5f, 1f) - rt.pivot;
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition += new Vector2(diff.x * rt.rect.width, diff.y * rt.rect.height);
            }

            if (open)
            {
                introPanel.SetActive(true);
            }

            if (imgLeftChevronDown != null) imgLeftChevronDown.SetActive(open);
            if (imgLeftChevronUp != null) imgLeftChevronUp.SetActive(!open);

            float duration = 0.28f;
            float elapsed = 0f;

            float startScaleY = rt != null ? rt.localScale.y : (open ? 0f : 1f);
            float targetScaleY = open ? 1f : 0f;

            float startAlpha = cg.alpha;
            float targetAlpha = open ? 1f : 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);

                if (rt != null)
                {
                    rt.localScale = new Vector3(1f, Mathf.Lerp(startScaleY, targetScaleY, ease), 1f);
                }
                cg.alpha = Mathf.Lerp(startAlpha, targetAlpha, ease);

                yield return null;
            }

            if (rt != null)
            {
                rt.localScale = open ? Vector3.one : new Vector3(1f, 0f, 1f);
            }
            cg.alpha = targetAlpha;
            cg.interactable = open;
            cg.blocksRaycasts = open;

            if (imgLeftChevronDown != null) imgLeftChevronDown.SetActive(open);
            if (imgLeftChevronUp != null) imgLeftChevronUp.SetActive(!open);

            if (!open)
            {
                introPanel.SetActive(false);
            }

            leftDropdownAnimCoroutine = null;
        }

        public void ApplyLiveReadingFontSize(TextMeshProUGUI tmp)
        {
            if (tmp == null) return;
            tmp.color = Color.white;
            if (!useComponentFontSize && liveReadingsFontSize > 0f)
            {
                tmp.fontSize = liveReadingsFontSize;
            }
        }

        public void ApplyAllLiveReadingFontSizes()
        {
            ApplyLiveReadingFontSize(txtS2LiveAngle);
            ApplyLiveReadingFontSize(txtS2LiveClassification);
            ApplyLiveReadingFontSize(txtS2LiveMinimaGate);

            if (sliderS2AngleVal != null) sliderS2AngleVal.color = Color.white;
            if (sliderS2Point3ZVal != null) sliderS2Point3ZVal.color = Color.white;
            if (sliderS5LocVal != null) sliderS5LocVal.color = Color.white;
            if (sliderS5GsVal != null) sliderS5GsVal.color = Color.white;
            if (labFormulaText != null) labFormulaText.color = Color.white;

            if (txtS8AircraftAltVal != null) txtS8AircraftAltVal.color = Color.white;
            if (txtS8ReportedRVRVal != null) txtS8ReportedRVRVal.color = Color.white;
            if (txtS8StatusBadge != null) txtS8StatusBadge.color = Color.white;

            if (txtS09ObstacleLateralOffsetVal != null) txtS09ObstacleLateralOffsetVal.color = Color.white;
            if (txtS09AlongTrackPositionVal != null) txtS09AlongTrackPositionVal.color = Color.white;
            if (txtS09LockTowerVal != null) txtS09LockTowerVal.color = Color.white;
            ApplyLiveReadingFontSize(txtS09StatusBadge);
            ApplyLiveReadingFontSize(txtS09CalculationCard);

            if (txtS10DistanceNMVal != null) txtS10DistanceNMVal.color = Color.white;
            if (txtS10StatusBadge != null) txtS10StatusBadge.color = Color.white;
            if (txtS10CalculationCard != null) txtS10CalculationCard.color = Color.white;

            if (txtS11ProgressVal != null) txtS11ProgressVal.color = Color.white;
            ApplyLiveReadingFontSize(txtS11ActiveLegVal);
            ApplyLiveReadingFontSize(txtS11TelemetryVal);
            if (txtS11StatusBadge != null) txtS11StatusBadge.color = Color.white;

            ApplyLiveReadingFontSize(txtS12ActiveSegmentVal);
            ApplyLiveReadingFontSize(txtS12TelemetryVal);
            if (txtS12MocVal != null) txtS12MocVal.color = Color.white;

            if (txtS13ObstacleHeightVal != null) txtS13ObstacleHeightVal.color = Color.white;
            if (txtS13GroundSpeedVal != null) txtS13GroundSpeedVal.color = Color.white;
            if (txtS13ThresholdDatumVal != null) txtS13ThresholdDatumVal.color = Color.white;
            if (txtS13CalculationCard != null) txtS13CalculationCard.color = Color.white;

            if (txtS14SpeedVal != null) txtS14SpeedVal.color = Color.white;
            ApplyLiveReadingFontSize(txtS14ActiveProcVal);
            ApplyLiveReadingFontSize(txtS14CalculationCard);

            if (txtS15GoAroundDistVal != null) txtS15GoAroundDistVal.color = Color.white;
            if (txtS15ClimbGradientVal != null) txtS15ClimbGradientVal.color = Color.white;
            ApplyLiveReadingFontSize(txtS15ModeVal);
            ApplyLiveReadingFontSize(txtS15PhaseVal);
            ApplyLiveReadingFontSize(txtS15CalculationCard);

            if (txtS16SpeedVal != null) txtS16SpeedVal.color = Color.white;
            ApplyLiveReadingFontSize(txtS16RouteVal);
            ApplyLiveReadingFontSize(txtS16MinimaVal);
            ApplyLiveReadingFontSize(txtS16CalculationCard);
        }

        private void OnValidate()
        {
            ApplyAllLiveReadingFontSizes();
            if (activeSceneData != null)
            {
                string updatedText = GetSlideTextContent(activeSceneData.id, activeSceneData.theory);
                if (activeSceneData.id == 5 && !string.IsNullOrEmpty(textSlide05Initial)) updatedText = textSlide05Initial;
                else if (activeSceneData.id == 11 && !string.IsNullOrEmpty(textSlide11Initial)) updatedText = textSlide11Initial;
                else if (activeSceneData.id == 13 && !string.IsNullOrEmpty(textSlide13Initial)) updatedText = textSlide13Initial;
                else if (activeSceneData.id == 14 && !string.IsNullOrEmpty(textSlide14Initial)) updatedText = textSlide14Initial;

                if (txtIntroTheory != null) txtIntroTheory.text = updatedText;
                SyncGuideExplanationVoText(updatedText);
                if (Application.isPlaying) UpdateBottomLearningPanel(activeSceneData);
                if (voTranscriptText != null) voTranscriptText.text = updatedText;
                if (labFormulaText != null && string.IsNullOrEmpty(activeSceneData.formulaTemplate))
                {
                    labFormulaText.text = updatedText;
                }
            }
        }

        public void EnsureModernUIHierarchy()
        {
            AutoBindLeftSideUI();
            AutoBindRightSideUI();
        }

        public void AutoBindLeftSideUI()
        {
            // 1. Locate LeftSide parent
            GameObject leftSideObj = GameObject.Find("LeftSide");

            // 2. Locate Drop_down_panel (Left Header)
            if (leftDrawerHeader == null)
            {
                if (leftSideObj != null)
                {
                    var h = leftSideObj.transform.Find("Drop_down_panel") ?? leftSideObj.transform.Find("Dropdown_panel") ?? leftSideObj.transform.Find("LeftHeader");
                    if (h != null) leftDrawerHeader = h.gameObject;
                }
                if (leftDrawerHeader == null)
                {
                    leftDrawerHeader = GameObject.Find("Drop_down_panel");
                }
            }

            if (leftDrawerHeader != null)
            {
                btnLeftDropdownToggle = leftDrawerHeader.GetComponent<Button>();
                if (btnLeftDropdownToggle == null)
                {
                    btnLeftDropdownToggle = leftDrawerHeader.AddComponent<Button>();
                    var img = leftDrawerHeader.GetComponent<Image>();
                    if (img != null)
                    {
                        btnLeftDropdownToggle.targetGraphic = img;
                    }
                }

                // Heading text inside Drop_down_panel
                if (txtLeftHeading == null)
                {
                    var hdg = leftDrawerHeader.transform.Find("Heading") ?? leftDrawerHeader.transform.Find("Title");
                    if (hdg != null)
                    {
                        txtLeftHeading = hdg.GetComponentInChildren<TextMeshProUGUI>();
                        if (txtLeftHeading != null) txtLeftHeading.raycastTarget = false;
                    }
                }

                // Chevrons inside Drop_down_panel
                if (imgLeftChevronDown == null)
                {
                    var cd = leftDrawerHeader.transform.Find("DropdownChevron (1)") ?? leftDrawerHeader.transform.Find("DropdownChevron") ?? leftDrawerHeader.transform.Find("Chevron_down");
                    if (cd != null)
                    {
                        imgLeftChevronDown = cd.gameObject;
                        var img = cd.GetComponent<Image>();
                        if (img != null) img.raycastTarget = false;
                    }
                }

                if (imgLeftChevronUp == null)
                {
                    var cu = leftDrawerHeader.transform.Find("DropdownChevron_up (1)") ?? leftDrawerHeader.transform.Find("DropdownChevron_up") ?? leftDrawerHeader.transform.Find("DropdownChevronUp");
                    if (cu != null)
                    {
                        imgLeftChevronUp = cu.gameObject;
                        var img = cu.GetComponent<Image>();
                        if (img != null) img.raycastTarget = false;
                    }
                }

                btnLeftDropdownToggle.onClick.RemoveAllListeners();
                btnLeftDropdownToggle.onClick.AddListener(ToggleLeftDrawer);

                if (imgLeftChevronDown != null) imgLeftChevronDown.SetActive(isLeftDrawerOpen);
                if (imgLeftChevronUp != null) imgLeftChevronUp.SetActive(!isLeftDrawerOpen);
            }

            // 3. Locate Intro_Panel (Single Left Panel for all slides)
            if (introPanel == null)
            {
                if (leftSideObj != null)
                {
                    var ip = leftSideObj.transform.Find("Intro_Panel") ?? leftSideObj.transform.Find("IntroPanel");
                    if (ip != null) introPanel = ip.gameObject;
                }
                if (introPanel == null)
                {
                    introPanel = GameObject.Find("Intro_Panel") ?? GameObject.Find("IntroPanel");
                }
            }

            if (introPanel != null)
            {
                if (txtIntroTitle == null)
                {
                    var t = introPanel.transform.Find("Intro_Title") ?? introPanel.transform.Find("IntroTitle") ?? introPanel.transform.Find("Title");
                    if (t != null) txtIntroTitle = t.GetComponentInChildren<TextMeshProUGUI>();
                }
                if (txtIntroNumber == null)
                {
                    var nb = introPanel.transform.Find("Number_box") ?? introPanel.transform.Find("NumberBox");
                    if (nb != null) txtIntroNumber = nb.GetComponentInChildren<TextMeshProUGUI>();
                }
                if (txtIntroTheory == null)
                {
                    var tc = introPanel.transform.Find("Theory_card") ?? introPanel.transform.Find("TheoryCard");
                    if (tc != null) txtIntroTheory = tc.GetComponentInChildren<TextMeshProUGUI>();
                }
                if (btnSkipVO == null && btnIntroReadAloud != null)
                {
                    btnSkipVO = btnIntroReadAloud;
                }
                if (btnSkipVO == null)
                {
                    var btn = introPanel.transform.Find("Skip_VO") ??
                              introPanel.transform.Find("SkipVO") ??
                              introPanel.transform.Find("Read_aloud") ??
                              introPanel.transform.Find("ReadAloud");
                    if (btn != null) btnSkipVO = btn.GetComponentInChildren<Button>();
                }
            }

            if (btnSkipVO != null)
            {
                btnSkipVO.onClick.RemoveAllListeners();
                btnSkipVO.onClick.AddListener(OnSkipVOClicked);
            }
            else if (btnIntroReadAloud != null)
            {
                btnIntroReadAloud.onClick.RemoveAllListeners();
                btnIntroReadAloud.onClick.AddListener(OnSkipVOClicked);
            }

            // Ensure introPanel matches open state
            if (introPanel != null)
            {
                introPanel.SetActive(isLeftDrawerOpen);
            }

            // 4. LowerStatusBox
            if (lowerStatusBox == null)
            {
                lowerStatusBox = GameObject.Find("LowerStatusBox") ?? GameObject.Find("Lower_Status_Box");
            }
            if (lowerStatusBox != null)
            {
                lowerStatusBox.SetActive(false);
            }

            hasAttemptedLeftUiBind = true;
            if (!isAutoBindingLeftUI)
            {
                isAutoBindingLeftUI = true;
                try
                {
                    AutoBindRightSideUI();
                }
                finally
                {
                    isAutoBindingLeftUI = false;
                }
            }
        }

        public void AutoBindRightSideUI()
        {
            // A. Right Interactive Header & Chevron
            if (interactiveDrawerHeader == null)
            {
                var hdr = GameObject.Find("InteractiveHeader") ?? GameObject.Find("Interactive_Header");
                if (hdr != null) interactiveDrawerHeader = hdr;
            }

            if (interactiveDrawerHeader != null)
            {
                if (btnInteractiveDropdownToggle == null)
                {
                    btnInteractiveDropdownToggle = interactiveDrawerHeader.GetComponent<Button>();
                }
                if (imgDropdownChevron == null)
                {
                    var chev = interactiveDrawerHeader.transform.Find("DropdownChevron") ?? interactiveDrawerHeader.transform.Find("Chevron");
                    if (chev != null)
                    {
                        imgDropdownChevron = chev.GetComponent<RectTransform>();
                        var chevImg = chev.GetComponent<Image>();
                        if (chevImg != null) chevImg.raycastTarget = false;
                    }
                }
                if (imgDropdownChevronUp == null)
                {
                    var chevUp = interactiveDrawerHeader.transform.Find("DropdownChevron_up") ?? interactiveDrawerHeader.transform.Find("DropdownChevronUp") ?? interactiveDrawerHeader.transform.Find("Chevron_Up");
                    if (chevUp != null)
                    {
                        imgDropdownChevronUp = chevUp.gameObject;
                        var chevImg = chevUp.GetComponent<Image>();
                        if (chevImg != null) chevImg.raycastTarget = false;
                    }
                }
                if (imgDropdownChevron != null)
                {
                    imgDropdownChevron.localEulerAngles = Vector3.zero;
                    imgDropdownChevron.gameObject.SetActive(isInteractiveDrawerOpen);
                }
                if (imgDropdownChevronUp != null)
                {
                    imgDropdownChevronUp.SetActive(!isInteractiveDrawerOpen);
                }
            }

            if (btnInteractiveDropdownToggle != null)
            {
                btnInteractiveDropdownToggle.onClick.RemoveAllListeners();
                btnInteractiveDropdownToggle.onClick.AddListener(ToggleInteractiveDrawer);
            }

            if (btnReplayVO == null)
            {
                var rBtn = GameObject.Find("BtnReplay") ?? GameObject.Find("btnReplayVO") ?? GameObject.Find("BtnReplayVO");
                if (rBtn != null) btnReplayVO = rBtn.GetComponent<Button>();
            }
            if (btnReplayVO != null)
            {
                btnReplayVO.onClick.RemoveAllListeners();
                btnReplayVO.onClick.AddListener(ReplayCurrentVoiceOver);
            }

            int currentSlideId = activeSceneData != null ? activeSceneData.id : 1;
            SwitchInteractiveBodyForSlide(currentSlideId, activeSceneData);
        }

        /// <summary>
        /// Option-2 UI Architecture: Dynamically switches the active right panel container (e.g. InteractiveBody_Slide01,
        /// InteractiveBody_Slide02) to match the current slide. Deactivates all other slide bodies, assigns the matching
        /// one as interactiveDrawerBody for smooth dropdown animations and chevron swapping, and auto-binds its
        /// dedicated MCQ panel and slide-specific controls.
        /// </summary>
        private static bool IsMatchingSlideBody(string cName, int slideId)
        {
            if (string.IsNullOrEmpty(cName)) return false;

            string id2Digits = slideId.ToString("D2"); // e.g. "01", "02", ..., "15"
            string id1Digit = slideId.ToString();     // e.g. "1", "2", ..., "15"

            if (cName.Equals($"InteractiveBody_Slide{id2Digits}", StringComparison.OrdinalIgnoreCase) ||
                cName.Equals($"InteractiveBody_Slide{id1Digit}", StringComparison.OrdinalIgnoreCase) ||
                cName.Equals($"InteractiveBody_{id2Digits}", StringComparison.OrdinalIgnoreCase) ||
                cName.Equals($"InteractiveBody_{id1Digit}", StringComparison.OrdinalIgnoreCase) ||
                cName.Equals($"Slide{id2Digits}", StringComparison.OrdinalIgnoreCase) ||
                cName.Equals($"Slide{id1Digit}", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var m = System.Text.RegularExpressions.Regex.Match(cName, @"(?:Slide|_)?(\d+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (m.Success && int.TryParse(m.Groups[1].Value, out int extractedId))
            {
                return extractedId == slideId;
            }

            return false;
        }

        private static GameObject GetButtonHighlightImage(Button b)
        {
            if (b == null) return null;

            // Ensure the button's own Image can catch clicks
            var btnImg = b.GetComponent<Image>();
            if (btnImg != null)
            {
                if (!btnImg.enabled)
                {
                    btnImg.enabled = true;
                    btnImg.color = new Color(1f, 1f, 1f, 0f);
                }
                btnImg.raycastTarget = true;
            }

            GameObject hl = null;
            foreach (Transform c in b.transform)
            {
                string cName = c.name.ToLower();
                if (cName.Contains("text") || cName.Contains("label") || cName.Contains("tmp")) continue;
                var childImg = c.GetComponent<Image>();
                if (childImg != null)
                {
                    childImg.raycastTarget = false; // NEVER block button clicks!
                    if (hl == null) hl = c.gameObject;
                }
            }
            return hl;
        }

        public void SwitchInteractiveBodyForSlide(int slideId, ATPLSceneData scene)
        {
            if (collapsedBySlide07LostVisual && slideId != 7)
            {
                collapsedBySlide07LostVisual = false;
                SetInteractiveDrawerOpen(true, false);
            }

            // 1. Locate InteractiveDrawer container
            Transform drawerRoot = null;
            if (interactiveDrawerHeader != null && interactiveDrawerHeader.transform.parent != null)
            {
                drawerRoot = interactiveDrawerHeader.transform.parent;
            }
            if (drawerRoot == null)
            {
                var d = GameObject.Find("InteractiveDrawer");
                if (d != null) drawerRoot = d.transform;
            }

            GameObject currentSlideBody = null;
            List<GameObject> allDiscoveredBodies = new List<GameObject>();

            string id2Digits = slideId.ToString("D2"); // e.g. "01", "02"
            string id1Digit = slideId.ToString();     // e.g. "1", "2"

            if (drawerRoot != null)
            {
                foreach (Transform child in drawerRoot)
                {
                    string cName = child.name;
                    // Skip header or non-body objects
                    if (cName.IndexOf("Header", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                    if (cName.IndexOf("InteractiveBody", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        cName.StartsWith("Slide", StringComparison.OrdinalIgnoreCase))
                    {
                        if (!allDiscoveredBodies.Contains(child.gameObject))
                        {
                            allDiscoveredBodies.Add(child.gameObject);
                        }

                        if (IsMatchingSlideBody(cName, slideId))
                        {
                            currentSlideBody = child.gameObject;
                        }
                    }
                }
            }

            // Also discover all 15 bodies across scene so we deactivate any not under drawerRoot
            for (int s = 1; s <= 15; s++)
            {
                var body = GameObject.Find($"InteractiveBody_Slide{s:D2}") ??
                           GameObject.Find($"InteractiveBody_Slide{s}") ??
                           GameObject.Find($"InteractiveBody_{s:D2}");
                if (body != null && !allDiscoveredBodies.Contains(body))
                {
                    allDiscoveredBodies.Add(body);
                }
            }

            // Fallback search across scene if not direct child of drawerRoot
            if (currentSlideBody == null)
            {
                currentSlideBody = GameObject.Find($"InteractiveBody_Slide{id2Digits}") ??
                                   GameObject.Find($"InteractiveBody_Slide{id1Digit}") ??
                                   GameObject.Find($"InteractiveBody_{id2Digits}");
            }

            // Deactivate all other slide bodies
            foreach (var b in allDiscoveredBodies)
            {
                if (b != null && b != currentSlideBody)
                {
                    b.SetActive(false);
                }
            }

            if (slideId != 4)
            {
                if (slide04WorldSpaceImagesRoot != null)
                {
                    slide04WorldSpaceImagesRoot.SetActive(false);
                }
                else
                {
                    var ws4 = GameObject.Find("Slide04_world_space_images") ?? GameObject.Find("Slide04_World_Space_Images");
                    if (ws4 != null) ws4.SetActive(false);
                }
            }
            else
            {
                FindSlide04WorldSpaceImages();
                if (slide04WorldSpaceImagesRoot != null) slide04WorldSpaceImagesRoot.SetActive(true);
                var s04 = FindFirstObjectByType<Slide04_MinimumSectorAltitudeController>();
                if (s04 != null) s04.UpdateWorldSpaceBadges();
            }

            if (slideId != 5)
            {
                if (slide05WorldSpaceImagesRoot != null)
                {
                    slide05WorldSpaceImagesRoot.SetActive(false);
                }
                else
                {
                    var ws5 = GameObject.Find("Slide05_world_space_images") ?? GameObject.Find("Slide05_World_Space_Images");
                    if (ws5 != null) ws5.SetActive(false);
                }
            }
            else
            {
                FindSlide05WorldSpaceImages();
                if (slide05WorldSpaceImagesRoot != null) slide05WorldSpaceImagesRoot.SetActive(true);
            }

            if (slideId != 6)
            {
                if (slide06WorldSpaceImagesRoot != null)
                {
                    slide06WorldSpaceImagesRoot.SetActive(false);
                }
                else
                {
                    var ws6 = GameObject.Find("Slide06_world_space_images") ?? GameObject.Find("Slide06_World_Space_Images");
                    if (ws6 != null) ws6.SetActive(false);
                }
            }
            else
            {
                FindSlide06WorldSpaceImages();
                if (slide06WorldSpaceImagesRoot != null) slide06WorldSpaceImagesRoot.SetActive(true);
            }

            if (slideId != 7)
            {
                if (slide07WorldSpaceImagesRoot != null)
                {
                    slide07WorldSpaceImagesRoot.SetActive(false);
                }
                else
                {
                    var ws7 = GameObject.Find("Slide07_world_space_images") ?? GameObject.Find("Slide07_World_Space_Images");
                    if (ws7 != null) ws7.SetActive(false);
                }

                var ss7 = GameObject.Find("Slide07_images") ?? GameObject.Find("Slide07_Images");
                if (ss7 != null) ss7.SetActive(false);
            }
            else
            {
                FindSlide07WorldSpaceImages();
                if (slide07WorldSpaceImagesRoot != null) slide07WorldSpaceImagesRoot.SetActive(true);

                var s7 = FindFirstObjectByType<Slide07_CirclingApproachesController>();
                if (s7 != null) s7.UpdateScreenSpaceImages();
            }

            if (slideId != 8)
            {
                if (slide08WorldSpaceImagesRoot != null)
                {
                    slide08WorldSpaceImagesRoot.SetActive(false);
                }
                else
                {
                    var ws8 = GameObject.Find("Slide08_world_space_images") ?? GameObject.Find("Slide08_World_Space_Images");
                    if (ws8 != null) ws8.SetActive(false);
                }

                if (slide08ScreenSpaceImagesRoot != null)
                {
                    slide08ScreenSpaceImagesRoot.SetActive(false);
                }
                else
                {
                    var ss8 = GameObject.Find("Slide08_images") ?? GameObject.Find("Slide08_Images");
                    if (ss8 != null) ss8.SetActive(false);
                }
            }
            else
            {
                FindSlide08WorldSpaceImages();
                if (slide08WorldSpaceImagesRoot != null) slide08WorldSpaceImagesRoot.SetActive(true);

                FindSlide08ScreenSpaceImages();
                if (slide08ScreenSpaceImagesRoot != null) slide08ScreenSpaceImagesRoot.SetActive(true);
            }

            if (slideId != 10)
            {
                if (slide10WorldSpaceImagesRoot != null)
                {
                    slide10WorldSpaceImagesRoot.SetActive(false);
                }
                else
                {
                    var ws10 = GameObject.Find("Slide10_world_space_images") ?? GameObject.Find("Slide10_World_Space_Images");
                    if (ws10 != null) ws10.SetActive(false);
                }

                var ss10 = FindSceneObjectByNames("Slide10_images", "Slide10_Images");
                if (ss10 != null) ss10.SetActive(false);
            }
            else
            {
                FindSlide10WorldSpaceImages();
                if (slide10WorldSpaceImagesRoot != null) slide10WorldSpaceImagesRoot.SetActive(true);

                var s11 = FindFirstObjectByType<Slide11_StandardTerminalArrivalController>();
                if (s11 != null) s11.UpdateScreenSpaceImages();
            }

            if (slideId != 11)
            {
                var ss11 = FindSceneObjectByNames("Slide11_images", "Slide11_Images");
                if (ss11 != null) ss11.SetActive(false);
            }
            else
            {
                var s12 = FindFirstObjectByType<Slide12_FiveApproachSegmentsController>();
                if (s12 != null) s12.UpdateScreenSpaceImages();
            }

            if (slideId != 9)
            {
                var ws09 = GameObject.Find("Slide09_world_space_image") ?? GameObject.Find("Slide09_World_Space_Image");
                if (ws09 != null) ws09.SetActive(false);
                var ss09 = FindSceneObjectByNames("Slide09_image", "Slide09_Image");
                if (ss09 != null) ss09.SetActive(false);
            }
            else
            {
                var ss09 = FindSceneObjectByNames("Slide09_image", "Slide09_Image");
                if (ss09 != null) ss09.SetActive(true);
                var s09 = FindFirstObjectByType<Slide09_ProcedureDesignCharacteristicsController>();
                if (s09 != null) s09.UpdateDioramaTransforms();
            }

            if (slideId != 12)
            {
                var ss12 = FindSceneObjectByNames("Slide12_image", "Slide12_Image")
                        ?? FindSceneObjectByNames("Slide12_world_space_image", "Slide12_World_Space_Image");
                if (ss12 != null) ss12.SetActive(false);
            }
            else
            {
                var ss12 = FindSceneObjectByNames("Slide12_image", "Slide12_Image")
                        ?? FindSceneObjectByNames("Slide12_world_space_image", "Slide12_World_Space_Image");
                if (ss12 != null) ss12.SetActive(true);
                var s13 = FindFirstObjectByType<Slide13_MinimaDatumStackerController>();
                if (s13 != null) s13.UpdateDatumStackerVisuals();
            }

            if (slideId != 13)
            {
                var ss13 = GameObject.Find("Slide13_images") ?? GameObject.Find("Slide13_Images");
                if (ss13 != null) ss13.SetActive(false);
            }
            else
            {
                var s14 = FindFirstObjectByType<Slide14_TrackReversalsController>();
                if (s14 != null) s14.UpdateScreenSpaceImages();
            }

            if (slideId != 14)
            {
                var ss14 = GameObject.Find("Slide14_image") ?? GameObject.Find("Slide14_Image");
                if (ss14 != null) ss14.SetActive(false);
            }
            else
            {
                var s15 = FindFirstObjectByType<Slide15_MissedApproachSegmentsController>();
                if (s15 != null) s15.UpdateScreenSpaceImages();
            }

            if (currentSlideBody != null)
            {
                interactiveDrawerBody = currentSlideBody;

                var cg = interactiveDrawerBody.GetComponent<CanvasGroup>();
                if (cg == null) cg = interactiveDrawerBody.AddComponent<CanvasGroup>();

                RectTransform rt = interactiveDrawerBody.GetComponent<RectTransform>();
                if (rt != null && (Mathf.Abs(rt.pivot.x - 0.5f) > 0.01f || Mathf.Abs(rt.pivot.y - 1f) > 0.01f))
                {
                    Vector2 diff = new Vector2(0.5f, 1f) - rt.pivot;
                    rt.pivot = new Vector2(0.5f, 1f);
                    rt.anchoredPosition += new Vector2(diff.x * rt.rect.width, diff.y * rt.rect.height);
                }

                interactiveDrawerBody.SetActive(isInteractiveDrawerOpen);
                if (rt != null) rt.localScale = isInteractiveDrawerOpen ? Vector3.one : new Vector3(1f, 0f, 1f);
                cg.alpha = isInteractiveDrawerOpen ? 1f : 0f;
                cg.interactable = isInteractiveDrawerOpen;
                cg.blocksRaycasts = isInteractiveDrawerOpen;


                // Auto-bind slide-specific controls
                if (slideId == 1)
                {
                    AutoBindSlide01Controls(currentSlideBody);
                }
                else if (slideId == 2)
                {
                    AutoBindSlide02Controls(currentSlideBody);
                }
                else if (slideId == 3)
                {
                    AutoBindSlide03Controls(currentSlideBody);
                }
                else if (slideId == 4)
                {
                    AutoBindSlide04Controls(currentSlideBody);
                }
                else if (slideId == 5)
                {
                    AutoBindSlide05Controls(currentSlideBody);
                }
                else if (slideId == 6)
                {
                    AutoBindSlide06Controls(currentSlideBody);
                }
                else if (slideId == 7)
                {
                    AutoBindSlide07Controls(currentSlideBody);
                }
                else if (slideId == 8)
                {
                    AutoBindSlide08Controls(currentSlideBody);
                }
                else if (slideId == 9)
                {
                    AutoBindSlide09Controls(currentSlideBody);
                }
                else if (slideId == 10)
                {
                    AutoBindSlide10Controls(currentSlideBody);
                }
                else if (slideId == 11)
                {
                    AutoBindSlide11Controls(currentSlideBody);
                }
                else if (slideId == 12)
                {
                    AutoBindSlide12Controls(currentSlideBody);
                }
                else if (slideId == 13)
                {
                    AutoBindSlide13Controls(currentSlideBody);
                }
                else if (slideId == 14)
                {
                    AutoBindSlide14Controls(currentSlideBody);
                }
                else if (slideId == 15)
                {
                    AutoBindSlide15Controls(currentSlideBody);
                }

                // Hook interaction listeners for Next Button pulse requirement
                HookSlideInteractionListeners(currentSlideBody);

                ApplyAllLiveReadingFontSizes();
            }
            else
            {
                interactiveDrawerBody = null;
            }
        }

        private void HookSlideInteractionListeners(GameObject parentBody)
        {
            if (parentBody == null) return;

            int interactiveCount = 0;

            // Find all buttons that are NOT MCQ option buttons or nav buttons
            var buttons = parentBody.GetComponentsInChildren<Button>(true);
            foreach (var b in buttons)
            {
                if (b == null) continue;
                string bName = b.name.ToLower();
                if (bName.Contains("opt") || bName.Contains("quiz") || bName.Contains("answer") || bName.Contains("next") || bName.Contains("prev")) continue;

                b.onClick.AddListener(NotifyUserInteractedWithSlide);
                interactiveCount++;
            }

            // Find all sliders
            var sliders = parentBody.GetComponentsInChildren<Slider>(true);
            foreach (var sl in sliders)
            {
                if (sl == null) continue;
                sl.onValueChanged.AddListener(_ => NotifyUserInteractedWithSlide());
                interactiveCount++;
            }

            // If this slide has no interactive controls at all, auto-mark interaction as satisfied
            if (interactiveCount == 0)
            {
                NotifyUserInteractedWithSlide();
            }
        }

        public void NotifyUserInteractedWithSlide()
        {
            if (ATPL_MasterController.Instance != null)
            {
                ATPL_MasterController.Instance.MarkSlideInteraction();
            }
            if (ATPL_NextButtonPulseController.Instance != null)
            {
                ATPL_NextButtonPulseController.Instance.NotifySlideInteracted();
            }
        }


        private void AutoBindSlide01Controls(GameObject parentBody)
        {
            Transform ctrl = parentBody.transform.Find("Slide01_Controls") ??
                             parentBody.transform.Find("Slide01ControlsPanel");
            if (ctrl == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Slide01_Controls", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ctrl = t;
                        break;
                    }
                }
            }

            if (ctrl != null)
            {
                slide01ScenarioPanel = ctrl.gameObject;
                slide01ScenarioPanel.SetActive(true);

                Button[] s1Btns = ctrl.GetComponentsInChildren<Button>(true);
                foreach (var b in s1Btns)
                {
                    string bName = b.gameObject.name.ToLower();
                    GameObject hlImg = GetButtonHighlightImage(b);

                    if (bName.Contains("clear"))
                    {
                        btnS1Clear = b;
                        imgS1ClearHighlight = hlImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => OnSlide01ScenarioClicked(Slide01Scenario.ClearView));
                    }
                    else if (bName.Contains("fog"))
                    {
                        btnS1Fog = b;
                        imgS1FogHighlight = hlImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => OnSlide01ScenarioClicked(Slide01Scenario.FogView));
                    }
                    else if (bName.Contains("night"))
                    {
                        btnS1Night = b;
                        imgS1NightHighlight = hlImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => OnSlide01ScenarioClicked(Slide01Scenario.NightView));
                    }
                    else if (bName.Contains("parallel"))
                    {
                        btnS1Parallel = b;
                        imgS1ParallelHighlight = hlImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => OnSlide01ScenarioClicked(Slide01Scenario.ParallelRwys));
                    }
                }

                var s1 = FindFirstObjectByType<Slide01_ProblemFramingController>();
                HighlightScenarioButton(s1 != null ? s1.CurrentScenario : Slide01Scenario.ClearView);
            }
        }

        private void AutoBindSlide02Controls(GameObject parentBody)
        {
            // A. Slide02_Controls
            Transform ctrl = parentBody.transform.Find("Slide02_Controls") ??
                             parentBody.transform.Find("Slide02ControlsPanel");
            if (ctrl == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Slide02_Controls", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ctrl = t;
                        break;
                    }
                }
            }

            if (ctrl != null)
            {
                slide02ControlsPanel = ctrl.gameObject;
                slide02ControlsPanel.SetActive(true);

                var sliders = ctrl.GetComponentsInChildren<Slider>(true);
                foreach (var sl in sliders)
                {
                    string slName = sl.gameObject.name.ToLower();
                    if (slName.Contains("angle") || slName.Contains("offset") || slName.Contains("track"))
                    {
                        sliderS2Angle = sl;
                        sl.minValue = -45f;
                        sl.maxValue = 45f;
                        var txt = sl.transform.Find("Value") ?? sl.transform.Find("Text") ?? sl.transform.Find("Val");
                        if (txt != null) sliderS2AngleVal = txt.GetComponentInChildren<TextMeshProUGUI>();
                        sl.onValueChanged.RemoveAllListeners();
                        sl.onValueChanged.AddListener(OnSlide02AngleChanged);
                    }
                    else if (slName.Contains("point") || slName.Contains("z") || slName.Contains("p3"))
                    {
                        sliderS2Point3Z = sl;
                        var txt = sl.transform.Find("Value") ?? sl.transform.Find("Text") ?? sl.transform.Find("Val");
                        if (txt != null) sliderS2Point3ZVal = txt.GetComponentInChildren<TextMeshProUGUI>();
                        sl.onValueChanged.RemoveAllListeners();
                        sl.onValueChanged.AddListener(OnSlide02Point3ZChanged);
                    }
                }

                var btns = ctrl.GetComponentsInChildren<Button>(true);
                foreach (var b in btns)
                {
                    string bName = b.gameObject.name.ToLower();
                    GameObject hlImg = GetButtonHighlightImage(b);

                    // CRITICAL: Must check 'mda' / 'npa' first, because 'mda' contains 'da'!
                    bool isMDA = bName.Contains("mda") || bName.Contains("circling") || bName.Contains("npa");
                    bool isDA = !isMDA && (bName.Contains("da") || bName.Contains("precision") || bName.Contains("pa"));

                    if (isMDA)
                    {
                        btnS2HighlightMDA = b;
                        imgS2MDAHighlight = hlImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => OnSlide02MinimaModeClicked(false));
                    }
                    else if (isDA)
                    {
                        btnS2HighlightDA = b;
                        imgS2DAHighlight = hlImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => OnSlide02MinimaModeClicked(true));
                    }
                }
            }

            // B. Live_Readings_texts
            Transform lr = parentBody.transform.Find("Live_Readings_texts") ??
                           parentBody.transform.Find("Live_Readings") ??
                           parentBody.transform.Find("LiveReadingsTexts");
            if (lr == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Live_Readings", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        lr = t;
                        break;
                    }
                }
            }

            if (lr != null)
            {
                slide02LiveReadingsPanel = lr.gameObject;
                slide02LiveReadingsPanel.SetActive(true);

                var texts = lr.GetComponentsInChildren<TextMeshProUGUI>(true);
                foreach (var t in texts) if (t != null) ApplyLiveReadingFontSize(t);
                txtS2LiveAngle = null;
                txtS2LiveClassification = null;
                txtS2LiveMinimaGate = null;

                foreach (var t in texts)
                {
                    string tn = t.gameObject.name;
                    if (tn == "Text (TMP)") txtS2LiveAngle = t;
                    else if (tn == "Text (TMP) (1)") txtS2LiveClassification = t;
                    else if (tn == "Text (TMP) (2)") txtS2LiveMinimaGate = t;
                    else if (tn.ToLower().Contains("angle") || tn.ToLower().Contains("offset")) txtS2LiveAngle = t;
                    else if (tn.ToLower().Contains("class")) txtS2LiveClassification = t;
                    else if (tn.ToLower().Contains("gate") || tn.ToLower().Contains("minima")) txtS2LiveMinimaGate = t;
                }

                if (txtS2LiveAngle == null || txtS2LiveClassification == null || txtS2LiveMinimaGate == null)
                {
                    if (texts.Length >= 3)
                    {
                        var sorted = new List<TextMeshProUGUI>(texts);
                        sorted.Sort((a, b) => b.rectTransform.anchoredPosition.y.CompareTo(a.rectTransform.anchoredPosition.y));
                        if (txtS2LiveAngle == null) txtS2LiveAngle = sorted[0];
                        if (txtS2LiveClassification == null) txtS2LiveClassification = sorted[1];
                        if (txtS2LiveMinimaGate == null) txtS2LiveMinimaGate = sorted[2];
                    }
                }
            }

            var s2 = FindFirstObjectByType<Slide02_StraightInAndMinimaController>();
            float initAngle = s2 != null ? s2.TrackOffsetAngle : 15f;
            float initP3Z = s2 != null ? s2.Point3ZOffset : 600f;
            bool isPrec = s2 != null ? s2.ShowPrecisionApproach : true;

            if (sliderS2Angle != null)
            {
                sliderS2Angle.minValue = -45f;
                sliderS2Angle.maxValue = 45f;
                sliderS2Angle.SetValueWithoutNotify(initAngle);
                if (sliderS2AngleVal != null)
                {
                    bool isStraightIn = Mathf.Abs(initAngle) <= 15f;
                    sliderS2AngleVal.text = $"{initAngle:F0}° ({(isStraightIn ? "Straight-In ±15°" : "Circling >15°")})";
                }
            }
            if (sliderS2Point3Z != null)
            {
                sliderS2Point3Z.value = initP3Z;
                if (sliderS2Point3ZVal != null) sliderS2Point3ZVal.text = $"+{initP3Z:F0}m";
            }
            OnSlide02MinimaModeClicked(isPrec);
        }

        private void AutoBindSlide03Controls(GameObject parentBody)
        {
            if (parentBody == null) return;

            // 1. Locate Slide03_Controls
            Transform ctrl = parentBody.transform.Find("Slide03_Controls") ??
                             parentBody.transform.Find("Slide03ControlsPanel");
            if (ctrl == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Slide03_Controls", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ctrl = t;
                        break;
                    }
                }
            }

            if (ctrl != null)
            {
                slide03ControlsPanel = ctrl.gameObject;
                slide03ControlsPanel.SetActive(true);

                // Disable any leftover Slider_Angle in Slide 03
                Transform angleSlider = ctrl.Find("Slider_Angle");
                if (angleSlider == null)
                {
                    foreach (Transform t in ctrl.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name.Equals("Slider_Angle", StringComparison.OrdinalIgnoreCase))
                        {
                            angleSlider = t;
                            break;
                        }
                    }
                }
                if (angleSlider != null)
                {
                    angleSlider.gameObject.SetActive(false);
                }

                // Locate and bind the 5 Category buttons: CatA, CatB, CatC, CatD, CatE
                var btns = ctrl.GetComponentsInChildren<Button>(true);
                for (int i = 0; i < 5; i++)
                {
                    slide03CatButtons[i] = null;
                    slide03CatButtonHighlights[i] = null;
                }

                foreach (var b in btns)
                {
                    string bName = b.gameObject.name.ToLower();
                    GameObject hlImg = GetButtonHighlightImage(b);

                    if (bName.Contains("show_table") || bName.Contains("showtable") || bName.Contains("table"))
                    {
                        btnS3ShowTable = b;
                        imgS3ShowTableHighlight = hlImg;
                        txtS3ShowTableLabel = null;
                        txtS3HideTableLabel = null;

                        var tmps = b.GetComponentsInChildren<TMP_Text>(true);
                        foreach (var t in tmps)
                        {
                            if (t == null) continue;
                            string txtLower = (t.text ?? string.Empty).ToLower();
                            if (txtLower.Contains("hide")) txtS3HideTableLabel = t.gameObject;
                            else if (txtLower.Contains("show")) txtS3ShowTableLabel = t.gameObject;
                        }
                        if (txtS3ShowTableLabel == null && tmps.Length > 0 && tmps[0] != null) txtS3ShowTableLabel = tmps[0].gameObject;
                        if (txtS3HideTableLabel == null && tmps.Length > 1 && tmps[1] != null) txtS3HideTableLabel = tmps[1].gameObject;

                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(ToggleSlide03Table);
                        continue;
                    }

                    int catIdx = -1;
                    if (bName.Contains("cata") || bName.Contains("cat a") || bName.Contains("category a") || bName.EndsWith("a")) catIdx = 0;
                    else if (bName.Contains("catb") || bName.Contains("cat b") || bName.Contains("category b") || bName.EndsWith("b")) catIdx = 1;
                    else if (bName.Contains("catc") || bName.Contains("cat c") || bName.Contains("category c") || bName.EndsWith("c")) catIdx = 2;
                    else if (bName.Contains("catd") || bName.Contains("cat d") || bName.Contains("category d") || bName.EndsWith("d")) catIdx = 3;
                    else if (bName.Contains("cate") || bName.Contains("cat e") || bName.Contains("category e") || bName.EndsWith("e")) catIdx = 4;

                    if (catIdx >= 0 && catIdx < 5)
                    {
                        slide03CatButtons[catIdx] = b;
                        slide03CatButtonHighlights[catIdx] = hlImg;
                        int idx = catIdx;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => OnSlide03CategoryClicked(idx));
                    }
                }
            }

            // 2. Locate Table and its 5 category row highlights: CatA_highlight, CatB_highlight, etc.
            Transform tableRoot = parentBody.transform.Find("Table");
            if (tableRoot == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.Equals("Table", StringComparison.OrdinalIgnoreCase))
                    {
                        tableRoot = t;
                        break;
                    }
                }
            }

            if (tableRoot != null)
            {
                slide03TableObj = tableRoot.gameObject;
                for (int i = 0; i < 5; i++) slide03TableHighlights[i] = null;

                foreach (Transform t in tableRoot.GetComponentsInChildren<Transform>(true))
                {
                    string tName = t.name.ToLower();
                    if (tName.Contains("cata") || tName.Contains("cat_a") || tName.Contains("cat a")) slide03TableHighlights[0] = t.gameObject;
                    else if (tName.Contains("catb") || tName.Contains("cat_b") || tName.Contains("cat b")) slide03TableHighlights[1] = t.gameObject;
                    else if (tName.Contains("catc") || tName.Contains("cat_c") || tName.Contains("cat c")) slide03TableHighlights[2] = t.gameObject;
                    else if (tName.Contains("catd") || tName.Contains("cat_d") || tName.Contains("cat d")) slide03TableHighlights[3] = t.gameObject;
                    else if (tName.Contains("cate") || tName.Contains("cat_e") || tName.Contains("cat e")) slide03TableHighlights[4] = t.gameObject;
                }
            }

            // Fallback: if Show_Table is outside Slide03_Controls (e.g. directly under InteractiveBody_Slide03), bind it from parentBody
            if (btnS3ShowTable == null)
            {
                foreach (var b in parentBody.GetComponentsInChildren<Button>(true))
                {
                    string bName = b.gameObject.name.ToLower();
                    if (bName.Contains("show_table") || bName.Contains("showtable"))
                    {
                        btnS3ShowTable = b;
                        imgS3ShowTableHighlight = GetButtonHighlightImage(b);
                        txtS3ShowTableLabel = null;
                        txtS3HideTableLabel = null;
                        var tmps = b.GetComponentsInChildren<TMP_Text>(true);
                        foreach (var t in tmps)
                        {
                            if (t == null) continue;
                            string txtLower = (t.text ?? string.Empty).ToLower();
                            if (txtLower.Contains("hide")) txtS3HideTableLabel = t.gameObject;
                            else if (txtLower.Contains("show")) txtS3ShowTableLabel = t.gameObject;
                        }
                        if (txtS3ShowTableLabel == null && tmps.Length > 0 && tmps[0] != null) txtS3ShowTableLabel = tmps[0].gameObject;
                        if (txtS3HideTableLabel == null && tmps.Length > 1 && tmps[1] != null) txtS3HideTableLabel = tmps[1].gameObject;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(ToggleSlide03Table);
                        break;
                    }
                }
            }

            // Initialize with active category (Default: Cat C / index 2) and Table hidden
            SetSlide03TableVisible(false);
            var s3 = FindFirstObjectByType<Slide03_SpeedCategoriesController>();
            int initialCat = s3 != null ? s3.ActiveCategoryIndex : 2;
            OnSlide03CategoryClicked(initialCat);
        }

        private void ToggleSlide03Table()
        {
            SetSlide03TableVisible(!isSlide03TableVisible);
        }

        private void SetSlide03TableVisible(bool visible)
        {
            isSlide03TableVisible = visible;
            if (slide03TableObj != null) slide03TableObj.SetActive(visible);
            if (imgS3ShowTableHighlight != null) imgS3ShowTableHighlight.SetActive(visible);
            if (txtS3ShowTableLabel != null) txtS3ShowTableLabel.SetActive(!visible);
            if (txtS3HideTableLabel != null) txtS3HideTableLabel.SetActive(visible);
        }

        private void AutoBindSlide04Controls(GameObject parentBody)
        {
            if (parentBody == null) return;

            // 1. Locate Slide04_Controls
            Transform ctrl = parentBody.transform.Find("Slide04_Controls") ??
                             parentBody.transform.Find("Slide04ControlsPanel") ??
                             parentBody.transform.Find("Slide04_containers");
            if (ctrl == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Slide04_Controls", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.name.IndexOf("Slide04Controls", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ctrl = t;
                        break;
                    }
                }
            }

            if (ctrl != null)
            {
                slide04ControlsPanel = ctrl.gameObject;
                slide04ControlsPanel.SetActive(true);

                // Initialize arrays
                for (int i = 0; i < 5; i++)
                {
                    slide04SectorButtons[i] = null;
                    slide04SectorButtonHighlights[i] = null;
                }

                // Locate and bind the 5 buttons: Overview/All, NE, SE, SW, NW
                var btns = ctrl.GetComponentsInChildren<Button>(true);
                foreach (var b in btns)
                {
                    string bName = b.gameObject.name.ToLower();
                    GameObject hlImg = GetButtonHighlightImage(b);

                    int secBtnIdx = -1;
                    if (bName.Contains("overview") || bName.Contains("all") || bName.Contains("25nm") || bName.Contains("25 nm")) secBtnIdx = 0;
                    else if (bName.StartsWith("ne") || bName.Contains(" ne ") || bName.Contains("ne (") || bName.Contains("ne_") || bName.Contains("northeast") || bName.Contains("north_east")) secBtnIdx = 1;
                    else if (bName.StartsWith("se") || bName.Contains(" se ") || bName.Contains("se (") || bName.Contains("se_") || bName.Contains("southeast") || bName.Contains("south_east")) secBtnIdx = 2;
                    else if (bName.StartsWith("sw") || bName.Contains(" sw ") || bName.Contains("sw (") || bName.Contains("sw_") || bName.Contains("southwest") || bName.Contains("south_west")) secBtnIdx = 3;
                    else if (bName.StartsWith("nw") || bName.Contains(" nw ") || bName.Contains("nw (") || bName.Contains("nw_") || bName.Contains("northwest") || bName.Contains("north_west")) secBtnIdx = 4;

                    if (secBtnIdx >= 0 && secBtnIdx < 5)
                    {
                        slide04SectorButtons[secBtnIdx] = b;
                        slide04SectorButtonHighlights[secBtnIdx] = hlImg;
                        int idx = secBtnIdx;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => OnSlide04SectorClicked(idx));
                    }
                }
            }

            // 2. Locate Table & row highlights (if user adds a Table in InteractiveBody_Slide04)
            for (int i = 0; i < 5; i++) slide04TableHighlights[i] = null;

            Transform tableObj = parentBody.transform.Find("Table") ?? parentBody.transform.Find("Table_Panel");
            if (tableObj == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Table", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        tableObj = t;
                        break;
                    }
                }
            }

            if (tableObj != null)
            {
                Transform tableRoot = tableObj.Find("Table") ?? tableObj;
                foreach (Transform t in tableRoot.GetComponentsInChildren<Transform>(true))
                {
                    string tn = t.name.ToLower();
                    if (tn.Contains("overview") || tn.Contains("all") || tn.Contains("25nm")) slide04TableHighlights[0] = t.gameObject;
                    else if (tn.Contains("ne") || tn.Contains("northeast") || tn.Contains("north_east") || tn.Contains("north-east")) slide04TableHighlights[1] = t.gameObject;
                    else if (tn.Contains("se") || tn.Contains("southeast") || tn.Contains("south_east") || tn.Contains("south-east")) slide04TableHighlights[2] = t.gameObject;
                    else if (tn.Contains("sw") || tn.Contains("southwest") || tn.Contains("south_west") || tn.Contains("south-west")) slide04TableHighlights[3] = t.gameObject;
                    else if (tn.Contains("nw") || tn.Contains("northwest") || tn.Contains("north_west") || tn.Contains("north-west")) slide04TableHighlights[4] = t.gameObject;
                }
            }

            // 3. Locate Slide04_world_space_images (if present in scene)
            FindSlide04WorldSpaceImages();

            // Set initial state: Overview mode (index 0)
            OnSlide04SectorClicked(0);
        }

        private void FindSlide04WorldSpaceImages()
        {
            if (slide04WorldSpaceImagesRoot == null)
            {
                slide04WorldSpaceImagesRoot = GameObject.Find("Slide04_world_space_images") ??
                                              GameObject.Find("Slide04_World_Space_Images");
                if (slide04WorldSpaceImagesRoot == null)
                {
                    foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                    {
                        foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                        {
                            if (t.name.Equals("Slide04_world_space_images", StringComparison.OrdinalIgnoreCase))
                            {
                                slide04WorldSpaceImagesRoot = t.gameObject;
                                break;
                            }
                        }
                        if (slide04WorldSpaceImagesRoot != null) break;
                    }
                }
            }

            if (slide04WorldSpaceImagesRoot != null)
            {
                slide04WorldSpaceImagesRoot.SetActive(true);
                string[] keys = new string[] { "overview", "ne", "se", "sw", "nw" };
                for (int i = 0; i < 5; i++)
                {
                    slide04WorldSpaceBadges[i] = null;
                    if (i == 0)
                    {
                        foreach (Transform directChild in slide04WorldSpaceImagesRoot.transform)
                        {
                            string dcn = directChild.name.ToLower();
                            if (dcn.Contains("vor") || dcn.Contains("center") || dcn.Contains("overview") || dcn.Contains("25nm"))
                            {
                                slide04WorldSpaceBadges[0] = directChild.gameObject;
                                break;
                            }
                        }
                    }
                    else
                    {
                        // Match direct child first (exact name like "NE", "SE", "SW", "NW")
                        foreach (Transform directChild in slide04WorldSpaceImagesRoot.transform)
                        {
                            if (directChild.name.Equals(keys[i], StringComparison.OrdinalIgnoreCase))
                            {
                                slide04WorldSpaceBadges[i] = directChild.gameObject;
                                break;
                            }
                        }
                        // Fallback search in all descendants
                        if (slide04WorldSpaceBadges[i] == null)
                        {
                            foreach (Transform c in slide04WorldSpaceImagesRoot.GetComponentsInChildren<Transform>(true))
                            {
                                if (c == slide04WorldSpaceImagesRoot.transform) continue;
                                string cn = c.name.ToLower();
                                if (cn == keys[i] || cn.Contains(keys[i]))
                                {
                                    slide04WorldSpaceBadges[i] = c.gameObject;
                                    break;
                                }
                            }
                        }
                    }
                }

                // Ensure all 4 quadrant badges are active by default for Overview mode
                for (int i = 1; i < 5; i++)
                {
                    if (slide04WorldSpaceBadges[i] != null) slide04WorldSpaceBadges[i].SetActive(true);
                }
            }
        }

        private void AutoBindSlide05Controls(GameObject parentBody)
        {
            if (parentBody == null) return;

            Transform ctrl = parentBody.transform.Find("Slide05_Controls") ??
                             parentBody.transform.Find("Slide05ControlsPanel");
            if (ctrl == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Slide05_Controls", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.name.IndexOf("Slide05Controls", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ctrl = t;
                        break;
                    }
                }
            }

            var s5 = FindFirstObjectByType<Slide05_ILSGlideslopeController>();

            if (ctrl != null)
            {
                slide05ControlsPanel = ctrl.gameObject;
                slide05ControlsPanel.SetActive(true);

                // 1. Sliders (Localizer & Glideslope)
                Slider[] sliders = ctrl.GetComponentsInChildren<Slider>(true);
                Slider locSlider = null;
                Slider gsSlider = null;

                foreach (var sl in sliders)
                {
                    string slName = sl.gameObject.name.ToLower();
                    if (slName.Contains("loc") || slName.Contains("lateral"))
                    {
                        locSlider = sl;
                    }
                    else if (slName.Contains("gs") || slName.Contains("glide") || slName.Contains("vert"))
                    {
                        gsSlider = sl;
                    }
                }

                if (locSlider == null && sliders.Length > 0) locSlider = sliders[0];
                if (gsSlider == null && sliders.Length > 1) gsSlider = sliders[1];

                if (locSlider != null)
                {
                    sliderS5Localizer = locSlider;
                    sliderS5Localizer.minValue = -2.5f;
                    sliderS5Localizer.maxValue = 2.5f;
                    sliderS5Localizer.value = s5 != null ? s5.LocalizerOffsetDots : 0f;
                    sliderS5Localizer.onValueChanged.RemoveAllListeners();
                    sliderS5Localizer.onValueChanged.AddListener(OnSlide05LocalizerChanged);

                    sliderS5LocVal = null;
                    foreach (var tmp in locSlider.GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        string tn = tmp.gameObject.name.ToLower();
                        if (tn.Contains("val") || tn.Contains("read") || tn.Contains("status") || tn.Contains("dot") || tn.Contains("num"))
                        {
                            sliderS5LocVal = tmp;
                            break;
                        }
                    }
                    if (sliderS5LocVal == null && locSlider.transform.parent != null)
                    {
                        foreach (var tmp in locSlider.transform.parent.GetComponentsInChildren<TextMeshProUGUI>(true))
                        {
                            string tn = tmp.gameObject.name.ToLower();
                            if (tn.Contains("val") || tn.Contains("read") || tn.Contains("status") || tn.Contains("dot") || tn.Contains("num"))
                            {
                                sliderS5LocVal = tmp;
                                break;
                            }
                        }
                    }
                }

                if (gsSlider != null)
                {
                    sliderS5Glideslope = gsSlider;
                    sliderS5Glideslope.minValue = -2.0f;
                    sliderS5Glideslope.maxValue = 2.0f;
                    sliderS5Glideslope.value = s5 != null ? s5.GlideslopeOffsetDots : 0f;
                    sliderS5Glideslope.onValueChanged.RemoveAllListeners();
                    sliderS5Glideslope.onValueChanged.AddListener(OnSlide05GlideslopeChanged);

                    sliderS5GsVal = null;
                    foreach (var tmp in gsSlider.GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        string tn = tmp.gameObject.name.ToLower();
                        if (tn.Contains("val") || tn.Contains("read") || tn.Contains("status") || tn.Contains("dot") || tn.Contains("num"))
                        {
                            sliderS5GsVal = tmp;
                            break;
                        }
                    }
                    if (sliderS5GsVal == null && gsSlider.transform.parent != null)
                    {
                        foreach (var tmp in gsSlider.transform.parent.GetComponentsInChildren<TextMeshProUGUI>(true))
                        {
                            string tn = tmp.gameObject.name.ToLower();
                            if (tn.Contains("val") || tn.Contains("read") || tn.Contains("status") || tn.Contains("dot") || tn.Contains("num"))
                            {
                                sliderS5GsVal = tmp;
                                break;
                            }
                        }
                    }
                }

                // 2. Buttons: Center Line & Trigger Glideslope Failure
                Button[] buttons = ctrl.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons)
                {
                    string bName = b.gameObject.name.ToLower();
                    GameObject hlImg = GetButtonHighlightImage(b);

                    if (bName.Contains("center") || bName.Contains("reset") || bName.Contains("normal"))
                    {
                        btnS5CenterLine = b;
                        btnS5CenterLineImg = b.GetComponent<Image>();
                        btnS5CenterLineHighlight = hlImg;
                        btnS5CenterLineText = b.GetComponentInChildren<TextMeshProUGUI>(true);
                        btnS5CenterLineFrame = null;
                        foreach (var img in b.GetComponentsInChildren<Image>(true))
                        {
                            if (img.gameObject != b.gameObject && (hlImg == null || img.gameObject != hlImg))
                            {
                                btnS5CenterLineFrame = img;
                                break;
                            }
                        }
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(OnSlide05CenterLineClicked);
                    }
                    else if (bName.Contains("gs") || bName.Contains("fail") || bName.Contains("out") || bName.Contains("trigger"))
                    {
                        btnS5TriggerGsOut = b;
                        btnS5TriggerGsOutImg = b.GetComponent<Image>();
                        btnS5TriggerGsOutHighlight = hlImg;
                        btnS5TriggerGsOutText = b.GetComponentInChildren<TextMeshProUGUI>(true);
                        btnS5TriggerGsOutFrame = null;
                        foreach (var img in b.GetComponentsInChildren<Image>(true))
                        {
                            if (img.gameObject != b.gameObject && (hlImg == null || img.gameObject != hlImg))
                            {
                                btnS5TriggerGsOutFrame = img;
                                break;
                            }
                        }
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(OnSlide05TriggerGsOutClicked);
                    }
                }
            }

            // 3. Search for Live_Readings_texts or Info Box inside parentBody
            Transform infoBox = parentBody.transform.Find("Live_Readings_texts") ??
                                parentBody.transform.Find("Slide05InfoBox") ??
                                parentBody.transform.Find("InfoBox");
            if (infoBox != null)
            {
                slide05InfoText = infoBox.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            // 4. Locate Slide05_world_space_images (if present in scene)
            FindSlide05WorldSpaceImages();

            // 5. Update UI to match current controller state
            float loc = s5 != null ? s5.LocalizerOffsetDots : 0f;
            float gs = s5 != null ? s5.GlideslopeOffsetDots : 0f;
            bool failed = s5 != null ? s5.IsGlideslopeFailed : false;
            UpdateSlide05UI(loc, gs, failed);
        }

        private void FindSlide05WorldSpaceImages()
        {
            if (slide05WorldSpaceImagesRoot == null)
            {
                slide05WorldSpaceImagesRoot = GameObject.Find("Slide05_world_space_images") ??
                                              GameObject.Find("Slide05_World_Space_Images");
                if (slide05WorldSpaceImagesRoot == null)
                {
                    foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                    {
                        foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                        {
                            if (t.name.Equals("Slide05_world_space_images", StringComparison.OrdinalIgnoreCase))
                            {
                                slide05WorldSpaceImagesRoot = t.gameObject;
                                break;
                            }
                        }
                        if (slide05WorldSpaceImagesRoot != null) break;
                    }
                }
            }

            if (slide05WorldSpaceImagesRoot != null)
            {
                slide05WorldSpaceImagesRoot.SetActive(true);

                wsImageS5Localizer = null;
                wsImageS5Glideslope = null;
                wsImageS5GlideslopeOut = null;

                foreach (Transform child in slide05WorldSpaceImagesRoot.transform)
                {
                    string cName = child.name.ToLower();
                    if (cName.Contains("out") || cName.Contains("fail") || cName.Contains("inop"))
                    {
                        wsImageS5GlideslopeOut = child.gameObject;
                    }
                    else if (cName.Contains("glide") || cName.Contains("gs"))
                    {
                        wsImageS5Glideslope = child.gameObject;
                    }
                    else if (cName.Contains("loc"))
                    {
                        wsImageS5Localizer = child.gameObject;
                    }
                }
            }
        }

        private void AutoBindSlide06Controls(GameObject parentBody)
        {
            if (parentBody == null) return;

            // 1. Controls Panel (e.g., Slide06_Controls, Slide06ControlsPanel)
            Transform ctrl = parentBody.transform.Find("Slide06_Controls") ??
                             parentBody.transform.Find("Slide06ControlsPanel") ??
                             parentBody.transform.Find("Slide06_containers");
            if (ctrl == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Slide06_Controls", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.name.IndexOf("Slide06Controls", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ctrl = t;
                        break;
                    }
                }
            }

            if (ctrl != null)
            {
                slide06ControlsPanel = ctrl.gameObject;
                slide06ControlsPanel.SetActive(true);

                for (int i = 0; i < 5; i++)
                {
                    catButtons6[i] = null;
                    catBtnBgs6[i] = null;
                    catBtnHighlights6[i] = null;
                    catBtnTexts6[i] = null;
                    catBtnFrames6[i] = null;
                }

                // Locate and bind the 5 Category buttons: CAT I, CAT II, CAT IIIA, CAT IIIB, CAT IIIC
                Button[] buttons = ctrl.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons)
                {
                    string bName = b.gameObject.name.ToLower();
                    GameObject hlImg = GetButtonHighlightImage(b);

                    int catIdx = -1;
                    if (bName.Contains("3c") || bName.Contains("iiic") || bName.Contains("cate") || bName.Contains("cat e") || bName.EndsWith("e")) catIdx = 4;
                    else if (bName.Contains("3b") || bName.Contains("iiib") || bName.Contains("catd") || bName.Contains("cat d") || bName.EndsWith("d")) catIdx = 3;
                    else if (bName.Contains("3a") || bName.Contains("iiia") || bName.Contains("catc") || bName.Contains("cat c") || bName.EndsWith("c")) catIdx = 2;
                    else if (bName.Contains("cat2") || bName.Contains("cat 2") || bName.Contains("cat_2") || bName.Contains("catii") || bName.Contains("cat ii") || bName.Contains("cat_ii") || bName.Contains("catb") || bName.Contains("cat b") || bName.EndsWith("b") || bName.EndsWith("2")) catIdx = 1;
                    else if (bName.Contains("cat1") || bName.Contains("cat 1") || bName.Contains("cat_1") || bName.Contains("cati") || bName.Contains("cat i") || bName.Contains("cat_i") || bName.Contains("cata") || bName.Contains("cat a") || bName.EndsWith("a") || bName.EndsWith("1")) catIdx = 0;

                    if (catIdx >= 0 && catIdx < 5)
                    {
                        catButtons6[catIdx] = b;
                        catBtnBgs6[catIdx] = b.GetComponent<Image>();
                        catBtnHighlights6[catIdx] = hlImg;
                        catBtnTexts6[catIdx] = b.GetComponentInChildren<TextMeshProUGUI>(true);

                        foreach (var img in b.GetComponentsInChildren<Image>(true))
                        {
                            if (img.gameObject != b.gameObject && (hlImg == null || img.gameObject != hlImg))
                            {
                                catBtnFrames6[catIdx] = img;
                                img.raycastTarget = false;
                                break;
                            }
                        }

                        int idx = catIdx;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => OnSlide06CategoryClicked(idx));
                    }
                }
            }

            // 2. Locate Table and its 5 category row highlights
            Transform tableRoot = parentBody.transform.Find("Table");
            if (tableRoot == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.Equals("Table", StringComparison.OrdinalIgnoreCase))
                    {
                        tableRoot = t;
                        break;
                    }
                }
            }

            if (tableRoot != null)
            {
                slide06TablePanel = tableRoot.gameObject;
                for (int i = 0; i < 5; i++)
                {
                    catTableHighlights6[i] = null;
                }

                foreach (Transform t in tableRoot.GetComponentsInChildren<Transform>(true))
                {
                    string tName = t.name.ToLower();
                    int catIdx = -1;
                    if (tName.Contains("cate") || tName.Contains("cat_e") || tName.Contains("cat e") || tName.Contains("3c") || tName.Contains("iiic")) catIdx = 4;
                    else if (tName.Contains("catd") || tName.Contains("cat_d") || tName.Contains("cat d") || tName.Contains("3b") || tName.Contains("iiib")) catIdx = 3;
                    else if (tName.Contains("catc") || tName.Contains("cat_c") || tName.Contains("cat c") || tName.Contains("3a") || tName.Contains("iiia")) catIdx = 2;
                    else if (tName.Contains("catb") || tName.Contains("cat_b") || tName.Contains("cat b") || tName.Contains("cat2") || tName.Contains("cat 2") || tName.Contains("cat_2") || tName.Contains("catii") || tName.Contains("cat ii") || tName.Contains("cat_ii")) catIdx = 1;
                    else if (tName.Contains("cata") || tName.Contains("cat_a") || tName.Contains("cat a") || tName.Contains("cat1") || tName.Contains("cat 1") || tName.Contains("cat_1") || tName.Contains("cati") || tName.Contains("cat i") || tName.Contains("cat_i")) catIdx = 0;

                    if (catIdx >= 0 && catIdx < 5)
                    {
                        catTableHighlights6[catIdx] = t.gameObject;

                        var rowBtn = t.GetComponent<Button>();
                        if (rowBtn != null)
                        {
                            int idx = catIdx;
                            rowBtn.onClick.RemoveAllListeners();
                            rowBtn.onClick.AddListener(() => OnSlide06CategoryClicked(idx));
                        }
                    }
                }
            }

            // 3. Info Text / Readings
            Transform infoBox = parentBody.transform.Find("Live_Readings_texts") ??
                                parentBody.transform.Find("Slide06InfoBox") ??
                                parentBody.transform.Find("InfoBox");
            if (infoBox != null)
            {
                slide06InfoText = infoBox.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            // 4. World-space images (if created in scene)
            FindSlide06WorldSpaceImages();

            // 5. Initialize active category (default CAT I / 0) without interrupting Slide 06 entry VO
            var s6 = FindFirstObjectByType<Slide06_PrecisionCategoriesController>();
            int initialCat = s6 != null ? s6.ActiveCategoryIndex : 0;
            SelectSlide06Category(initialCat, playVo: false);
        }

        private void FindSlide06WorldSpaceImages()
        {
            if (slide06WorldSpaceImagesRoot == null)
            {
                slide06WorldSpaceImagesRoot = GameObject.Find("Slide06_world_space_images") ??
                                              GameObject.Find("Slide06_World_Space_Images");
                if (slide06WorldSpaceImagesRoot == null)
                {
                    foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                    {
                        foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                        {
                            if (t.name.Equals("Slide06_world_space_images", StringComparison.OrdinalIgnoreCase))
                            {
                                slide06WorldSpaceImagesRoot = t.gameObject;
                                break;
                            }
                        }
                        if (slide06WorldSpaceImagesRoot != null) break;
                    }
                }
            }

            if (slide06WorldSpaceImagesRoot != null)
            {
                slide06WorldSpaceImagesRoot.SetActive(true);
                for (int i = 0; i < 5; i++) wsImageS6Cats[i] = null;

                foreach (Transform child in slide06WorldSpaceImagesRoot.transform)
                {
                    string cName = child.name.ToLower();
                    int catIdx = -1;
                    if (cName.Contains("cat e") || cName.Contains("cate") || cName.Contains("cat_e") || cName.Contains("iiic") || cName.Contains("3c")) catIdx = 4;
                    else if (cName.Contains("cat d") || cName.Contains("catd") || cName.Contains("cat_d") || cName.Contains("iiib") || cName.Contains("3b")) catIdx = 3;
                    else if (cName.Contains("cat c") || cName.Contains("catc") || cName.Contains("cat_c") || cName.Contains("iiia") || cName.Contains("3a")) catIdx = 2;
                    else if (cName.Contains("cat b") || cName.Contains("catb") || cName.Contains("cat_b") || cName.Contains("catii") || cName.Contains("cat ii") || cName.Contains("cat_ii") || cName.Contains("cat2") || cName.Contains("cat 2") || cName.Contains("cat_2")) catIdx = 1;
                    else if (cName.Contains("cat a") || cName.Contains("cata") || cName.Contains("cat_a") || cName.Contains("cati") || cName.Contains("cat i") || cName.Contains("cat_i") || cName.Contains("cat1") || cName.Contains("cat 1") || cName.Contains("cat_1")) catIdx = 0;

                    if (catIdx >= 0 && catIdx < 5)
                    {
                        wsImageS6Cats[catIdx] = child.gameObject;
                    }
                }
            }
        }

        private void AutoBindSlide07Controls(GameObject parentBody)
        {
            if (parentBody == null) return;

            Transform ctrl = parentBody.transform.Find("Slide07_Controls") ??
                             parentBody.transform.Find("Slide07ControlsPanel") ??
                             parentBody.transform.Find("Slide07_containers");
            if (ctrl == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Slide07_Controls", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.name.IndexOf("Slide07Controls", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ctrl = t;
                        break;
                    }
                }
            }

            if (ctrl != null)
            {
                slide07ControlsPanel = ctrl.gameObject;
                slide07ControlsPanel.SetActive(true);

                btnS7DirectVor = null;
                btnS7CircleSouth = null;
                btnS7LostVisual = null;
                btnS7DirectVorHighlight = null;
                btnS7CircleSouthHighlight = null;
                btnS7LostVisualHighlight = null;
                btnS7DirectVorFrame = null;
                btnS7CircleSouthFrame = null;
                btnS7LostVisualFrame = null;

                Button[] buttons = ctrl.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons)
                {
                    string bName = b.gameObject.name.ToLower();
                    GameObject hlImg = GetButtonHighlightImage(b);
                    Image btnImg = b.GetComponent<Image>();

                    Image frameImg = null;
                    foreach (var img in b.GetComponentsInChildren<Image>(true))
                    {
                        if (img.gameObject != b.gameObject && (hlImg == null || img.gameObject != hlImg))
                        {
                            frameImg = img;
                            img.raycastTarget = false;
                            break;
                        }
                    }

                    if (bName.Contains("direct") || bName.Contains("09") || bName.Contains("straight") || (bName.Contains("vor") && !bName.Contains("circle")))
                    {
                        btnS7DirectVor = b;
                        imgS7DirectVorBg = btnImg;
                        btnS7DirectVorHighlight = hlImg;
                        btnS7DirectVorFrame = frameImg;
                        txtS7DirectVor = b.GetComponentInChildren<TextMeshProUGUI>(true);
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => OnSlide07DirectVorClicked());
                    }
                    else if (bName.Contains("circle") || bName.Contains("south") || bName.Contains("27") || bName.Contains("rwy27"))
                    {
                        btnS7CircleSouth = b;
                        imgS7CircleSouthBg = btnImg;
                        btnS7CircleSouthHighlight = hlImg;
                        btnS7CircleSouthFrame = frameImg;
                        txtS7CircleSouth = b.GetComponentInChildren<TextMeshProUGUI>(true);
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => OnSlide07CircleSouthClicked());
                    }
                    else if (bName.Contains("lost") || bName.Contains("visual") || bName.Contains("miss") || bName.Contains("around") || bName.Contains("flyaway"))
                    {
                        btnS7LostVisual = b;
                        imgS7LostVisualBg = btnImg;
                        btnS7LostVisualHighlight = hlImg;
                        btnS7LostVisualFrame = frameImg;
                        txtS7LostVisual = b.GetComponentInChildren<TextMeshProUGUI>(true);
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => OnSlide07LostVisualClicked());
                    }
                }
            }

            // Info Box / Status text
            Transform infoBox = parentBody.transform.Find("Live_Readings_texts") ??
                                parentBody.transform.Find("Slide07InfoBox") ??
                                parentBody.transform.Find("InfoBox");
            if (infoBox != null)
            {
                slide07StatusText = infoBox.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            FindSlide07WorldSpaceImages();

            var s7 = FindFirstObjectByType<Slide07_CirclingApproachesController>();
            Slide07FlightMode initialMode = s7 != null ? s7.ActiveMode : Slide07FlightMode.DirectVor09;
            UpdateSlide07UI(initialMode);
        }

        private GameObject FindSceneObjectByNames(string primaryName, string fallbackName)
        {
            var found = GameObject.Find(primaryName) ?? GameObject.Find(fallbackName);
            if (found != null) return found;

            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go.scene.isLoaded &&
                    (string.Equals(go.name, primaryName, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(go.name, fallbackName, StringComparison.OrdinalIgnoreCase)))
                {
                    return go;
                }
            }
            return null;
        }

        private void FindSlide07WorldSpaceImages()
        {
            if (slide07WorldSpaceImagesRoot == null)
            {
                slide07WorldSpaceImagesRoot = GameObject.Find("Slide07_world_space_images") ??
                                              GameObject.Find("Slide07_World_Space_Images");
                if (slide07WorldSpaceImagesRoot == null)
                {
                    foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                    {
                        foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                        {
                            if (t.name.Equals("Slide07_world_space_images", StringComparison.OrdinalIgnoreCase))
                            {
                                slide07WorldSpaceImagesRoot = t.gameObject;
                                break;
                            }
                        }
                        if (slide07WorldSpaceImagesRoot != null) break;
                    }
                }
            }

            if (slide07WorldSpaceImagesRoot != null)
            {
                slide07WorldSpaceImagesRoot.SetActive(true);
            }
        }

        private void AutoBindSlide08Controls(GameObject parentBody)
        {
            if (parentBody == null) return;

            Transform ctrl = parentBody.transform.Find("Slide08_Controls") ??
                             parentBody.transform.Find("Slide08ControlsPanel") ??
                             parentBody.transform.Find("Slide08_containers");
            if (ctrl == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Slide08_Controls", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.name.IndexOf("Slide08Controls", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ctrl = t;
                        break;
                    }
                }
            }

            if (ctrl != null)
            {
                slide08ControlsPanel = ctrl.gameObject;
                slide08ControlsPanel.SetActive(true);

                // Check for Sliders
                Slider[] sliders = ctrl.GetComponentsInChildren<Slider>(true);
                for (int i = 0; i < sliders.Length; i++)
                {
                    var sl = sliders[i];
                    string sName = sl.gameObject.name.ToLower();
                    if (sName.Contains("alt") || sName.Contains("height") || sName.Contains("plane") || sName.Contains("aircraft") || (i == 0 && sliders.Length >= 2 && !sName.Contains("rvr")))
                    {
                        sliderS8AircraftAlt = sl;
                        sliderS8AircraftAlt.minValue = 300f;
                        sliderS8AircraftAlt.maxValue = 1000f;
                        sliderS8AircraftAlt.wholeNumbers = true;
                        sliderS8AircraftAlt.onValueChanged.RemoveAllListeners();
                        sliderS8AircraftAlt.onValueChanged.AddListener(OnSlide08AltChanged);

                        TextMeshProUGUI[] texts = sl.GetComponentsInChildren<TextMeshProUGUI>(true);
                        if (texts.Length > 0) txtS8AircraftAltVal = texts[texts.Length - 1];
                    }
                    else if (sName.Contains("rvr") || sName.Contains("vis") || sName.Contains("report") || (i == 1 && sliders.Length >= 2))
                    {
                        sliderS8ReportedRVR = sl;
                        sliderS8ReportedRVR.minValue = 200f;
                        sliderS8ReportedRVR.maxValue = 800f;
                        sliderS8ReportedRVR.wholeNumbers = true;
                        sliderS8ReportedRVR.onValueChanged.RemoveAllListeners();
                        sliderS8ReportedRVR.onValueChanged.AddListener(OnSlide08RVRChanged);

                        TextMeshProUGUI[] texts = sl.GetComponentsInChildren<TextMeshProUGUI>(true);
                        if (texts.Length > 0) txtS8ReportedRVRVal = texts[texts.Length - 1];
                    }
                }

                // Check for Preset Buttons (if user used buttons or scenario cards)
                btnS8Cleared = null;
                btnS8ApproachBan = null;
                btnS8Below1000Continuation = null;
                btnS8ClearedHighlight = null;
                btnS8ApproachBanHighlight = null;
                btnS8Below1000Highlight = null;
                btnS8ClearedFrame = null;
                btnS8ApproachBanFrame = null;
                btnS8Below1000Frame = null;

                Button[] buttons = ctrl.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons)
                {
                    var btnImg = b.GetComponent<Image>();
                    if (btnImg != null && !btnImg.enabled)
                    {
                        btnImg.enabled = true;
                        btnImg.color = new Color(1f, 1f, 1f, 0f);
                        btnImg.raycastTarget = true;
                    }

                    GameObject hlImg = null;
                    foreach (Transform c in b.transform)
                    {
                        string cName = c.name.ToLower();
                        if (cName.Contains("text") || cName.Contains("label")) continue;
                        if (cName.Contains("highlight") || cName.Contains("active") || cName.Contains("glow") || cName.Contains("selected"))
                        {
                            hlImg = c.gameObject;
                            break;
                        }
                    }

                    Image frameImg = null;
                    foreach (var img in b.GetComponentsInChildren<Image>(true))
                    {
                        if (img.gameObject != b.gameObject && (hlImg == null || img.gameObject != hlImg))
                        {
                            frameImg = img;
                            img.raycastTarget = false;
                            break;
                        }
                    }

                    string bName = b.gameObject.name.ToLower();
                    if (bName.Contains("playout") || bName.Contains("play_out") || bName.Contains("play out") || bName.Equals("btnplay") || bName.Contains("simulate"))
                    {
                        btnS8PlayOut = b;
                        imgS8PlayOutBg = btnImg;
                        txtS8PlayOut = b.GetComponentInChildren<TextMeshProUGUI>(true);
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(OnSlide08PlayOutClicked);
                    }
                    else if (bName.Contains("legal") || bName.Contains("clear") || bName.Contains("land") || bName.Contains("rwy09") || bName.Contains("mode 1") || bName.Contains("cat"))
                    {
                        btnS8Cleared = b;
                        btnS8ClearedHighlight = hlImg;
                        btnS8ClearedFrame = frameImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => {
                            var ctrlS8 = FindFirstObjectByType<Slide08_ApproachBanController>();
                            if (ctrlS8 != null && !ctrlS8.AreSlidersUnlocked) return;
                            if (sliderS8AircraftAlt != null) sliderS8AircraftAlt.value = 1000f;
                            if (sliderS8ReportedRVR != null) sliderS8ReportedRVR.value = 600f;
                            OnSlide08AltChanged(1000f);
                            OnSlide08RVRChanged(600f);
                        });
                    }
                    else if (bName.Contains("ban") || bName.Contains("miss") || bName.Contains("around") || bName.Contains("go-around") || bName.Contains("mode 2"))
                    {
                        btnS8ApproachBan = b;
                        btnS8ApproachBanHighlight = hlImg;
                        btnS8ApproachBanFrame = frameImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => {
                            var ctrlS8 = FindFirstObjectByType<Slide08_ApproachBanController>();
                            if (ctrlS8 != null && !ctrlS8.AreSlidersUnlocked) return;
                            if (sliderS8AircraftAlt != null) sliderS8AircraftAlt.value = 1000f;
                            if (sliderS8ReportedRVR != null) sliderS8ReportedRVR.value = 400f;
                            OnSlide08AltChanged(1000f);
                            OnSlide08RVRChanged(400f);
                        });
                    }
                    else if (bName.Contains("below") || bName.Contains("exempt") || bName.Contains("continue") || bName.Contains("continuation") || bName.Contains("mode 3"))
                    {
                        btnS8Below1000Continuation = b;
                        btnS8Below1000Highlight = hlImg;
                        btnS8Below1000Frame = frameImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => {
                            var ctrlS8 = FindFirstObjectByType<Slide08_ApproachBanController>();
                            if (ctrlS8 != null && !ctrlS8.AreSlidersUnlocked) return;
                            if (sliderS8AircraftAlt != null) sliderS8AircraftAlt.value = 750f;
                            if (sliderS8ReportedRVR != null) sliderS8ReportedRVR.value = 400f;
                            OnSlide08AltChanged(750f);
                            OnSlide08RVRChanged(400f);
                        });
                    }
                }
            }

            // Find Value texts if not found yet
            if (txtS8AircraftAltVal == null)
            {
                foreach (var t in parentBody.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    string tName = t.gameObject.name.ToLower();
                    if (tName.Contains("alt") && (tName.Contains("val") || tName.Contains("text") || tName.Contains("num")))
                    {
                        txtS8AircraftAltVal = t;
                        break;
                    }
                }
            }
            if (txtS8ReportedRVRVal == null)
            {
                foreach (var t in parentBody.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    string tName = t.gameObject.name.ToLower();
                    if (tName.Contains("rvr") && (tName.Contains("val") || tName.Contains("text") || tName.Contains("num")))
                    {
                        txtS8ReportedRVRVal = t;
                        break;
                    }
                }
            }

            // Status Badge / Card
            Transform statusBadge = parentBody.transform.Find("Status_Badge") ??
                                    parentBody.transform.Find("StatusBadge") ??
                                    parentBody.transform.Find("S8_StatusBadge") ??
                                    parentBody.transform.Find("Live_Readings_texts") ??
                                    parentBody.transform.Find("Slide08InfoBox") ??
                                    parentBody.transform.Find("InfoBox");
            if (statusBadge != null)
            {
                imgS8StatusBadge = statusBadge.GetComponent<Image>() ?? statusBadge.GetComponentInChildren<Image>(true);
                txtS8StatusBadge = statusBadge.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            FindSlide08WorldSpaceImages();
            FindSlide08ScreenSpaceImages();

            if (slide08ControlsPanel != null)
            {
                EnsureSlide08PlayOutButton(slide08ControlsPanel.transform);
            }

            var s8 = FindFirstObjectByType<Slide08_ApproachBanController>();
            SubscribeToSlide08(s8);
            float initialAlt = s8 != null ? s8.AircraftAltAAL : 1000f;
            float initialRVR = s8 != null ? s8.ReportedRVR : 550f;
            if (sliderS8AircraftAlt != null) sliderS8AircraftAlt.SetValueWithoutNotify(initialAlt);
            if (sliderS8ReportedRVR != null) sliderS8ReportedRVR.SetValueWithoutNotify(initialRVR);
            SyncSlide08LockAndButtonState(s8);
            UpdateSlide08UI(initialAlt, initialRVR);
        }

        private void FindSlide08WorldSpaceImages()
        {
            if (slide08WorldSpaceImagesRoot == null)
            {
                slide08WorldSpaceImagesRoot = GameObject.Find("Slide08_world_space_images") ??
                                              GameObject.Find("Slide08_World_Space_Images");
                if (slide08WorldSpaceImagesRoot == null)
                {
                    foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                    {
                        foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                        {
                            if (t.name.Equals("Slide08_world_space_images", StringComparison.OrdinalIgnoreCase))
                            {
                                slide08WorldSpaceImagesRoot = t.gameObject;
                                break;
                            }
                        }
                        if (slide08WorldSpaceImagesRoot != null) break;
                    }
                }
            }

            if (slide08WorldSpaceImagesRoot != null)
            {
                slide08WorldSpaceImagesRoot.SetActive(true);
            }
        }

        private void FindSlide08ScreenSpaceImages()
        {
            if (slide08ScreenSpaceImagesRoot == null)
            {
                slide08ScreenSpaceImagesRoot = GameObject.Find("Slide08_images") ??
                                               GameObject.Find("Slide08_Images");
                if (slide08ScreenSpaceImagesRoot == null)
                {
                    foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                    {
                        foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                        {
                            if (t.name.Equals("Slide08_images", StringComparison.OrdinalIgnoreCase) ||
                                t.name.Equals("Slide08_Images", StringComparison.OrdinalIgnoreCase))
                            {
                                slide08ScreenSpaceImagesRoot = t.gameObject;
                                break;
                            }
                        }
                        if (slide08ScreenSpaceImagesRoot != null) break;
                    }
                }
            }

            if (slide08ScreenSpaceImagesRoot != null)
            {
                slide08ScreenSpaceImagesRoot.SetActive(true);

                imgS8RvrMinima = null;
                imgS8Below1000ft = null;
                imgS8ApproachBanActive = null;

                foreach (Transform child in slide08ScreenSpaceImagesRoot.transform)
                {
                    string cName = child.name.ToLower();
                    if (cName.Contains("minima") || cName.Contains("rvr") || cName.Contains("\u2265"))
                    {
                        imgS8RvrMinima = child.gameObject;
                    }
                    else if (cName.Contains("below") || cName.Contains("1000"))
                    {
                        imgS8Below1000ft = child.gameObject;
                    }
                    else if (cName.Contains("ban") || cName.Contains("active"))
                    {
                        imgS8ApproachBanActive = child.gameObject;
                    }
                }

                // Fallback by hierarchy order if needed
                if (imgS8Below1000ft == null && slide08ScreenSpaceImagesRoot.transform.childCount > 0)
                    imgS8Below1000ft = slide08ScreenSpaceImagesRoot.transform.GetChild(0).gameObject;
                if (imgS8ApproachBanActive == null && slide08ScreenSpaceImagesRoot.transform.childCount > 1)
                    imgS8ApproachBanActive = slide08ScreenSpaceImagesRoot.transform.GetChild(1).gameObject;
                if (imgS8RvrMinima == null && slide08ScreenSpaceImagesRoot.transform.childCount > 2)
                    imgS8RvrMinima = slide08ScreenSpaceImagesRoot.transform.GetChild(2).gameObject;
            }
        }

        #region Auto-Bind Slide 09 to 15 Right Panels

        private void AutoBindSlide09Controls(GameObject parentBody)
        {
            if (parentBody == null) return;

            Transform ctrl = parentBody.transform.Find("Slide09_Controls") ??
                             parentBody.transform.Find("Slide09ControlsPanel") ??
                             parentBody.transform.Find("Slide09_containers");
            if (ctrl == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Slide09_Controls", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.name.IndexOf("Slide09Controls", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ctrl = t;
                        break;
                    }
                }
            }

            if (ctrl != null)
            {
                slide09ControlsPanel = ctrl.gameObject;
                slide09ControlsPanel.SetActive(true);

                var s09 = FindFirstObjectByType<Slide09_ProcedureDesignCharacteristicsController>();

                // Sliders: Slider_AlongTrack, Slider_Offset
                Slider[] sliders = ctrl.GetComponentsInChildren<Slider>(true);
                foreach (var sl in sliders)
                {
                    string sName = sl.gameObject.name.ToLower();
                    if (sName.Contains("along") || sName.Contains("track"))
                    {
                        // Step 9 requirement: Remove the "Cross-section along approach" slider
                        sliderS09AlongTrackPosition = null;
                        txtS09AlongTrackPositionVal = null;
                        if (sl.transform.parent != null && sl.transform.parent != ctrl)
                        {
                            sl.transform.parent.gameObject.SetActive(false);
                        }
                        else
                        {
                            sl.gameObject.SetActive(false);
                        }
                    }
                    else if (sName.Contains("offset") || sName.Contains("lateral"))
                    {
                        sliderS09ObstacleLateralOffset = sl;
                        sl.minValue = 0f;
                        sl.maxValue = 100f;
                        sl.wholeNumbers = false;
                        if (s09 != null) sl.value = s09.ObstacleLateralPercent;
                        txtS09ObstacleLateralOffsetVal = sl.transform.Find("Value")?.GetComponent<TextMeshProUGUI>();
                        sl.onValueChanged.RemoveAllListeners();
                        sl.onValueChanged.AddListener(v => {
                            if (s09 != null) s09.SetObstacleLateralPercent(v);
                            UpdateSlide09UI(s09);
                        });
                    }
                }

                // Button: Lock Tower
                Button[] buttons = ctrl.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons)
                {
                    string bName = b.gameObject.name.ToLower();
                    if (bName.Contains("tower") || bName.Contains("lock"))
                    {
                        btnS09LockTower = b;
                        imgS09LockTowerBg = b.GetComponent<Image>();
                        btnS09LockTowerHighlight = GetButtonHighlightImage(b);
                        txtS09LockTowerVal = b.GetComponentInChildren<TextMeshProUGUI>(true);

                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => {
                            if (s09 != null) s09.ToggleLockTowerPosition();
                            UpdateSlide09UI(s09);
                        });
                    }
                }

                // Live Readings
                Transform lr = ctrl.Find("Live_Readings_texts (1)") ??
                               ctrl.Find("Live_Readings_texts") ??
                               parentBody.transform.Find("Live_Readings_texts");
                if (lr != null)
                {
                    var texts = lr.GetComponentsInChildren<TextMeshProUGUI>(true);
                    foreach (var t in texts) if (t != null) ApplyLiveReadingFontSize(t);
                    if (texts.Length > 0)
                    {
                        txtS09StatusBadge = texts[0];
                        ApplyLiveReadingFontSize(txtS09StatusBadge);
                    }
                    if (texts.Length > 1)
                    {
                        txtS09CalculationCard = texts[1];
                        ApplyLiveReadingFontSize(txtS09CalculationCard);
                    }
                }

                UpdateSlide09UI(s09);
            }
        }

        private void AutoBindSlide10Controls(GameObject parentBody)
        {
            if (parentBody == null) return;

            Transform ctrl = parentBody.transform.Find("Slide10_Controls") ??
                             parentBody.transform.Find("Slide10ControlsPanel") ??
                             parentBody.transform.Find("Slide10_containers");
            if (ctrl == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Slide10_Controls", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.name.IndexOf("Slide10Controls", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ctrl = t;
                        break;
                    }
                }
            }

            if (ctrl != null)
            {
                slide11ControlsPanel = ctrl.gameObject; // Slide 10 in UI is STAR (Slide11 controller)
                slide11ControlsPanel.SetActive(true);

                var s11 = FindFirstObjectByType<Slide11_StandardTerminalArrivalController>();

                // Slider_Progress
                Slider sl = ctrl.GetComponentInChildren<Slider>(true);
                if (sl != null)
                {
                    sliderS11Progress = sl;
                    sl.minValue = 0f;
                    sl.maxValue = 1f;
                    if (s11 != null) sl.value = s11.StarProgress;
                    txtS11ProgressVal = sl.transform.Find("Value")?.GetComponent<TextMeshProUGUI>();
                    sl.onValueChanged.RemoveAllListeners();
                    sl.onValueChanged.AddListener(v => {
                        if (s11 != null) s11.StarProgress = v;
                        UpdateSlide11UI(v);
                    });
                }

                // Live Readings
                Transform lr = ctrl.Find("Live_Readings_texts (2)") ??
                               ctrl.Find("Live_Readings_texts") ??
                               parentBody.transform.Find("Live_Readings_texts");
                if (lr != null)
                {
                    var texts = lr.GetComponentsInChildren<TextMeshProUGUI>(true);
                    foreach (var t in texts) if (t != null) ApplyLiveReadingFontSize(t);
                    if (texts.Length > 0)
                    {
                        txtS11ActiveLegVal = texts[0];
                        ApplyLiveReadingFontSize(txtS11ActiveLegVal);
                    }
                    if (texts.Length > 1)
                    {
                        txtS11TelemetryVal = texts[1];
                        ApplyLiveReadingFontSize(txtS11TelemetryVal);
                    }
                }

                float curProg = s11 != null ? s11.StarProgress : 0f;
                FindSlide10WorldSpaceImages();
                UpdateSlide11UI(curProg);
            }
        }

        private void FindSlide10WorldSpaceImages()
        {
            if (slide10WorldSpaceImagesRoot == null)
            {
                slide10WorldSpaceImagesRoot = GameObject.Find("Slide10_world_space_images") ??
                                              GameObject.Find("Slide10_World_Space_Images");
                if (slide10WorldSpaceImagesRoot == null)
                {
                    foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                    {
                        foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                        {
                            if (t.name.Equals("Slide10_world_space_images", StringComparison.OrdinalIgnoreCase) ||
                                t.name.Equals("Slide10_World_Space_Images", StringComparison.OrdinalIgnoreCase))
                            {
                                slide10WorldSpaceImagesRoot = t.gameObject;
                                break;
                            }
                        }
                        if (slide10WorldSpaceImagesRoot != null) break;
                    }
                }
            }

            if (slide10WorldSpaceImagesRoot != null)
            {
                slide10WorldSpaceImagesRoot.SetActive(true);

                wsImageS10Bexil = null;
                wsImageS10Kopor = null;
                wsImageS10Delta = null;

                foreach (Transform child in slide10WorldSpaceImagesRoot.transform)
                {
                    string cName = child.name.ToLower();
                    if (cName.Contains("bexil"))
                    {
                        wsImageS10Bexil = child.gameObject;
                        wsImageS10Bexil.SetActive(true);
                    }
                    else if (cName.Contains("kopor"))
                    {
                        wsImageS10Kopor = child.gameObject;
                        wsImageS10Kopor.SetActive(true);
                    }
                    else if (cName.Contains("delta") || cName.Contains("iaf"))
                    {
                        wsImageS10Delta = child.gameObject;
                        wsImageS10Delta.SetActive(true);
                    }
                    else
                    {
                        child.gameObject.SetActive(true);
                    }
                }

                var childTexts = slide10WorldSpaceImagesRoot.GetComponentsInChildren<TextMeshProUGUI>(true);
                foreach (var ct in childTexts)
                {
                    ct.gameObject.SetActive(showSlide10WorldSpaceTexts);
                }
            }
        }

        private void AutoBindSlide11Controls(GameObject parentBody)
        {
            if (parentBody == null) return;

            Transform ctrl = parentBody.transform.Find("Slide11_Controls") ??
                             parentBody.transform.Find("Slide11ControlsPanel") ??
                             parentBody.transform.Find("Button_containers");
            if (ctrl == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Slide11_Controls", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.name.IndexOf("Slide11Controls", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ctrl = t;
                        break;
                    }
                }
            }

            if (ctrl != null)
            {
                slide12ControlsPanel = ctrl.gameObject; // Slide 11 in UI is 5 Segments (Slide12 controller)
                slide12ControlsPanel.SetActive(true);

                var s12 = FindFirstObjectByType<Slide12_FiveApproachSegmentsController>();

                // Buttons: Arrival, Initial, Intermed, Final, Missed
                Button[] buttons = ctrl.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons)
                {
                    string bName = b.gameObject.name.ToLower();
                    GameObject hlImg = GetButtonHighlightImage(b);
                    Image bgImg = b.GetComponent<Image>();
                    int segIdx = -1;

                    if (bName.Contains("arrival"))
                    {
                        btnS12Arrival = b;
                        imgS12ArrivalHighlight = bgImg;
                        btnS12ArrivalHighlight = hlImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => {
                            UpdateSlide12UI(0, true);
                            if (s12 != null) s12.SelectSegment(0);
                            UpdateSlideText(GetSlide11InitialText());
                        });
                    }
                    else if (bName.Contains("initial"))
                    {
                        btnS12Initial = b;
                        imgS12InitialHighlight = bgImg;
                        btnS12InitialHighlight = hlImg;
                        segIdx = 0;
                    }
                    else if (bName.Contains("intermed"))
                    {
                        btnS12Intermediate = b;
                        imgS12IntermediateHighlight = bgImg;
                        btnS12IntermediateHighlight = hlImg;
                        segIdx = 1;
                    }
                    else if (bName.Contains("final"))
                    {
                        btnS12Final = b;
                        imgS12FinalHighlight = bgImg;
                        btnS12FinalHighlight = hlImg;
                        segIdx = 2;
                    }
                    else if (bName.Contains("missed"))
                    {
                        btnS12Missed = b;
                        imgS12MissedHighlight = bgImg;
                        btnS12MissedHighlight = hlImg;
                        segIdx = 3;
                    }

                    if (segIdx >= 0)
                    {
                        int targetSeg = segIdx;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => {
                            OnSlide12SegmentClicked(targetSeg);
                        });
                    }
                }

                // Live Readings
                Transform lr = ctrl.Find("Live_Readings_texts (3)") ??
                               ctrl.Find("Live_Readings_texts") ??
                               parentBody.transform.Find("Live_Readings_texts");
                if (lr != null)
                {
                    var texts = lr.GetComponentsInChildren<TextMeshProUGUI>(true);
                    foreach (var t in texts) if (t != null) ApplyLiveReadingFontSize(t);
                    if (texts.Length > 0)
                    {
                        txtS12ActiveSegmentVal = texts[0];
                        ApplyLiveReadingFontSize(txtS12ActiveSegmentVal);
                    }
                    if (texts.Length > 1)
                    {
                        txtS12TelemetryVal = texts[1];
                        ApplyLiveReadingFontSize(txtS12TelemetryVal);
                    }
                }

                int curSeg = s12 != null ? s12.ActiveSegmentIndex : 0;
                UpdateSlide12UI(curSeg);
            }
        }

        private void AutoBindSlide12Controls(GameObject parentBody)
        {
            if (parentBody == null) return;

            Transform ctrl = parentBody.transform.Find("Slide12_Controls") ??
                             parentBody.transform.Find("Slide12ControlsPanel") ??
                             parentBody.transform.Find("Slide12_containers");
            if (ctrl == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Slide12_Controls", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.name.IndexOf("Slide12Controls", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ctrl = t;
                        break;
                    }
                }
            }

            if (ctrl != null)
            {
                slide13ControlsPanel = ctrl.gameObject; // Slide 12 in UI is Minima Datum (Slide13 controller)
                slide13ControlsPanel.SetActive(true);

                var s13 = FindFirstObjectByType<Slide13_MinimaDatumStackerController>();

                // Facility Buttons
                Button[] buttons = ctrl.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons)
                {
                    string bName = b.gameObject.name.ToLower();
                    GameObject hlImg = GetButtonHighlightImage(b);

                    Slide13Facility facility = Slide13Facility.ILS;
                    int facIdx = 0;
                    bool matched = false;

                    if (bName.Contains("ils")) { facility = Slide13Facility.ILS; facIdx = 0; matched = true; }
                    else if (bName.Contains("loc")) { facility = Slide13Facility.LOC; facIdx = 1; matched = true; }
                    else if (bName.Contains("vor/dme") || bName.Contains("vor_dme") || bName.Contains("vordme")) { facility = Slide13Facility.VOR_DME; facIdx = 2; matched = true; }
                    else if (bName.Contains("vor")) { facility = Slide13Facility.VOR; facIdx = 3; matched = true; }
                    else if (bName.Contains("ndb/dme") || bName.Contains("ndb_dme") || bName.Contains("ndbdme")) { facility = Slide13Facility.NDB_DME; facIdx = 4; matched = true; }
                    else if (bName.Contains("ndb")) { facility = Slide13Facility.NDB; facIdx = 5; matched = true; }

                    if (matched)
                    {
                        btnS13Facilities[facIdx] = b;
                        imgS13FacilityHighlights[facIdx] = b.GetComponent<Image>();
                        slide13FacilityButtonHighlights[facIdx] = hlImg;
                        Slide13Facility fac = facility;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => {
                            if (s13 != null) s13.SelectFacility(fac);
                            UpdateSlide13UI(s13);
                        });
                    }
                }

                // Sliders: Slider_Obstacle, Slider_Groundspeed
                Slider[] sliders = ctrl.GetComponentsInChildren<Slider>(true);
                foreach (var sl in sliders)
                {
                    string sName = sl.gameObject.name.ToLower();
                    if (sName.Contains("obstacle") || sName.Contains("height") || sName.Contains("oca"))
                    {
                        sliderS13ObstacleHeight = sl;
                        sl.minValue = 0f;
                        sl.maxValue = 400f;
                        if (s13 != null) sl.value = s13.ObstacleHeightFt;
                        txtS13ObstacleHeightVal = sl.transform.Find("Value")?.GetComponent<TextMeshProUGUI>();
                        sl.onValueChanged.RemoveAllListeners();
                        sl.onValueChanged.AddListener(v => {
                            if (s13 != null) s13.SetObstacleHeight(v);
                            UpdateSlide13UI(s13);
                        });
                    }
                    else if (sName.Contains("speed") || sName.Contains("ground"))
                    {
                        // Step 12 requirement: Remove the ground speed slider
                        sliderS13GroundSpeed = null;
                        txtS13GroundSpeedVal = null;
                        if (sl.transform.parent != null && sl.transform.parent != ctrl)
                        {
                            sl.transform.parent.gameObject.SetActive(false);
                        }
                        else
                        {
                            sl.gameObject.SetActive(false);
                        }
                    }
                }

                // Live Readings (if present)
                Transform lr = ctrl.Find("Live_Readings_texts") ?? parentBody.transform.Find("Live_Readings_texts");
                if (lr != null)
                {
                    txtS13CalculationCard = lr.GetComponentInChildren<TextMeshProUGUI>(true);
                }

                UpdateSlide13UI(s13);
            }
        }

        private void AutoBindSlide13Controls(GameObject parentBody)
        {
            if (parentBody == null) return;

            Transform ctrl = parentBody.transform.Find("Slide13_Controls") ??
                             parentBody.transform.Find("Slide13ControlsPanel") ??
                             parentBody.transform.Find("Slide13_containers");
            if (ctrl == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Slide13_Controls", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.name.IndexOf("Slide13Controls", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ctrl = t;
                        break;
                    }
                }
            }

            if (ctrl != null)
            {
                slide14ControlsPanel = ctrl.gameObject; // Slide 13 in UI is Track Reversals (Slide14 controller)
                slide14ControlsPanel.SetActive(true);

                var s14 = FindFirstObjectByType<Slide14_TrackReversalsController>();

                // Buttons: 45/180, Base Turn, 80/260, Racetrack Holding
                Button[] buttons = ctrl.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons)
                {
                    string bName = b.gameObject.name.ToLower();
                    GameObject hlImg = GetButtonHighlightImage(b);

                    int procIdx = 0;
                    bool matched = false;

                    if (bName.Contains("45")) { procIdx = 0; matched = true; }
                    else if (bName.Contains("80") || bName.Contains("260")) { procIdx = 1; matched = true; }
                    else if (bName.Contains("base")) { procIdx = 2; matched = true; }
                    else if (bName.Contains("race") || bName.Contains("holding")) { procIdx = 3; matched = true; }

                    if (matched)
                    {
                        btnS14Procedures[procIdx] = b;
                        imgS14ProcedureHighlights[procIdx] = b.GetComponent<Image>();
                        slide14ProcedureButtonHighlights[procIdx] = hlImg;
                        int targetIdx = procIdx;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => {
                            OnSlide14ProcedureClicked(targetIdx);
                        });
                    }
                }

                // Live Readings
                Transform lr = ctrl.Find("Live_Readings_texts (4)") ??
                               ctrl.Find("Live_Readings_texts") ??
                               parentBody.transform.Find("Live_Readings_texts");
                if (lr != null)
                {
                    var texts = lr.GetComponentsInChildren<TextMeshProUGUI>(true);
                    foreach (var t in texts) if (t != null) ApplyLiveReadingFontSize(t);
                    if (texts.Length > 1)
                    {
                        txtS14ActiveProcVal = texts[0];
                        ApplyLiveReadingFontSize(txtS14ActiveProcVal);
                        txtS14CalculationCard = texts[1];
                        ApplyLiveReadingFontSize(txtS14CalculationCard);
                    }
                    else if (texts.Length > 0)
                    {
                        txtS14ActiveProcVal = null;
                        txtS14CalculationCard = texts[0];
                        ApplyLiveReadingFontSize(txtS14CalculationCard);
                    }
                }

                UpdateSlide14UI(s14);
            }
        }

        private void AutoBindSlide14Controls(GameObject parentBody)
        {
            if (parentBody == null) return;

            Transform ctrl = parentBody.transform.Find("Slide14_Controls") ??
                             parentBody.transform.Find("Slide14ControlsPanel") ??
                             parentBody.transform.Find("Slide14_containers");
            if (ctrl == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Slide14_Controls", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.name.IndexOf("Slide14Controls", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ctrl = t;
                        break;
                    }
                }
            }

            if (ctrl != null)
            {
                slide15ControlsPanel = ctrl.gameObject; // Slide 14 in UI is Missed Approach (Slide15 controller)
                slide15ControlsPanel.SetActive(true);

                var s15 = FindFirstObjectByType<Slide15_MissedApproachSegmentsController>();

                // Buttons: Standard (Fly to MAPt first), Early Turn Before MAPt
                Button[] buttons = ctrl.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons)
                {
                    string bName = b.gameObject.name.ToLower();
                    GameObject hlImg = GetButtonHighlightImage(b);

                    if (bName.Contains("early") || bName.Contains("turn") || bName.Contains("hazard"))
                    {
                        btnS15TurnEarly = b;
                        imgS15TurnEarlyBg = b.GetComponent<Image>();
                        btnS15TurnEarlyHighlight = hlImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => {
                            OnSlide15ModeClicked(1);
                        });
                    }
                    else if (bName.Contains("standard") || bName.Contains("mapt") || bName.Contains("safe") || bName.Contains("fly"))
                    {
                        btnS15FlyToMAPt = b;
                        imgS15FlyToMAPtBg = b.GetComponent<Image>();
                        btnS15FlyToMAPtHighlight = hlImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => {
                            OnSlide15ModeClicked(0);
                        });
                    }
                }

                // Live Readings (can be under parentBody directly or under ctrl)
                Transform lr = ctrl.Find("Live_Readings_texts") ??
                               parentBody.transform.Find("Live_Readings_texts");
                if (lr != null)
                {
                    var texts = lr.GetComponentsInChildren<TextMeshProUGUI>(true);
                    foreach (var t in texts) if (t != null) ApplyLiveReadingFontSize(t);
                    if (texts.Length > 2)
                    {
                        txtS15ModeVal = texts[0];
                        txtS15PhaseVal = texts[1];
                        txtS15CalculationCard = texts[2];
                        ApplyLiveReadingFontSize(txtS15ModeVal);
                        ApplyLiveReadingFontSize(txtS15PhaseVal);
                        ApplyLiveReadingFontSize(txtS15CalculationCard);
                    }
                    else if (texts.Length > 0)
                    {
                        txtS15CalculationCard = texts[0];
                        ApplyLiveReadingFontSize(txtS15CalculationCard);
                    }
                }

                Slide15Mode curMode = s15 != null ? s15.ActiveMode : Slide15Mode.FlyToMaptFirst;
                UpdateSlide15UI(curMode, 0f, 2.5f);
            }
        }

        private void AutoBindSlide15Controls(GameObject parentBody)
        {
            if (parentBody == null) return;

            Transform ctrl = parentBody.transform.Find("Slide15_Controls") ??
                             parentBody.transform.Find("Slide15ControlsPanel") ??
                             parentBody.transform.Find("Slide15_containers");
            if (ctrl == null)
            {
                foreach (Transform t in parentBody.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Slide15_Controls", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.name.IndexOf("Slide15Controls", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ctrl = t;
                        break;
                    }
                }
            }

            if (ctrl != null)
            {
                slide16ControlsPanel = ctrl.gameObject; // Slide 15 in UI is RNAV Basic-T (Slide16 controller)
                slide16ControlsPanel.SetActive(true);

                var s16 = FindFirstObjectByType<Slide16_RNAVBasicTController>();

                // Buttons: IAF Left, IAF Center, IAF Right, LPV (SBAS DA), LNAV/VNAV, LNAV (2D MDA)
                Button[] buttons = ctrl.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons)
                {
                    string bName = b.gameObject.name.ToLower();
                    GameObject hlImg = GetButtonHighlightImage(b);

                    if (bName.Contains("left"))
                    {
                        btnS16Left = b;
                        imgS16LeftBg = b.GetComponent<Image>();
                        btnS16LeftHighlight = hlImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => {
                            if (s16 != null) s16.SetRoute(BasicTRoute.LeftTurnEntry);
                            UpdateSlide16UI(BasicTRoute.LeftTurnEntry, 180f);
                        });
                    }
                    else if (bName.Contains("center"))
                    {
                        btnS16Center = b;
                        imgS16CenterBg = b.GetComponent<Image>();
                        btnS16CenterHighlight = hlImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => {
                            if (s16 != null) s16.SetRoute(BasicTRoute.CenterStraightIn);
                            UpdateSlide16UI(BasicTRoute.CenterStraightIn, 180f);
                        });
                    }
                    else if (bName.Contains("right"))
                    {
                        btnS16Right = b;
                        imgS16RightBg = b.GetComponent<Image>();
                        btnS16RightHighlight = hlImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => {
                            if (s16 != null) s16.SetRoute(BasicTRoute.RightTurnEntry);
                            UpdateSlide16UI(BasicTRoute.RightTurnEntry, 180f);
                        });
                    }
                    else if (bName.Contains("lpv"))
                    {
                        btnS16Lpv = b;
                        imgS16LpvBg = b.GetComponent<Image>();
                        btnS16LpvHighlight = hlImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => {
                            if (s16 != null) s16.SetMinimaMode(RNAVMinimaMode.LPV);
                            if (s16 != null) UpdateSlide16UI(s16.ActiveRoute, 180f, RNAVMinimaMode.LPV);
                        });
                    }
                    else if (bName.Contains("lnav/vnav") || bName.Contains("lnav_vnav") || bName.Contains("lnav-vnav") || bName.Contains("vnav"))
                    {
                        btnS16LnavVnav = b;
                        imgS16LnavVnavBg = b.GetComponent<Image>();
                        btnS16LnavVnavHighlight = hlImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => {
                            if (s16 != null) s16.SetMinimaMode(RNAVMinimaMode.LNAV_VNAV);
                            if (s16 != null) UpdateSlide16UI(s16.ActiveRoute, 180f, RNAVMinimaMode.LNAV_VNAV);
                        });
                    }
                    else if (bName.Contains("lnav"))
                    {
                        btnS16Lnav = b;
                        imgS16LnavBg = b.GetComponent<Image>();
                        btnS16LnavHighlight = hlImg;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => {
                            if (s16 != null) s16.SetMinimaMode(RNAVMinimaMode.LNAV);
                            if (s16 != null) UpdateSlide16UI(s16.ActiveRoute, 180f, RNAVMinimaMode.LNAV);
                        });
                    }
                }

                // Live Readings
                Transform lr = ctrl.Find("Live_Readings_texts (1)") ??
                               ctrl.Find("Live_Readings_texts") ??
                               parentBody.transform.Find("Live_Readings_texts");
                if (lr != null)
                {
                    var texts = lr.GetComponentsInChildren<TextMeshProUGUI>(true);
                    foreach (var t in texts) if (t != null) ApplyLiveReadingFontSize(t);
                    if (texts.Length > 2)
                    {
                        txtS16RouteVal = texts[0];
                        txtS16MinimaVal = texts[1];
                        txtS16CalculationCard = texts[2];
                        ApplyLiveReadingFontSize(txtS16RouteVal);
                        ApplyLiveReadingFontSize(txtS16MinimaVal);
                        ApplyLiveReadingFontSize(txtS16CalculationCard);
                    }
                    else if (texts.Length > 0)
                    {
                        txtS16CalculationCard = texts[0];
                        ApplyLiveReadingFontSize(txtS16CalculationCard);
                    }
                }

                BasicTRoute curRoute = s16 != null ? s16.ActiveRoute : BasicTRoute.RightTurnEntry;
                RNAVMinimaMode curMin = s16 != null ? s16.ActiveMinimaMode : RNAVMinimaMode.LPV;
                UpdateSlide16UI(curRoute, 180f, curMin);
            }
        }

        #endregion

        public void AutoBindCameraBar()
        {
            if (cameraQuickBarRoot == null)
            {
                cameraQuickBarRoot = GameObject.Find("CameraQuickBar")
                    ?? FindChildInRootOrScene(GameObject.Find("Canvas Screen Space"), "CameraQuickBar");
            }

            if (btnCamToggle == null)
            {
                var toggleObj = GameObject.Find("Cam_Toggle_button")
                    ?? FindChildInRootOrScene(GameObject.Find("Canvas Screen Space"), "Cam_Toggle_button");
                if (toggleObj != null) btnCamToggle = toggleObj.GetComponent<Button>();
            }

            if (btnCamToggle != null)
            {
                if (camToggleOutline == null)
                {
                    camToggleOutline = FindChildInRootOrScene(btnCamToggle.gameObject, "Outline (2)");
                }
                btnCamToggle.onClick.RemoveListener(ToggleCameraQuickBar);
                btnCamToggle.onClick.AddListener(ToggleCameraQuickBar);
            }

            if (cameraQuickBarRoot != null)
            {
                if (cameraQuickBarRect == null) cameraQuickBarRect = cameraQuickBarRoot.GetComponent<RectTransform>();
                if (cameraQuickBarCanvasGroup == null)
                {
                    cameraQuickBarCanvasGroup = cameraQuickBarRoot.GetComponent<CanvasGroup>();
                    if (cameraQuickBarCanvasGroup == null) cameraQuickBarCanvasGroup = cameraQuickBarRoot.AddComponent<CanvasGroup>();
                }
                if (!hasCachedCameraBarPos && cameraQuickBarRect != null)
                {
                    cameraQuickBarOpenPos = cameraQuickBarRect.anchoredPosition;
                    hasCachedCameraBarPos = true;
                }
                if (cameraBarAnimCoroutine == null)
                {
                    isCameraBarOpen = cameraQuickBarRoot.activeSelf;
                }
            }

            SyncCameraToggleOutline(isCameraBarOpen);

            var bar = cameraQuickBarRoot;
            if (bar == null) return;

            // 1. Cockpit
            if (btnCamCockpit == null)
            {
                var b = bar.transform.Find("BtnCockpit") ?? bar.transform.Find("BtnCamCockpit");
                if (b != null) btnCamCockpit = b.GetComponent<Button>();
            }
            if (btnCamCockpit != null && imgCamCockpitHighlight == null)
            {
                foreach (Transform c in btnCamCockpit.transform)
                {
                    if (c.name.ToLower().Contains("label") || c.name.ToLower().Contains("text")) continue;
                    if (c.GetComponent<Image>() != null) { imgCamCockpitHighlight = c.gameObject; break; }
                }
            }

            // 2. Side Profile
            if (btnCamSide == null)
            {
                var b = bar.transform.Find("BtnSide") ?? bar.transform.Find("BtnCamSide");
                if (b != null) btnCamSide = b.GetComponent<Button>();
            }
            if (btnCamSide != null && imgCamSideHighlight == null)
            {
                foreach (Transform c in btnCamSide.transform)
                {
                    if (c.name.ToLower().Contains("label") || c.name.ToLower().Contains("text")) continue;
                    if (c.GetComponent<Image>() != null) { imgCamSideHighlight = c.gameObject; break; }
                }
            }

            // 3. Top Radar
            if (btnCamTop == null)
            {
                var b = bar.transform.Find("BtnTop") ?? bar.transform.Find("BtnCamTop");
                if (b != null) btnCamTop = b.GetComponent<Button>();
            }
            if (btnCamTop != null && imgCamTopHighlight == null)
            {
                foreach (Transform c in btnCamTop.transform)
                {
                    if (c.name.ToLower().Contains("label") || c.name.ToLower().Contains("text")) continue;
                    if (c.GetComponent<Image>() != null) { imgCamTopHighlight = c.gameObject; break; }
                }
            }

            // 3.5. Plane Cam (Slide 04 Exclusive)
            if (btnCamPlane == null)
            {
                var b = bar.transform.Find("BtnPlaneCam") ?? bar.transform.Find("BtnCamPlane") ?? bar.transform.Find("BtnPlane");
                if (b != null)
                {
                    btnCamPlane = b.GetComponent<Button>();
                }
                else if (btnCamSide != null)
                {
                    GameObject clone = Instantiate(btnCamSide.gameObject, bar.transform);
                    clone.name = "BtnPlaneCam";
                    int afterIdx = btnCamTop != null
                        ? btnCamTop.transform.GetSiblingIndex() + 1
                        : btnCamSide.transform.GetSiblingIndex() + 1;
                    clone.transform.SetSiblingIndex(afterIdx);
                    var label = clone.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (label != null) label.text = "3. PLANE CAM";
                    btnCamPlane = clone.GetComponent<Button>();
                }
            }
            if (btnCamPlane != null && imgCamPlaneHighlight == null)
            {
                foreach (Transform c in btnCamPlane.transform)
                {
                    if (c.name.ToLower().Contains("label") || c.name.ToLower().Contains("text")) continue;
                    if (c.GetComponent<Image>() != null) { imgCamPlaneHighlight = c.gameObject; break; }
                }
            }

            // 4. Play/Pause
            if (btnPlayPause == null)
            {
                var b = bar.transform.Find("BtnPlayPause");
                if (b != null) btnPlayPause = b.GetComponent<Button>();
            }
            if (btnPlayPause != null)
            {
                if (btnPlayPauseText == null) btnPlayPauseText = btnPlayPause.GetComponentInChildren<TextMeshProUGUI>();
                if (imgCamPlayPauseHighlight == null)
                {
                    foreach (Transform c in btnPlayPause.transform)
                    {
                        if (c.name.ToLower().Contains("label") || c.name.ToLower().Contains("text")) continue;
                        if (c.GetComponent<Image>() != null) { imgCamPlayPauseHighlight = c.gameObject; break; }
                    }
                }
            }

            // Bind click listeners
            if (btnCamCockpit != null)
            {
                btnCamCockpit.onClick.RemoveAllListeners();
                btnCamCockpit.onClick.AddListener(() => ATPL_MasterController.Instance.SetCameraMode(ATPLCameraView.Cockpit));
            }
            if (btnCamSide != null)
            {
                btnCamSide.onClick.RemoveAllListeners();
                btnCamSide.onClick.AddListener(() => ATPL_MasterController.Instance.SetCameraMode(ATPLCameraView.SideProfile));
            }
            if (btnCamTop != null)
            {
                btnCamTop.onClick.RemoveAllListeners();
                btnCamTop.onClick.AddListener(() => ATPL_MasterController.Instance.SetCameraMode(ATPLCameraView.TopRadar));
            }
            if (btnCamPlane != null)
            {
                btnCamPlane.onClick.RemoveAllListeners();
                btnCamPlane.onClick.AddListener(() => ATPL_MasterController.Instance.SetCameraMode(ATPLCameraView.PlaneCam));
            }
            if (btnPlayPause != null)
            {
                btnPlayPause.onClick.RemoveAllListeners();
                btnPlayPause.onClick.AddListener(OnTogglePlayPauseClicked);
            }
        }

        public void ToggleCameraQuickBar()
        {
            if (cameraQuickBarRoot == null)
            {
                cameraQuickBarRoot = GameObject.Find("CameraQuickBar")
                    ?? FindChildInRootOrScene(GameObject.Find("Canvas Screen Space"), "CameraQuickBar");
            }

            SetCameraQuickBarOpen(!isCameraBarOpen, immediate: false);
        }

        public void SetCameraQuickBarOpen(bool open, bool immediate = false)
        {
            isCameraBarOpen = open;
            SyncCameraToggleOutline(open);

            if (cameraQuickBarRoot == null) return;
            if (cameraQuickBarRect == null) cameraQuickBarRect = cameraQuickBarRoot.GetComponent<RectTransform>();
            if (cameraQuickBarCanvasGroup == null)
            {
                cameraQuickBarCanvasGroup = cameraQuickBarRoot.GetComponent<CanvasGroup>();
                if (cameraQuickBarCanvasGroup == null) cameraQuickBarCanvasGroup = cameraQuickBarRoot.AddComponent<CanvasGroup>();
            }
            if (!hasCachedCameraBarPos && cameraQuickBarRect != null)
            {
                cameraQuickBarOpenPos = cameraQuickBarRect.anchoredPosition;
                hasCachedCameraBarPos = true;
            }

            if (cameraBarAnimCoroutine != null)
            {
                StopCoroutine(cameraBarAnimCoroutine);
                cameraBarAnimCoroutine = null;
            }

            if (immediate || !gameObject.activeInHierarchy || cameraQuickBarRect == null)
            {
                cameraQuickBarRoot.SetActive(open);
                if (cameraQuickBarRect != null)
                {
                    cameraQuickBarRect.anchoredPosition = open ? cameraQuickBarOpenPos : (cameraQuickBarOpenPos + new Vector2(-35f, 0f));
                    cameraQuickBarRect.localScale = open ? Vector3.one : new Vector3(0.94f, 0.94f, 1f);
                }
                if (cameraQuickBarCanvasGroup != null)
                {
                    cameraQuickBarCanvasGroup.alpha = open ? 1f : 0f;
                    cameraQuickBarCanvasGroup.interactable = open;
                    cameraQuickBarCanvasGroup.blocksRaycasts = open;
                }
                return;
            }

            cameraBarAnimCoroutine = StartCoroutine(AnimateCameraQuickBarRoutine(open));
        }

        private System.Collections.IEnumerator AnimateCameraQuickBarRoutine(bool open)
        {
            if (open && !cameraQuickBarRoot.activeSelf)
            {
                cameraQuickBarRoot.SetActive(true);
            }

            if (cameraQuickBarCanvasGroup != null)
            {
                cameraQuickBarCanvasGroup.interactable = open;
                cameraQuickBarCanvasGroup.blocksRaycasts = open;
            }

            const float duration = 0.22f;
            float elapsed = 0f;

            Vector2 closedPos = cameraQuickBarOpenPos + new Vector2(-35f, 0f);
            Vector2 startPos = open ? closedPos : cameraQuickBarRect.anchoredPosition;
            Vector2 endPos = open ? cameraQuickBarOpenPos : closedPos;

            Vector3 closedScale = new Vector3(0.94f, 0.94f, 1f);
            Vector3 startScale = open ? closedScale : cameraQuickBarRect.localScale;
            Vector3 endScale = open ? Vector3.one : closedScale;

            float startAlpha = cameraQuickBarCanvasGroup != null ? (open ? 0f : cameraQuickBarCanvasGroup.alpha) : (open ? 0f : 1f);
            float endAlpha = open ? 1f : 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - u, 3f);

                cameraQuickBarRect.anchoredPosition = Vector2.LerpUnclamped(startPos, endPos, ease);
                cameraQuickBarRect.localScale = Vector3.LerpUnclamped(startScale, endScale, ease);
                if (cameraQuickBarCanvasGroup != null)
                {
                    cameraQuickBarCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, ease);
                }
                yield return null;
            }

            cameraQuickBarRect.anchoredPosition = endPos;
            cameraQuickBarRect.localScale = endScale;
            if (cameraQuickBarCanvasGroup != null) cameraQuickBarCanvasGroup.alpha = endAlpha;

            if (!open)
            {
                cameraQuickBarRoot.SetActive(false);
            }
            cameraBarAnimCoroutine = null;
        }

        private void SyncCameraToggleOutline(bool barOpen)
        {
            if (camToggleOutline == null && btnCamToggle != null)
            {
                camToggleOutline = FindChildInRootOrScene(btnCamToggle.gameObject, "Outline (2)");
            }

            if (camToggleOutline != null)
            {
                camToggleOutline.SetActive(!barOpen);
            }
        }

        public void HighlightCameraViewButton(ATPLCameraView view)
        {
            bool cockpitSelected = (view == ATPLCameraView.Cockpit);
            bool sideSelected = (view == ATPLCameraView.SideProfile);
            bool topSelected = (view == ATPLCameraView.TopRadar);
            bool planeSelected = (view == ATPLCameraView.PlaneCam);

            if (imgCamCockpitHighlight != null) imgCamCockpitHighlight.SetActive(cockpitSelected);
            if (imgCamSideHighlight != null) imgCamSideHighlight.SetActive(sideSelected);
            if (imgCamTopHighlight != null) imgCamTopHighlight.SetActive(topSelected);
            if (imgCamPlaneHighlight != null) imgCamPlaneHighlight.SetActive(planeSelected);

            SetCameraButtonTextColor(btnCamCockpit, cockpitSelected);
            SetCameraButtonTextColor(btnCamSide, sideSelected);
            SetCameraButtonTextColor(btnCamTop, topSelected);
            SetCameraButtonTextColor(btnCamPlane, planeSelected);
        }

        private static void SetCameraButtonTextColor(Button btn, bool isSelected)
        {
            if (btn == null) return;
            Color targetColor = isSelected ? Color.black : Color.white;
            var tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null) tmp.color = targetColor;
            var legacy = btn.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (legacy != null) legacy.color = targetColor;
        }

        private void UpdateCameraBarNumbering()
        {
            int num = 1;
            if (btnCamCockpit != null && btnCamCockpit.gameObject.activeSelf)
            {
                SetCameraButtonNumberedLabel(btnCamCockpit, num++, "COCKPIT POV");
            }
            if (btnCamSide != null && btnCamSide.gameObject.activeSelf)
            {
                SetCameraButtonNumberedLabel(btnCamSide, num++, "SIDE PROFILE");
            }
            if (btnCamTop != null && btnCamTop.gameObject.activeSelf)
            {
                SetCameraButtonNumberedLabel(btnCamTop, num++, "TOP RADAR");
            }
            if (btnCamPlane != null && btnCamPlane.gameObject.activeSelf)
            {
                SetCameraButtonNumberedLabel(btnCamPlane, num++, "PLANE CAM");
            }
        }

        private static void SetCameraButtonNumberedLabel(Button btn, int number, string baseLabel)
        {
            if (btn == null) return;
            var tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
            {
                tmp.text = $"{number}. {baseLabel}";
                return;
            }
            var legacy = btn.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (legacy != null)
            {
                legacy.text = $"{number}. {baseLabel}";
            }
        }

        public void OnSkipVOClicked()
        {
            StopVoiceOver();
        }

        private void OnReadAloudClicked()
        {
            OnSkipVOClicked();
        }

        public void SetPanelWidthTo300(GameObject panel)
        {
            // Option 2: Strictly preserve user-crafted RectTransform dimensions and layouts.
            // Do not overwrite sizeDelta or inject LayoutElements at runtime.
            return;
        }

        public void EnforceAllPanelsWidth()
        {
            // Option 2: Strictly preserve user-crafted RectTransform dimensions and layouts.
            return;
        }

        private void SetupButtonListeners()
        {
            if (btnCamCockpit != null) btnCamCockpit.onClick.AddListener(() => ATPL_MasterController.Instance.SetCameraMode(ATPLCameraView.Cockpit));
            if (btnCamSide != null) btnCamSide.onClick.AddListener(() => ATPL_MasterController.Instance.SetCameraMode(ATPLCameraView.SideProfile));
            if (btnCamTop != null) btnCamTop.onClick.AddListener(() => ATPL_MasterController.Instance.SetCameraMode(ATPLCameraView.TopRadar));
            if (btnPlayPause != null) btnPlayPause.onClick.AddListener(OnTogglePlayPauseClicked);

            // Slide 1 Scenario Buttons
            if (btnS1Clear != null) btnS1Clear.onClick.AddListener(() => OnSlide01ScenarioClicked(Slide01Scenario.ClearView));
            if (btnS1Fog != null) btnS1Fog.onClick.AddListener(() => OnSlide01ScenarioClicked(Slide01Scenario.FogView));
            if (btnS1Night != null) btnS1Night.onClick.AddListener(() => OnSlide01ScenarioClicked(Slide01Scenario.NightView));
            if (btnS1Parallel != null) btnS1Parallel.onClick.AddListener(() => OnSlide01ScenarioClicked(Slide01Scenario.ParallelRwys));

            // Slide 2 Controls
            if (sliderS2Angle != null)
            {
                sliderS2Angle.minValue = -45f;
                sliderS2Angle.maxValue = 45f;
                sliderS2Angle.onValueChanged.AddListener(OnSlide02AngleChanged);
            }
            if (sliderS2Point3Z != null) sliderS2Point3Z.onValueChanged.AddListener(OnSlide02Point3ZChanged);
            if (btnS2HighlightDA != null) btnS2HighlightDA.onClick.AddListener(() => OnSlide02MinimaModeClicked(true));
            if (btnS2HighlightMDA != null) btnS2HighlightMDA.onClick.AddListener(() => OnSlide02MinimaModeClicked(false));

            // Slide 3 Category Buttons
            if (btnCatA != null) btnCatA.onClick.AddListener(() => OnSlide03CategoryClicked(0));
            if (btnCatB != null) btnCatB.onClick.AddListener(() => OnSlide03CategoryClicked(1));
            if (btnCatC != null) btnCatC.onClick.AddListener(() => OnSlide03CategoryClicked(2));
            if (btnCatD != null) btnCatD.onClick.AddListener(() => OnSlide03CategoryClicked(3));
            if (btnCatE != null) btnCatE.onClick.AddListener(() => OnSlide03CategoryClicked(4));

            // Slide 4 Sector Buttons
            if (btnSectorNE != null) btnSectorNE.onClick.AddListener(() => OnSlide04SectorClicked(1));
            if (btnSectorSE != null) btnSectorSE.onClick.AddListener(() => OnSlide04SectorClicked(2));
            if (btnSectorSW != null) btnSectorSW.onClick.AddListener(() => OnSlide04SectorClicked(3));
            if (btnSectorNW != null) btnSectorNW.onClick.AddListener(() => OnSlide04SectorClicked(4));

            if (tabBtnLab != null) tabBtnLab.onClick.AddListener(() => SwitchTab(0));
            if (tabBtnVO != null) tabBtnVO.onClick.AddListener(() => SwitchTab(1));
            if (tabBtnCrew != null) tabBtnCrew.onClick.AddListener(() => SwitchTab(2));
            if (btnReplayVO != null)
            {
                btnReplayVO.onClick.RemoveAllListeners();
                btnReplayVO.onClick.AddListener(ReplayCurrentVoiceOver);
            }

            if (btnPrevScene != null) btnPrevScene.onClick.AddListener(() => ATPL_MasterController.Instance.PrevSlide());
            if (btnNextScene != null) btnNextScene.onClick.AddListener(() => ATPL_MasterController.Instance.NextSlide());


            if (slider1 != null) slider1.onValueChanged.AddListener(OnSlider1Changed);
            if (slider2 != null) slider2.onValueChanged.AddListener(OnSlider2Changed);
        }

        public void OnSlide01ScenarioClicked(Slide01Scenario scenario)
        {
            NotifyUserInteractedWithSlide();
            var s1 = FindFirstObjectByType<Slide01_ProblemFramingController>();
            if (s1 != null)
            {
                s1.SetScenario(scenario);
            }
            HighlightScenarioButton(scenario);
        }

        public void HighlightScenarioButton(Slide01Scenario scenario)
        {
            // 1. Toggle modern child highlight images (active for selected, disabled for others)
            if (imgS1ClearHighlight != null) imgS1ClearHighlight.SetActive(scenario == Slide01Scenario.ClearView);
            if (imgS1FogHighlight != null) imgS1FogHighlight.SetActive(scenario == Slide01Scenario.FogView);
            if (imgS1NightHighlight != null) imgS1NightHighlight.SetActive(scenario == Slide01Scenario.NightView);
            if (imgS1ParallelHighlight != null) imgS1ParallelHighlight.SetActive(scenario == Slide01Scenario.ParallelRwys);

            // 2. Legacy button color tint fallback
            Color activeColor = new Color(0f, 0.85f, 1f, 1f);          // Bright Cyan
            Color inactiveColor = new Color(0.12f, 0.18f, 0.28f, 1f);  // Slate

            if (imgS1ClearHighlight == null) SetBtnColor(btnS1Clear, scenario == Slide01Scenario.ClearView ? activeColor : inactiveColor);
            if (imgS1FogHighlight == null) SetBtnColor(btnS1Fog, scenario == Slide01Scenario.FogView ? activeColor : inactiveColor);
            if (imgS1NightHighlight == null) SetBtnColor(btnS1Night, scenario == Slide01Scenario.NightView ? activeColor : inactiveColor);
            if (imgS1ParallelHighlight == null) SetBtnColor(btnS1Parallel, scenario == Slide01Scenario.ParallelRwys ? activeColor : inactiveColor);
        }

        private void SetBtnColor(Button btn, Color c)
        {
            if (btn != null && btn.image != null) btn.image.color = c;
        }

        public void OnSlide02AngleChanged(float val)
        {
            NotifyUserInteractedWithSlide();
            var s2 = FindFirstObjectByType<Slide02_StraightInAndMinimaController>();
            if (s2 != null) s2.SetTrackAngle(val);

            bool isStraightIn = Mathf.Abs(val) <= 15f;
            if (sliderS2AngleVal != null)
            {
                sliderS2AngleVal.text = $"{val:F0}° ({(isStraightIn ? "Straight-In ±15°" : "Circling >15°")})";
            }
            UpdateFormulaText();
        }

        public void OnSlide02Point3ZChanged(float val)
        {
            NotifyUserInteractedWithSlide();
            var s2 = FindFirstObjectByType<Slide02_StraightInAndMinimaController>();
            if (s2 != null) s2.SetPoint3ZOffset(val);

            if (sliderS2Point3ZVal != null)
            {
                sliderS2Point3ZVal.text = $"+{val:F0}m";
            }
        }

        public void OnSlide02MinimaModeClicked(bool isPrecision)
        {
            NotifyUserInteractedWithSlide();
            var s2 = FindFirstObjectByType<Slide02_StraightInAndMinimaController>();
            if (s2 != null) s2.SetPrecisionMode(isPrecision);

            if (imgS2DAHighlight != null) imgS2DAHighlight.SetActive(isPrecision);
            if (imgS2MDAHighlight != null) imgS2MDAHighlight.SetActive(!isPrecision);

            Color activeColor = new Color(0f, 0.85f, 1f, 1f);
            Color inactiveColor = new Color(0.12f, 0.18f, 0.28f, 1f);
            if (imgS2DAHighlight == null) SetBtnColor(btnS2HighlightDA, isPrecision ? activeColor : inactiveColor);
            if (imgS2MDAHighlight == null) SetBtnColor(btnS2HighlightMDA, !isPrecision ? activeColor : inactiveColor);

            UpdateFormulaText();
        }

        public void OnSlide03CategoryClicked(int catIndex)
        {
            NotifyUserInteractedWithSlide();
            var s3 = FindFirstObjectByType<Slide03_SpeedCategoriesController>();
            if (s3 != null)
            {
                s3.SetCategory(catIndex);
            }

            // Runtime Image.color / Text.color overrides removed to preserve scene-designed UI styling.
            for (int i = 0; i < 5; i++)
            {
                bool isActive = (i == catIndex);
                if (catRowImages != null && i < catRowImages.Length && catRowImages[i] != null)
                {
                    if (catRowImages[i].sprite != null)
                    {
                        catRowImages[i].color = isActive ? Color.white : new Color(0.7f, 0.7f, 0.7f, 0.5f);
                    }
                }
            }

            // 3. Toggle modern button child highlight images
            for (int i = 0; i < 5; i++)
            {
                if (slide03CatButtonHighlights != null && i < slide03CatButtonHighlights.Length && slide03CatButtonHighlights[i] != null)
                {
                    slide03CatButtonHighlights[i].SetActive(i == catIndex);
                }
            }

            // 4. Toggle modern Table category row highlight images
            for (int i = 0; i < 5; i++)
            {
                if (slide03TableHighlights != null && i < slide03TableHighlights.Length && slide03TableHighlights[i] != null)
                {
                    slide03TableHighlights[i].SetActive(i == catIndex);
                }
            }

            UpdateFormulaText();
        }

        public void EnsureSlide03UIExists()
        {
            if (GameObject.Find("InteractiveBody_Slide03") != null) return;
            if (slide03ControlsPanel != null) return;

            Transform parentTransform = null;
            if (slide02ControlsPanel != null)
            {
                parentTransform = slide02ControlsPanel.transform.parent;
            }
            else if (tabContentLab != null)
            {
                var content = tabContentLab.transform.Find("Scroll View/Viewport/Content");
                parentTransform = content != null ? content : tabContentLab.transform;
            }

            if (parentTransform == null) return;

            var existing = parentTransform.Find("Slide03ControlsPanel");
            if (existing != null)
            {
                slide03ControlsPanel = existing.gameObject;
                SetPanelWidthTo300(slide03ControlsPanel);
                return;
            }

            // Create Slide03ControlsPanel
            GameObject panelObj = new GameObject("Slide03ControlsPanel");
            panelObj.transform.SetParent(parentTransform, false);

            RectTransform pRt = panelObj.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(0.5f, 1f);
            pRt.sizeDelta = new Vector2(300f, 260f);

            var le = panelObj.AddComponent<LayoutElement>();
            le.minWidth = 300f;
            le.preferredWidth = 300f;

            var vlg = panelObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = panelObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = labTitleText != null ? labTitleText.font : null;

            // 1. Header label
            GameObject hdrObj = new GameObject("HeaderLabel");
            hdrObj.transform.SetParent(panelObj.transform, false);
            var hdrTmp = hdrObj.AddComponent<TextMeshProUGUI>();
            if (font != null) hdrTmp.font = font;
            hdrTmp.fontSize = 12f;
            hdrTmp.fontStyle = FontStyles.Bold;
            hdrTmp.text = "<color=#00E5FF>ICAO AIRCRAFT CATEGORIES (A–E)</color>";
            hdrTmp.alignment = TextAlignmentOptions.Center;

            // 2. Category Buttons Row
            GameObject btnRowObj = new GameObject("CatButtonsRow");
            btnRowObj.transform.SetParent(panelObj.transform, false);
            var hlg = btnRowObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            var brRt = btnRowObj.GetComponent<RectTransform>();
            brRt.sizeDelta = new Vector2(0f, 44f);

            string[] btnLabels = new string[]
            {
                "CAT A\n<size=8.5><91 KT</size>",
                "CAT B\n<size=8.5>91-120</size>",
                "CAT C\n<size=8.5>121-140</size>",
                "CAT D\n<size=8.5>141-165</size>",
                "CAT E\n<size=8.5>166-210</size>"
            };

            for (int i = 0; i < 5; i++)
            {
                int catIndex = i;
                GameObject bObj = new GameObject($"Btn_Cat_{((char)('A' + i))}");
                bObj.transform.SetParent(btnRowObj.transform, false);
                var bImg = bObj.AddComponent<Image>();
                bImg.color = new Color(0.12f, 0.18f, 0.28f, 1f);
                var btn = bObj.AddComponent<Button>();
                btn.targetGraphic = bImg;
                btn.onClick.AddListener(() => OnSlide03CategoryClicked(catIndex));
                catButtonsList[i] = btn;

                GameObject bTextObj = new GameObject("Text");
                bTextObj.transform.SetParent(bObj.transform, false);
                var btRt = bTextObj.AddComponent<RectTransform>();
                btRt.anchorMin = Vector2.zero;
                btRt.anchorMax = Vector2.one;
                btRt.offsetMin = Vector2.zero;
                btRt.offsetMax = Vector2.zero;
                var bTmp = bTextObj.AddComponent<TextMeshProUGUI>();
                if (font != null) bTmp.font = font;
                bTmp.fontSize = 11f;
                bTmp.fontStyle = FontStyles.Bold;
                bTmp.alignment = TextAlignmentOptions.Center;
                bTmp.text = btnLabels[i];
                bTmp.raycastTarget = false;
            }

            btnCatA = catButtonsList[0];
            btnCatB = catButtonsList[1];
            btnCatC = catButtonsList[2];
            btnCatD = catButtonsList[3];
            btnCatE = catButtonsList[4];

            // 3. Speed Categories Chart Container
            slide03ChartPanel = new GameObject("Slide03ChartPanel");
            slide03ChartPanel.transform.SetParent(panelObj.transform, false);
            var chartVlg = slide03ChartPanel.AddComponent<VerticalLayoutGroup>();
            chartVlg.spacing = 3f;
            chartVlg.childControlWidth = true;
            chartVlg.childControlHeight = false;
            chartVlg.childForceExpandWidth = true;
            chartVlg.childForceExpandHeight = false;

            // Chart Table Header
            GameObject tblHdr = new GameObject("ChartHeader");
            tblHdr.transform.SetParent(slide03ChartPanel.transform, false);
            var thRt = tblHdr.AddComponent<RectTransform>();
            thRt.sizeDelta = new Vector2(0f, 20f);
            var thBg = tblHdr.AddComponent<Image>();
            thBg.color = new Color(0.12f, 0.16f, 0.24f, 0.9f);
            var thTextObj = new GameObject("Text");
            thTextObj.transform.SetParent(tblHdr.transform, false);
            var thtRt = thTextObj.AddComponent<RectTransform>();
            thtRt.anchorMin = Vector2.zero;
            thtRt.anchorMax = Vector2.one;
            thtRt.offsetMin = new Vector2(8f, 0f);
            thtRt.offsetMax = new Vector2(-8f, 0f);
            var thTmp = thTextObj.AddComponent<TextMeshProUGUI>();
            if (font != null) thTmp.font = font;
            thTmp.fontSize = 9.5f;
            thTmp.fontStyle = FontStyles.Bold;
            thTmp.text = "<color=#94A3B8>CAT    VAT (KT)    INITIAL    FINAL    CIRCLING    AIRCRAFT</color>";
            thTmp.alignment = TextAlignmentOptions.MidlineLeft;
            thTmp.raycastTarget = false;

            // 5 Category Rows
            string[] rowTexts = new string[]
            {
                "<b>CAT A</b>   < 91 kt     90-150     70-100    100 kt     Cessna",
                "<b>CAT B</b>   91-120     120-180    85-130    135 kt     ATR-72",
                "<b>CAT C</b>   121-140   160-240   115-160   180 kt     Low-Poly",
                "<b>CAT D</b>   141-165   185-250   130-185   205 kt     A320",
                "<b>CAT E</b>   166-210   185-250   155-230   240 kt     F-15"
            };

            for (int i = 0; i < 5; i++)
            {
                int catIndex = i;
                GameObject rowObj = new GameObject($"CatRow_{((char)('A' + i))}");
                rowObj.transform.SetParent(slide03ChartPanel.transform, false);
                var rRt = rowObj.AddComponent<RectTransform>();
                rRt.sizeDelta = new Vector2(0f, 28f);

                catRowHighlights[i] = rowObj.AddComponent<Image>();
                catRowHighlights[i].color = new Color(0.08f, 0.12f, 0.18f, 0.85f);

                catRowButtons[i] = rowObj.AddComponent<Button>();
                catRowButtons[i].targetGraphic = catRowHighlights[i];
                catRowButtons[i].onClick.AddListener(() => OnSlide03CategoryClicked(catIndex));

                // Image placeholder
                GameObject imgObj = new GameObject("RowImagePlaceholder");
                imgObj.transform.SetParent(rowObj.transform, false);
                var iRt = imgObj.AddComponent<RectTransform>();
                iRt.anchorMin = Vector2.zero;
                iRt.anchorMax = Vector2.one;
                iRt.offsetMin = Vector2.zero;
                iRt.offsetMax = Vector2.zero;
                catRowImages[i] = imgObj.AddComponent<Image>();
                catRowImages[i].color = new Color(1f, 1f, 1f, 0.04f);
                catRowImages[i].raycastTarget = false;

                // Text overlay
                GameObject txtObj = new GameObject("RowText");
                txtObj.transform.SetParent(rowObj.transform, false);
                var tRt = txtObj.AddComponent<RectTransform>();
                tRt.anchorMin = Vector2.zero;
                tRt.anchorMax = Vector2.one;
                tRt.offsetMin = new Vector2(8f, 0f);
                tRt.offsetMax = new Vector2(-8f, 0f);
                catRowTexts[i] = txtObj.AddComponent<TextMeshProUGUI>();
                if (font != null) catRowTexts[i].font = font;
                catRowTexts[i].fontSize = 9.5f;
                catRowTexts[i].text = rowTexts[i];
                catRowTexts[i].alignment = TextAlignmentOptions.MidlineLeft;
                catRowTexts[i].raycastTarget = false;
            }

            slide03ControlsPanel = panelObj;
        }

        public void EnsureSlide04UIExists()
        {
            if (slide04ControlsPanel != null) return;

            Transform parentTransform = null;
            if (slide03ControlsPanel != null)
            {
                parentTransform = slide03ControlsPanel.transform.parent;
            }
            else if (slide02ControlsPanel != null)
            {
                parentTransform = slide02ControlsPanel.transform.parent;
            }
            else if (tabContentLab != null)
            {
                var content = tabContentLab.transform.Find("Scroll View/Viewport/Content");
                parentTransform = content != null ? content : tabContentLab.transform;
            }

            if (parentTransform == null) return;

            var existing = parentTransform.Find("Slide04ControlsPanel");
            if (existing != null)
            {
                slide04ControlsPanel = existing.gameObject;
                SetPanelWidthTo300(slide04ControlsPanel);
                return;
            }

            // Create Slide04ControlsPanel
            GameObject panelObj = new GameObject("Slide04ControlsPanel");
            panelObj.transform.SetParent(parentTransform, false);

            RectTransform pRt = panelObj.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(0.5f, 1f);
            pRt.sizeDelta = new Vector2(300f, 240f);

            var le = panelObj.AddComponent<LayoutElement>();
            le.minWidth = 300f;
            le.preferredWidth = 300f;

            var vlg = panelObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = panelObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = labTitleText != null ? labTitleText.font : null;

            // 1. Header label
            GameObject hdrObj = new GameObject("HeaderLabel");
            hdrObj.transform.SetParent(panelObj.transform, false);
            var hdrTmp = hdrObj.AddComponent<TextMeshProUGUI>();
            if (font != null) hdrTmp.font = font;
            hdrTmp.fontSize = 12f;
            hdrTmp.fontStyle = FontStyles.Bold;
            hdrTmp.text = "<color=#00E5FF>ICAO MINIMUM SECTOR ALTITUDES (25 NM MSA)</color>";
            hdrTmp.alignment = TextAlignmentOptions.Center;

            // 2. 4 Quadrant Buttons (Horizontal row)
            GameObject btnRowObj = new GameObject("SectorButtonsRow");
            btnRowObj.transform.SetParent(panelObj.transform, false);
            var hlg = btnRowObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            var brRt = btnRowObj.GetComponent<RectTransform>();
            brRt.sizeDelta = new Vector2(0f, 44f);

            string[] btnLabels = new string[]
            {
                "ALL\n<size=8>25 NM</size>",
                "NE\n<size=8>000°-090°</size>",
                "SE\n<size=8>090°-180°</size>",
                "SW\n<size=8>180°-270°</size>",
                "NW\n<size=8>270°-360°</size>"
            };

            for (int i = 0; i < 5; i++)
            {
                int btnIndex = i;
                GameObject bObj = new GameObject($"BtnSector_{i}");
                bObj.transform.SetParent(btnRowObj.transform, false);

                var img = bObj.AddComponent<Image>();
                img.color = new Color(0.12f, 0.18f, 0.28f, 1f);

                var btn = bObj.AddComponent<Button>();
                var colors = btn.colors;
                colors.highlightedColor = new Color(0.25f, 0.35f, 0.50f, 1f);
                colors.pressedColor = new Color(0.10f, 0.20f, 0.35f, 1f);
                btn.colors = colors;

                GameObject tObj = new GameObject("Text");
                tObj.transform.SetParent(bObj.transform, false);
                var tmp = tObj.AddComponent<TextMeshProUGUI>();
                if (font != null) tmp.font = font;
                tmp.fontSize = 9.5f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.text = btnLabels[i];
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Color.white;
                var tRt = tObj.GetComponent<RectTransform>();
                tRt.anchorMin = Vector2.zero;
                tRt.anchorMax = Vector2.one;
                tRt.offsetMin = Vector2.zero;
                tRt.offsetMax = Vector2.zero;

                btn.onClick.AddListener(() => OnSlide04SectorClicked(btnIndex));
                sectorButtonsList[i] = btn;
                sectorBtnHighlights[i] = img;
                sectorBtnTexts[i] = tmp;
            }

            // 3. Sector Info Box
            GameObject infoBox = new GameObject("SectorInfoBox");
            infoBox.transform.SetParent(panelObj.transform, false);
            var infoBg = infoBox.AddComponent<Image>();
            infoBg.color = new Color(0.06f, 0.10f, 0.16f, 0.90f);
            var infoRt = infoBox.GetComponent<RectTransform>();
            infoRt.sizeDelta = new Vector2(0f, 110f);

            var infoPad = infoBox.AddComponent<VerticalLayoutGroup>();
            infoPad.padding = new RectOffset(10, 10, 8, 8);
            infoPad.spacing = 4f;
            infoPad.childControlWidth = true;
            infoPad.childControlHeight = false;

            GameObject infoTxtObj = new GameObject("InfoText");
            infoTxtObj.transform.SetParent(infoBox.transform, false);
            slide04InfoText = infoTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) slide04InfoText.font = font;
            slide04InfoText.fontSize = 11f;
            slide04InfoText.alignment = TextAlignmentOptions.TopLeft;

            slide04ControlsPanel = panelObj;
        }

        private void UpdateSlide04ModernHighlights(int btnIndex)
        {
            // Update Sector Button Highlights (child images in InteractiveBody_Slide04)
            for (int i = 0; i < 5; i++)
            {
                bool isActive = (i == btnIndex);
                if (slide04SectorButtonHighlights != null && i < slide04SectorButtonHighlights.Length && slide04SectorButtonHighlights[i] != null)
                {
                    slide04SectorButtonHighlights[i].SetActive(isActive);
                }

                // If button itself has background image or text, tint active vs inactive
                if (slide04SectorButtons != null && i < slide04SectorButtons.Length && slide04SectorButtons[i] != null)
                {
                    var btn = slide04SectorButtons[i];
                    var childImages = btn.GetComponentsInChildren<Image>(true);
                    foreach (var img in childImages)
                    {
                        if (img.gameObject == btn.gameObject) continue; // skip transparent raycast target
                        if (slide04SectorButtonHighlights[i] != null && img.gameObject == slide04SectorButtonHighlights[i]) continue;
                        img.color = isActive ? Color.white : new Color(0.7f, 0.72f, 0.8f, 0.75f);
                    }

                    var childTxt = btn.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (childTxt != null)
                    {
                        childTxt.color = isActive ? Color.white : new Color(0.65f, 0.7f, 0.8f, 1f);
                    }
                }

                if (slide04TableHighlights != null && i < slide04TableHighlights.Length && slide04TableHighlights[i] != null)
                {
                    slide04TableHighlights[i].SetActive(isActive);
                }
            }

            // Update World Space Badges (if present in Slide04_world_space_images)
            if (slide04WorldSpaceImagesRoot != null)
            {
                slide04WorldSpaceImagesRoot.SetActive(true);
                for (int i = 0; i < 5; i++)
                {
                    if (slide04WorldSpaceBadges[i] != null)
                    {
                        if (btnIndex == 0)
                        {
                            // Overview: Show all badges
                            slide04WorldSpaceBadges[i].SetActive(true);
                        }
                        else
                        {
                            // Specific sector: Show center VOR badge + active sector badge
                            slide04WorldSpaceBadges[i].SetActive(i == 0 || i == btnIndex);
                        }
                    }
                }
            }
        }

        public void OnSlide04SectorClicked(int btnIndex)
        {
            NotifyUserInteractedWithSlide();
            var s4 = FindFirstObjectByType<Slide04_MinimumSectorAltitudeController>();
            if (s4 != null && btnIndex > 0 && !s4.IsOverviewMode && s4.ActiveSectorIndex == (btnIndex - 1))
            {
                // Clicking the already-active sector button toggles back to 25 NM Overview mode!
                btnIndex = 0;
            }

            UpdateSlide04ModernHighlights(btnIndex);

            if (btnIndex == 0)
            {
                // Overview Mode
                if (s4 != null) s4.SetOverviewMode();

                if (slide04InfoText != null)
                {
                    slide04InfoText.text = $"<b>VIEW:</b> <color=#00E5FF>ICAO 25 NM MINIMUM SECTOR ALTITUDES (MSA)</color>\n" +
                                           $"<b>CENTER:</b> VOR/DME [VHP1] (Elevation: 384 FT)\n" +
                                           $"<b>PROTECTED RADIUS:</b> 25 NM Sector Area + <color=#FFFFFF>+5 NM Buffer (30 NM Total)</color>\n" +
                                           $"<b>MOC:</b> <color=#00FF66>+1,000 FT (300 m)</color> buffer above controlling obstacles\n" +
                                           $"<b>CONTROLS:</b> Click NE, SE, SW, or NW to inspect holding pattern flight.";
                }

                var cam = FindFirstObjectByType<ATPL_CameraController>();
                if (cam != null)
                {
                    cam.ResetSideCamPan();
                    if (cam.CurrentView == ATPLCameraView.TopRadar || cam.CurrentView == ATPLCameraView.SideProfile)
                    {
                        cam.SetCameraView(cam.CurrentView, immediate: false);
                    }
                }

                UpdateFormulaText();
                return;
            }

            int secIndex = Mathf.Clamp(btnIndex - 1, 0, 3);
            if (s4 != null)
            {
                s4.SetSector(secIndex);
            }

            // Update Info Box
            if (slide04InfoText != null)
            {
                string secName = s4 != null ? s4.GetSectorName(secIndex) : "NORTH-EAST SECTOR";
                string obsName = s4 != null ? s4.GetSectorObstacleName(secIndex) : "North_east_building";
                float peak = s4 != null ? s4.GetSectorPeakHeight(secIndex) * 3.28084f : 2400f;
                float msa = s4 != null ? s4.GetSectorMSAAltitude(secIndex) * 3.28084f : 3400f;

                slide04InfoText.text = $"<b>SECTOR:</b> <color=#{ColorUtility.ToHtmlStringRGB(SectorColors[secIndex])}>{secName}</color>\n" +
                                       $"<b>CONTROLLING OBSTACLE:</b> {obsName.ToUpper()}\n" +
                                       $"<b>OBSTACLE PEAK:</b> {peak:F0} FT  |  <b>MOC:</b> <color=#00FF66>+1,000 FT (300 m)</color>\n" +
                                       $"<b>MINIMUM SECTOR ALTITUDE:</b> <color=#FFD700>{msa:F0} FT</color>\n" +
                                       $"<b>PROTECTION:</b> 25 NM Sector + 5 NM Buffer (ICAO PANS-OPS)";
            }

            // Update camera if Top or Side view is active
            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null)
            {
                camCtrl.ResetSideCamPan();
                if (camCtrl.CurrentView == ATPLCameraView.TopRadar || camCtrl.CurrentView == ATPLCameraView.SideProfile)
                {
                    camCtrl.SetCameraView(camCtrl.CurrentView, immediate: false);
                }
            }

            UpdateFormulaText();
        }

        public void EnsureSlide05UIExists()
        {
            if (slide05ControlsPanel != null) return;

            Transform parentTransform = null;
            if (slide04ControlsPanel != null)
            {
                parentTransform = slide04ControlsPanel.transform.parent;
            }
            else if (slide03ControlsPanel != null)
            {
                parentTransform = slide03ControlsPanel.transform.parent;
            }
            else if (slide02ControlsPanel != null)
            {
                parentTransform = slide02ControlsPanel.transform.parent;
            }
            else if (tabContentLab != null)
            {
                var content = tabContentLab.transform.Find("Scroll View/Viewport/Content");
                parentTransform = content != null ? content : tabContentLab.transform;
            }

            if (parentTransform == null) return;

            var existing = parentTransform.Find("Slide05ControlsPanel");
            if (existing != null)
            {
                slide05ControlsPanel = existing.gameObject;
                SetPanelWidthTo300(slide05ControlsPanel);
                return;
            }

            // Create Slide05ControlsPanel
            GameObject panelObj = new GameObject("Slide05ControlsPanel");
            panelObj.transform.SetParent(parentTransform, false);

            RectTransform pRt = panelObj.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(0.5f, 1f);
            pRt.sizeDelta = new Vector2(300f, 260f);

            var le = panelObj.AddComponent<LayoutElement>();
            le.minWidth = 300f;
            le.preferredWidth = 300f;

            var vlg = panelObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = panelObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = labTitleText != null ? labTitleText.font : null;

            // 1. Header label
            GameObject hdrObj = new GameObject("HeaderLabel");
            hdrObj.transform.SetParent(panelObj.transform, false);
            var hdrTmp = hdrObj.AddComponent<TextMeshProUGUI>();
            if (font != null) hdrTmp.font = font;
            hdrTmp.fontSize = 12f;
            hdrTmp.fontStyle = FontStyles.Bold;
            hdrTmp.text = "<color=#00E5FF>ILS LOCALIZER & GLIDESLOPE BEAMS (PRECISION VS NPA)</color>";
            hdrTmp.alignment = TextAlignmentOptions.Center;

            // 2. Clone or Create Localizer Slider Group
            if (sliderGroup1 != null)
            {
                GameObject locGroup = Instantiate(sliderGroup1, panelObj.transform);
                locGroup.name = "SliderGroup_S5_Localizer";
                locGroup.SetActive(true);

                TextMeshProUGUI[] tmps = locGroup.GetComponentsInChildren<TextMeshProUGUI>();
                if (tmps.Length > 0) tmps[0].text = "AIRCRAFT LATERAL OFFSET (LOCALIZER)";
                if (tmps.Length > 1)
                {
                    sliderS5LocVal = tmps[1];
                    sliderS5LocVal.text = "0.0 dots (ON CENTERLINE)";
                }

                sliderS5Localizer = locGroup.GetComponentInChildren<Slider>();
                if (sliderS5Localizer != null)
                {
                    sliderS5Localizer.minValue = -2.5f;
                    sliderS5Localizer.maxValue = 2.5f;
                    sliderS5Localizer.value = 0f;
                    sliderS5Localizer.onValueChanged.RemoveAllListeners();
                    sliderS5Localizer.onValueChanged.AddListener(OnSlide05LocalizerChanged);
                }
            }

            // 3. Clone or Create Glideslope Slider Group
            if (sliderGroup1 != null)
            {
                GameObject gsGroup = Instantiate(sliderGroup1, panelObj.transform);
                gsGroup.name = "SliderGroup_S5_Glideslope";
                gsGroup.SetActive(true);

                TextMeshProUGUI[] tmpsGs = gsGroup.GetComponentsInChildren<TextMeshProUGUI>();
                if (tmpsGs.Length > 0) tmpsGs[0].text = "AIRCRAFT VERTICAL OFFSET (GLIDESLOPE)";
                if (tmpsGs.Length > 1)
                {
                    sliderS5GsVal = tmpsGs[1];
                    sliderS5GsVal.text = "0.0 dots (ON GLIDEPATH)";
                }

                sliderS5Glideslope = gsGroup.GetComponentInChildren<Slider>();
                if (sliderS5Glideslope != null)
                {
                    sliderS5Glideslope.minValue = -2.0f;
                    sliderS5Glideslope.maxValue = 2.0f;
                    sliderS5Glideslope.value = 0f;
                    sliderS5Glideslope.onValueChanged.RemoveAllListeners();
                    sliderS5Glideslope.onValueChanged.AddListener(OnSlide05GlideslopeChanged);
                }
            }

            // 4. Buttons Row (Horizontal layout)
            GameObject btnRowObj = new GameObject("S5_ButtonsRow");
            btnRowObj.transform.SetParent(panelObj.transform, false);
            var hlg = btnRowObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            var brRt = btnRowObj.GetComponent<RectTransform>();
            brRt.sizeDelta = new Vector2(0f, 42f);

            // Button 1: Center Line
            GameObject b1Obj = new GameObject("Btn_CenterLine");
            b1Obj.transform.SetParent(btnRowObj.transform, false);
            var b1Img = b1Obj.AddComponent<Image>();
            b1Img.color = new Color(0.12f, 0.22f, 0.35f, 1f);
            btnS5CenterLine = b1Obj.AddComponent<Button>();
            btnS5CenterLine.targetGraphic = b1Img;
            btnS5CenterLine.onClick.AddListener(OnSlide05CenterLineClicked);

            GameObject b1TextObj = new GameObject("Text");
            b1TextObj.transform.SetParent(b1Obj.transform, false);
            var b1Tmp = b1TextObj.AddComponent<TextMeshProUGUI>();
            if (font != null) b1Tmp.font = font;
            b1Tmp.fontSize = 10f;
            b1Tmp.fontStyle = FontStyles.Bold;
            b1Tmp.text = "🎯 CENTER LINE";
            b1Tmp.alignment = TextAlignmentOptions.Center;
            b1Tmp.raycastTarget = false;
            var b1tRt = b1TextObj.GetComponent<RectTransform>();
            b1tRt.anchorMin = Vector2.zero;
            b1tRt.anchorMax = Vector2.one;
            b1tRt.offsetMin = Vector2.zero;
            b1tRt.offsetMax = Vector2.zero;

            // Button 2: Trigger Glideslope Out
            GameObject b2Obj = new GameObject("Btn_TriggerGsOut");
            b2Obj.transform.SetParent(btnRowObj.transform, false);
            btnS5TriggerGsOutImg = b2Obj.AddComponent<Image>();
            btnS5TriggerGsOutImg.color = new Color(0.20f, 0.12f, 0.15f, 1f);
            btnS5TriggerGsOut = b2Obj.AddComponent<Button>();
            btnS5TriggerGsOut.targetGraphic = btnS5TriggerGsOutImg;
            btnS5TriggerGsOut.onClick.AddListener(OnSlide05TriggerGsOutClicked);

            GameObject b2TextObj = new GameObject("Text");
            b2TextObj.transform.SetParent(b2Obj.transform, false);
            btnS5TriggerGsOutText = b2TextObj.AddComponent<TextMeshProUGUI>();
            if (font != null) btnS5TriggerGsOutText.font = font;
            btnS5TriggerGsOutText.fontSize = 10f;
            btnS5TriggerGsOutText.fontStyle = FontStyles.Bold;
            btnS5TriggerGsOutText.text = "⚠️ TRIGGER GLIDESLOPE OUT";
            btnS5TriggerGsOutText.alignment = TextAlignmentOptions.Center;
            btnS5TriggerGsOutText.color = new Color(1f, 0.45f, 0.45f, 1f);
            btnS5TriggerGsOutText.raycastTarget = false;
            var b2tRt = b2TextObj.GetComponent<RectTransform>();
            b2tRt.anchorMin = Vector2.zero;
            b2tRt.anchorMax = Vector2.one;
            b2tRt.offsetMin = Vector2.zero;
            b2tRt.offsetMax = Vector2.zero;

            // 5. Info Box
            GameObject infoBox = new GameObject("Slide05InfoBox");
            infoBox.transform.SetParent(panelObj.transform, false);
            var infoBg = infoBox.AddComponent<Image>();
            infoBg.color = new Color(0.06f, 0.10f, 0.16f, 0.90f);
            var infoRt = infoBox.GetComponent<RectTransform>();
            infoRt.sizeDelta = new Vector2(0f, 110f);

            var infoPad = infoBox.AddComponent<VerticalLayoutGroup>();
            infoPad.padding = new RectOffset(10, 10, 8, 8);
            infoPad.spacing = 4f;
            infoPad.childControlWidth = true;
            infoPad.childControlHeight = false;

            GameObject infoTxtObj = new GameObject("InfoText");
            infoTxtObj.transform.SetParent(infoBox.transform, false);
            slide05InfoText = infoTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) slide05InfoText.font = font;
            slide05InfoText.fontSize = 11f;
            slide05InfoText.alignment = TextAlignmentOptions.TopLeft;

            slide05ControlsPanel = panelObj;
            UpdateSlide05UI(0f, 0f, false);
        }

        public void OnSlide05LocalizerChanged(float val)
        {
            var s5 = FindFirstObjectByType<Slide05_ILSGlideslopeController>();
            if (s5 != null)
            {
                s5.SetLocalizerOffsetDots(val);
            }
            if (sliderS5LocVal != null)
            {
                sliderS5LocVal.text = $"{val:+0.0;-0.0;0.0} dots";
            }
            UpdateFormulaText();
        }

        public void OnSlide05GlideslopeChanged(float val)
        {
            var s5 = FindFirstObjectByType<Slide05_ILSGlideslopeController>();
            if (s5 != null)
            {
                s5.SetGlideslopeOffsetDots(val);
            }
            if (sliderS5GsVal != null)
            {
                sliderS5GsVal.text = $"{val:+0.0;-0.0;0.0} dots";
            }
            UpdateFormulaText();
        }

        public void OnSlide05CenterLineClicked()
        {
            if (sliderS5Localizer != null) sliderS5Localizer.value = 0f;
            if (sliderS5Glideslope != null) sliderS5Glideslope.value = 0f;

            var s5 = FindFirstObjectByType<Slide05_ILSGlideslopeController>();
            if (s5 != null)
            {
                s5.CenterNeedles();
                s5.SetGlideslopeFailure(false);
                UpdateSlide05UI(0f, 0f, false);
            }
            else
            {
                UpdateSlide05UI(0f, 0f, false);
            }

            UpdateSlideText(GetSlide05InitialText());
            UpdateFormulaText();
        }

        public void OnSlide05TriggerGsOutClicked()
        {
            var s5 = FindFirstObjectByType<Slide05_ILSGlideslopeController>();
            if (s5 != null)
            {
                s5.ToggleGlideslopeFailure();
                UpdateSlide05UI(s5.LocalizerOffsetDots, s5.GlideslopeOffsetDots, s5.IsGlideslopeFailed);
            }
            UpdateFormulaText();

            // When trigger glideslope out button is pressed, play Slide05-red glidescopr VO
            AudioClip redGsClip = GetSlide05RedGlideslopeClip();
            if (redGsClip != null)
            {
                PlayCustomVoiceOver(redGsClip);
            }

            if (s5 != null && s5.IsGlideslopeFailed)
            {
                UpdateSlideText(GetSlide05RedGlideslopeText());
            }
            else
            {
                UpdateSlideText(GetSlide05InitialText());
            }
        }

        private void UpdateSlide05UI(float locDots, float gsDots, bool gsFailed)
        {
            if (sliderS5LocVal != null)
            {
                sliderS5LocVal.text = $"{locDots:+0.0;-0.0;0.0} dots";
            }
            if (sliderS5GsVal != null)
            {
                sliderS5GsVal.text = $"{gsDots:+0.0;-0.0;0.0} dots";
            }

            if (btnS5TriggerGsOutHighlight != null)
            {
                btnS5TriggerGsOutHighlight.SetActive(gsFailed);
            }
            if (btnS5CenterLineHighlight != null)
            {
                btnS5CenterLineHighlight.SetActive(!gsFailed);
            }

            if (slide05InfoText != null)
            {
                if (!gsFailed)
                {
                    slide05InfoText.text = "<b>SYSTEM:</b> <color=#00E5FF>ILS PRECISION APPROACH (CAT I)</color>\n" +
                                           "<b>LATERAL:</b> VHF Localizer (±2.5° Course Sector)\n" +
                                           "<b>VERTICAL:</b> <color=#E879F9>UHF Glideslope 3.0° Beam -> Decision Altitude (DA: 200 FT)</color>\n" +
                                           "<b>STATUS:</b> Both LOC and GS transmitters fully operational.";
                }
                else
                {
                    slide05InfoText.text = "<b>SYSTEM:</b> <color=#FF4444>NON-PRECISION APPROACH (LOC-ONLY)</color>\n" +
                                           "<b>FAILURE:</b> <color=#FF4444>GLIDESLOPE OUT / INOPERATIVE</color>\n" +
                                           "<b>MINIMA:</b> <color=#FFD700>Mandatory MDA: 450 FT AGL (Hard Floor Enforced)</color>\n" +
                                           "<b>RULE:</b> Without vertical ILS guidance, you must use published LOC MDA/H!";
                }
            }

            // Update Slide 05 World-Space Image visibility
            if (slide05WorldSpaceImagesRoot == null)
            {
                FindSlide05WorldSpaceImages();
            }

            if (wsImageS5Localizer != null)
            {
                wsImageS5Localizer.SetActive(true);
            }
            if (wsImageS5Glideslope != null)
            {
                wsImageS5Glideslope.SetActive(!gsFailed);
            }
            if (wsImageS5GlideslopeOut != null)
            {
                wsImageS5GlideslopeOut.SetActive(gsFailed);
            }
        }

        #region Slide 06 - Precision Approach Categories UI

        public void EnsureSlide06UIExists()
        {
            if (slide06ControlsPanel != null) return;

            Transform parentTransform = null;
            if (slide05ControlsPanel != null)
            {
                parentTransform = slide05ControlsPanel.transform.parent;
            }
            else if (slide04ControlsPanel != null)
            {
                parentTransform = slide04ControlsPanel.transform.parent;
            }
            else if (slide03ControlsPanel != null)
            {
                parentTransform = slide03ControlsPanel.transform.parent;
            }
            else if (slide02ControlsPanel != null)
            {
                parentTransform = slide02ControlsPanel.transform.parent;
            }
            else if (tabContentLab != null)
            {
                var content = tabContentLab.transform.Find("Scroll View/Viewport/Content");
                parentTransform = content != null ? content : tabContentLab.transform;
            }

            if (parentTransform == null) return;

            var existing = parentTransform.Find("Slide06ControlsPanel");
            if (existing != null)
            {
                slide06ControlsPanel = existing.gameObject;
                SetPanelWidthTo300(slide06ControlsPanel);
                return;
            }

            // Create Slide06ControlsPanel
            GameObject panelObj = new GameObject("Slide06ControlsPanel");
            panelObj.transform.SetParent(parentTransform, false);

            RectTransform pRt = panelObj.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(0.5f, 1f);
            pRt.sizeDelta = new Vector2(300f, 320f);

            var le = panelObj.AddComponent<LayoutElement>();
            le.minWidth = 300f;
            le.preferredWidth = 300f;

            var vlg = panelObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = panelObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = labTitleText != null ? labTitleText.font : null;

            // 1. Header label
            GameObject hdrObj = new GameObject("HeaderLabel");
            hdrObj.transform.SetParent(panelObj.transform, false);
            var hdrTmp = hdrObj.AddComponent<TextMeshProUGUI>();
            if (font != null) hdrTmp.font = font;
            hdrTmp.fontSize = 12f;
            hdrTmp.fontStyle = FontStyles.Bold;
            hdrTmp.text = "<color=#00E5FF>PRECISION APPROACH CATEGORIES (ICAO PANS-OPS)</color>";
            hdrTmp.alignment = TextAlignmentOptions.Center;

            // 2. 5 Category Buttons Row
            GameObject btnRowObj = new GameObject("CatButtonsRow6");
            btnRowObj.transform.SetParent(panelObj.transform, false);
            var hlg = btnRowObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            var brRt = btnRowObj.GetComponent<RectTransform>();
            brRt.sizeDelta = new Vector2(0f, 44f);

            string[] catBtnLabels = new string[]
            {
                "CAT I\n<size=8.5>DH: 200 FT</size>",
                "CAT II\n<size=8.5>DH: 100 FT</size>",
                "CAT IIIA\n<size=8.5>DH: 50 FT</size>",
                "CAT IIIB\n<size=8.5>DH: 20 FT</size>",
                "CAT IIIC\n<size=8.5>DH: 0 FT</size>"
            };

            for (int i = 0; i < 5; i++)
            {
                int catIndex = i;
                GameObject bObj = new GameObject($"Btn_Cat_{i}");
                bObj.transform.SetParent(btnRowObj.transform, false);

                catBtnBgs6[i] = bObj.AddComponent<Image>();
                catBtnBgs6[i].color = new Color(0.12f, 0.18f, 0.28f, 1f);

                catButtons6[i] = bObj.AddComponent<Button>();
                catButtons6[i].targetGraphic = catBtnBgs6[i];
                catButtons6[i].onClick.AddListener(() => OnSlide06CategoryClicked(catIndex));

                GameObject bTextObj = new GameObject("Text");
                bTextObj.transform.SetParent(bObj.transform, false);
                var btRt = bTextObj.AddComponent<RectTransform>();
                btRt.anchorMin = Vector2.zero;
                btRt.anchorMax = Vector2.one;
                btRt.offsetMin = Vector2.zero;
                btRt.offsetMax = Vector2.zero;

                catBtnTexts6[i] = bTextObj.AddComponent<TextMeshProUGUI>();
                if (font != null) catBtnTexts6[i].font = font;
                catBtnTexts6[i].fontSize = 10f;
                catBtnTexts6[i].fontStyle = FontStyles.Bold;
                catBtnTexts6[i].alignment = TextAlignmentOptions.Center;
                catBtnTexts6[i].text = catBtnLabels[i];
                catBtnTexts6[i].raycastTarget = false;
            }

            // 3. ICAO Comparison Data Table Container
            slide06TablePanel = new GameObject("Slide06TablePanel");
            slide06TablePanel.transform.SetParent(panelObj.transform, false);
            var tableVlg = slide06TablePanel.AddComponent<VerticalLayoutGroup>();
            tableVlg.spacing = 3f;
            tableVlg.childControlWidth = true;
            tableVlg.childControlHeight = false;
            tableVlg.childForceExpandWidth = true;
            tableVlg.childForceExpandHeight = false;

            // Table Header Row
            GameObject tblHdr = new GameObject("TableHeader");
            tblHdr.transform.SetParent(slide06TablePanel.transform, false);
            var thRt = tblHdr.AddComponent<RectTransform>();
            thRt.sizeDelta = new Vector2(0f, 22f);
            var thBg = tblHdr.AddComponent<Image>();
            thBg.color = new Color(0.12f, 0.16f, 0.24f, 0.95f);

            GameObject thTextObj = new GameObject("Text");
            thTextObj.transform.SetParent(tblHdr.transform, false);
            var thtRt = thTextObj.AddComponent<RectTransform>();
            thtRt.anchorMin = Vector2.zero;
            thtRt.anchorMax = Vector2.one;
            thtRt.offsetMin = new Vector2(8f, 0f);
            thtRt.offsetMax = new Vector2(-8f, 0f);

            var thTmp = thTextObj.AddComponent<TextMeshProUGUI>();
            if (font != null) thTmp.font = font;
            thTmp.fontSize = 9.5f;
            thTmp.fontStyle = FontStyles.Bold;
            thTmp.text = "<color=#94A3B8>CATEGORY        DH (FT / M)        MIN RVR        SYSTEM / GUIDANCE</color>";
            thTmp.alignment = TextAlignmentOptions.MidlineLeft;
            thTmp.raycastTarget = false;

            // 5 Interactive Category Table Rows
            string[] tableRowTemplates = new string[]
            {
                "<b>CAT I</b>        200 FT (60m)      550 m          Manual / FD (ALS / TDZ / RVR 550m)",
                "<b>CAT II</b>       100 FT (30m)      300 m          Autocoupled (>=3 lights + crossbar)",
                "<b>CAT IIIA</b>     50 FT (15m)       200 m          Fail-Passive Autoland (Centerline)",
                "<b>CAT IIIB</b>     20 FT (6m)         75 m          Fail-Operational + Rollout Guidance",
                "<b>CAT IIIC</b>      0 FT (0m)          0 m          Zero-Zero Blind Autoland & Taxi"
            };

            for (int i = 0; i < 5; i++)
            {
                int catIndex = i;
                GameObject rowObj = new GameObject($"CatRow6_{i}");
                rowObj.transform.SetParent(slide06TablePanel.transform, false);
                var rRt = rowObj.AddComponent<RectTransform>();
                rRt.sizeDelta = new Vector2(0f, 28f);

                catRowBgs6[i] = rowObj.AddComponent<Image>();
                catRowBgs6[i].color = new Color(0.08f, 0.12f, 0.18f, 0.85f);

                var rBtn = rowObj.AddComponent<Button>();
                rBtn.targetGraphic = catRowBgs6[i];
                rBtn.onClick.AddListener(() => OnSlide06CategoryClicked(catIndex));

                GameObject rTextObj = new GameObject("Text");
                rTextObj.transform.SetParent(rowObj.transform, false);
                var rtRt = rTextObj.AddComponent<RectTransform>();
                rtRt.anchorMin = Vector2.zero;
                rtRt.anchorMax = Vector2.one;
                rtRt.offsetMin = new Vector2(8f, 0f);
                rtRt.offsetMax = new Vector2(-8f, 0f);

                catRowTexts6[i] = rTextObj.AddComponent<TextMeshProUGUI>();
                if (font != null) catRowTexts6[i].font = font;
                catRowTexts6[i].fontSize = 9.5f;
                catRowTexts6[i].alignment = TextAlignmentOptions.MidlineLeft;
                catRowTexts6[i].text = tableRowTemplates[i];
                catRowTexts6[i].raycastTarget = false;
            }

            // 4. Slide 06 Info Box
            GameObject infoBox = new GameObject("Slide06InfoBox");
            infoBox.transform.SetParent(panelObj.transform, false);
            var infoBg = infoBox.AddComponent<Image>();
            infoBg.color = new Color(0.06f, 0.10f, 0.16f, 0.90f);
            var infoRt = infoBox.GetComponent<RectTransform>();
            infoRt.sizeDelta = new Vector2(0f, 130f);

            var infoPad = infoBox.AddComponent<VerticalLayoutGroup>();
            infoPad.padding = new RectOffset(10, 10, 8, 8);
            infoPad.spacing = 4f;
            infoPad.childControlWidth = true;
            infoPad.childControlHeight = false;

            GameObject infoTxtObj = new GameObject("InfoText");
            infoTxtObj.transform.SetParent(infoBox.transform, false);
            slide06InfoText = infoTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) slide06InfoText.font = font;
            slide06InfoText.fontSize = 10.5f;
            slide06InfoText.alignment = TextAlignmentOptions.TopLeft;

            slide06ControlsPanel = panelObj;
            UpdateSlide06UI(0);
        }

        public void OnSlide06CategoryClicked(int catIndex)
        {
            SelectSlide06Category(catIndex, playVo: true);
        }

        private void SelectSlide06Category(int catIndex, bool playVo)
        {
            var s6 = FindFirstObjectByType<Slide06_PrecisionCategoriesController>();
            if (s6 != null)
            {
                s6.SetCategory(catIndex);
            }
            UpdateSlide06UI(catIndex);
            UpdateFormulaText();

            if (playVo)
            {
                UpdateSlideText(GetSlide06CategoryText(catIndex));
                AudioClip clip = GetSlide06CategoryClip(catIndex);
                if (clip != null)
                {
                    PlayCustomVoiceOver(clip);
                }
            }
        }

        private AudioClip GetSlide06CategoryClip(int catIndex)
        {
            if (catIndex < 0 || catIndex >= 5) return null;
            if (voSlide06Categories == null || voSlide06Categories.Length < 5)
            {
                voSlide06Categories = new AudioClip[5];
            }
            if (voSlide06Categories[catIndex] != null) return voSlide06Categories[catIndex];

            string[] fileNames = { "CAT 1", "CAT 2", "CAT 3 A", "CAT 3 B", "CAT 3 C" };
            string fileName = fileNames[catIndex];
#if UNITY_EDITOR
            voSlide06Categories[catIndex] = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Art/VO_FInal/Ap_Pr_Slide06/{fileName}.mp3");
            if (voSlide06Categories[catIndex] != null) return voSlide06Categories[catIndex];
#endif
            voSlide06Categories[catIndex] = Resources.Load<AudioClip>($"Voice_clips/Ap_Pr_Slide06/{fileName}");
            return voSlide06Categories[catIndex];
        }

        private void UpdateSlide06UI(int activeCatIndex)
        {
            Color[] accentColors = new Color[]
            {
                new Color(0.10f, 0.85f, 0.50f, 1.0f), // CAT I: Emerald
                new Color(0.22f, 0.74f, 0.97f, 1.0f), // CAT II: Cyan
                new Color(0.96f, 0.62f, 0.04f, 1.0f), // CAT IIIA: Amber
                new Color(0.66f, 0.33f, 0.97f, 1.0f), // CAT IIIB: Purple
                new Color(0.94f, 0.27f, 0.27f, 1.0f)  // CAT IIIC: Red
            };

            string[] catNames = new string[] { "CAT I", "CAT II", "CAT IIIA", "CAT IIIB", "CAT IIIC" };

            for (int i = 0; i < 5; i++)
            {
                bool isSelected = (i == activeCatIndex);
                // Update Button Visuals
                if (catBtnHighlights6[i] != null)
                {
                    catBtnHighlights6[i].SetActive(isSelected);
                }

                // Update Table Row Highlights
                if (catTableHighlights6[i] != null)
                {
                    catTableHighlights6[i].SetActive(isSelected);
                }

                // Update World Space Images (if present)
                if (wsImageS6Cats[i] != null)
                {
                    wsImageS6Cats[i].SetActive(isSelected);
                }

                // Update Inspector-assigned Category Display Images
                if (slide06CategoryImages != null && i < slide06CategoryImages.Length && slide06CategoryImages[i] != null)
                {
                    slide06CategoryImages[i].SetActive(isSelected);
                }
                if (slide06CategoryUIImages != null && i < slide06CategoryUIImages.Length && slide06CategoryUIImages[i] != null)
                {
                    slide06CategoryUIImages[i].gameObject.SetActive(isSelected);
                }
            }

            if (slide06TargetCategoryImage != null && slide06CategorySprites != null && activeCatIndex < slide06CategorySprites.Length)
            {
                if (slide06CategorySprites[activeCatIndex] != null)
                {
                    slide06TargetCategoryImage.sprite = slide06CategorySprites[activeCatIndex];
                    slide06TargetCategoryImage.gameObject.SetActive(true);
                }
            }

            // Update Info Box
            var s6 = FindFirstObjectByType<Slide06_PrecisionCategoriesController>();
            if (s6 != null)
            {
                s6.UpdateCategoryImages(activeCatIndex);
            }
            var config = s6 != null ? s6.GetCategoryConfig(activeCatIndex) : null;

            if (slide06InfoText != null)
            {
                string catName = config != null ? config.name : catNames[Mathf.Clamp(activeCatIndex, 0, 4)];
                float dhFt = config != null ? config.decisionHeightFeet : 200f;
                float rvrM = config != null ? config.rvrMeters : 550f;
                string visRef = config != null ? config.visualReferencesRequired : "ALS, threshold, or TDZ.";
                string pilotAct = config != null ? config.pilotActionDescription : "Confirm visual contact or Go-Around.";

                string colHex = ColorUtility.ToHtmlStringRGB((activeCatIndex < accentColors.Length) ? accentColors[activeCatIndex] : Color.cyan);

                slide06InfoText.text = $"<b>CATEGORY:</b> <color=#{colHex}>{catName}</color> | <b>DH:</b> {dhFt:F0} FT | <b>MIN RVR:</b> {rvrM:F0}m\n" +
                                       $"<b>REQUIRED VISUAL REFERENCES:</b> <color=#94A3B8>{visRef}</color>\n" +
                                       $"<b>PILOT ACTION AT DH:</b> <color=#E2E8F0>{pilotAct}</color>\n" +
                                       $"<color=#00E5FF>💡 COCKPIT VIEW:</color> <size=9.5>Observe runway lights through fog down centerline at DH.</size>\n" +
                                       $"<color=#E879F9>💡 SIDE VIEW:</color> <size=9.5>Mouse scroll or touch pinch to zoom in/out through the fog!</size>";
            }
        }

        #endregion



        #region Slide 07 - VOR & Circling Approaches VM(C) UI

        public void EnsureSlide07UIExists()
        {
            if (slide07ControlsPanel != null) return;

            Transform parentTransform = null;
            if (slide06ControlsPanel != null)
            {
                parentTransform = slide06ControlsPanel.transform.parent;
            }
            else if (slide05ControlsPanel != null)
            {
                parentTransform = slide05ControlsPanel.transform.parent;
            }
            else if (tabContentLab != null)
            {
                var content = tabContentLab.transform.Find("Scroll View/Viewport/Content");
                parentTransform = content != null ? content : tabContentLab.transform;
            }

            if (parentTransform == null) return;

            var existing = parentTransform.Find("Slide07ControlsPanel");
            if (existing != null)
            {
                slide07ControlsPanel = existing.gameObject;
                SetPanelWidthTo300(slide07ControlsPanel);
                return;
            }

            GameObject panelObj = new GameObject("Slide07ControlsPanel");
            panelObj.transform.SetParent(parentTransform, false);

            RectTransform pRt = panelObj.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(0.5f, 1f);
            pRt.sizeDelta = new Vector2(300f, 260f);

            var le = panelObj.AddComponent<LayoutElement>();
            le.minWidth = 300f;
            le.preferredWidth = 300f;

            var vlg = panelObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = panelObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = labTitleText != null ? labTitleText.font : null;

            // 1. Header Label
            GameObject hdrObj = new GameObject("HeaderLabel7");
            hdrObj.transform.SetParent(panelObj.transform, false);
            var hdrTmp = hdrObj.AddComponent<TextMeshProUGUI>();
            if (font != null) hdrTmp.font = font;
            hdrTmp.fontSize = 12f;
            hdrTmp.fontStyle = FontStyles.Bold;
            hdrTmp.text = "<color=#00E5FF>SECTION 8.9 VOR DIRECT VS CIRCLING APPROACH VM(C)</color>";
            hdrTmp.alignment = TextAlignmentOptions.Center;

            // 2. Mode 1 & Mode 2 Button Row
            GameObject btnRowObj = new GameObject("ModeRow7");
            btnRowObj.transform.SetParent(panelObj.transform, false);
            var hlg = btnRowObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            var brRt = btnRowObj.GetComponent<RectTransform>();
            brRt.sizeDelta = new Vector2(0f, 48f);

            // Button: Direct VOR RWY 09
            GameObject b1Obj = new GameObject("Btn_DirectVor09");
            b1Obj.transform.SetParent(btnRowObj.transform, false);
            imgS7DirectVorBg = b1Obj.AddComponent<Image>();
            imgS7DirectVorBg.color = new Color(0.12f, 0.18f, 0.28f, 1f);
            btnS7DirectVor = b1Obj.AddComponent<Button>();
            btnS7DirectVor.targetGraphic = imgS7DirectVorBg;
            btnS7DirectVor.onClick.AddListener(OnSlide07DirectVorClicked);

            GameObject b1TxtObj = new GameObject("Text");
            b1TxtObj.transform.SetParent(b1Obj.transform, false);
            var b1Rt = b1TxtObj.AddComponent<RectTransform>();
            b1Rt.anchorMin = Vector2.zero;
            b1Rt.anchorMax = Vector2.one;
            b1Rt.offsetMin = Vector2.zero;
            b1Rt.offsetMax = Vector2.zero;
            txtS7DirectVor = b1TxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS7DirectVor.font = font;
            txtS7DirectVor.fontSize = 10f;
            txtS7DirectVor.fontStyle = FontStyles.Bold;
            txtS7DirectVor.alignment = TextAlignmentOptions.Center;
            txtS7DirectVor.text = "Direct VOR RWY 25R\n<size=8.5><color=#FF6666>⚠️ 22 kt Tailwind</color></size>";

            // Button: Circle South to RWY 27
            GameObject b2Obj = new GameObject("Btn_CircleSouth27");
            b2Obj.transform.SetParent(btnRowObj.transform, false);
            imgS7CircleSouthBg = b2Obj.AddComponent<Image>();
            imgS7CircleSouthBg.color = new Color(0.06f, 0.45f, 0.25f, 1f);
            btnS7CircleSouth = b2Obj.AddComponent<Button>();
            btnS7CircleSouth.targetGraphic = imgS7CircleSouthBg;
            btnS7CircleSouth.onClick.AddListener(OnSlide07CircleSouthClicked);

            GameObject b2TxtObj = new GameObject("Text");
            b2TxtObj.transform.SetParent(b2Obj.transform, false);
            var b2Rt = b2TxtObj.AddComponent<RectTransform>();
            b2Rt.anchorMin = Vector2.zero;
            b2Rt.anchorMax = Vector2.one;
            b2Rt.offsetMin = Vector2.zero;
            b2Rt.offsetMax = Vector2.zero;
            txtS7CircleSouth = b2TxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS7CircleSouth.font = font;
            txtS7CircleSouth.fontSize = 10f;
            txtS7CircleSouth.fontStyle = FontStyles.Bold;
            txtS7CircleSouth.alignment = TextAlignmentOptions.Center;
            txtS7CircleSouth.text = "Circle South to RWY 07L\n<size=8.5><color=#00FF88>✓ 22 kt Headwind</color></size>";

            // 3. Mode 3: Lost Visual Action Button (Full Width)
            GameObject b3Obj = new GameObject("Btn_LostVisual");
            b3Obj.transform.SetParent(panelObj.transform, false);
            var b3Rt = b3Obj.AddComponent<RectTransform>();
            b3Rt.sizeDelta = new Vector2(0f, 48f);
            imgS7LostVisualBg = b3Obj.AddComponent<Image>();
            imgS7LostVisualBg.color = new Color(0.12f, 0.18f, 0.28f, 1f);
            btnS7LostVisual = b3Obj.AddComponent<Button>();
            btnS7LostVisual.targetGraphic = imgS7LostVisualBg;
            btnS7LostVisual.onClick.AddListener(OnSlide07LostVisualClicked);

            GameObject b3TxtObj = new GameObject("Text");
            b3TxtObj.transform.SetParent(b3Obj.transform, false);
            var b3tRt = b3TxtObj.AddComponent<RectTransform>();
            b3tRt.anchorMin = Vector2.zero;
            b3tRt.anchorMax = Vector2.one;
            b3tRt.offsetMin = Vector2.zero;
            b3tRt.offsetMax = Vector2.zero;
            txtS7LostVisual = b3TxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS7LostVisual.font = font;
            txtS7LostVisual.fontSize = 10.5f;
            txtS7LostVisual.fontStyle = FontStyles.Bold;
            txtS7LostVisual.alignment = TextAlignmentOptions.Center;
            txtS7LostVisual.text = "🚨 Simulate Lost Visual Contact\n<size=8.5><color=#FFD700>Go-Around with Climbing Left Turn</color></size>";

            // 3b. 3 Side Camera Views Selector Row
            GameObject sideRowObj = new GameObject("SideCamRow7");
            slide07SideCamRow = sideRowObj;
            sideRowObj.transform.SetParent(panelObj.transform, false);
            var sideHlg = sideRowObj.AddComponent<HorizontalLayoutGroup>();
            sideHlg.spacing = 4f;
            sideHlg.childControlWidth = true;
            sideHlg.childControlHeight = true;
            sideHlg.childForceExpandWidth = true;
            sideHlg.childForceExpandHeight = true;
            var scRt = sideRowObj.GetComponent<RectTransform>();
            scRt.sizeDelta = new Vector2(0f, 32f);

            btnS7SideAuto = CreateSideCamButton(sideRowObj.transform, "Btn_SideAuto", "🔄 Auto Side", 0, font);
            btnS7Side1 = CreateSideCamButton(sideRowObj.transform, "Btn_Side1", "1️⃣ Break-Off", 1, font);
            btnS7Side2 = CreateSideCamButton(sideRowObj.transform, "Btn_Side2", "2️⃣ Downwind", 2, font);
            btnS7Side3 = CreateSideCamButton(sideRowObj.transform, "Btn_Side3", "3️⃣ Final Land", 3, font);
            btnS7Side4 = CreateSideCamButton(sideRowObj.transform, "Btn_Side4", "4️⃣ Fly-Away", 4, font);

            // 4. Slide 07 Status & Guidance Text Box
            GameObject statusObj = new GameObject("Slide07StatusBox");
            statusObj.transform.SetParent(panelObj.transform, false);
            var sRt = statusObj.AddComponent<RectTransform>();
            sRt.sizeDelta = new Vector2(0f, 110f);
            var sBg = statusObj.AddComponent<Image>();
            sBg.color = new Color(0.06f, 0.10f, 0.16f, 0.95f);

            GameObject stTextObj = new GameObject("Text");
            stTextObj.transform.SetParent(statusObj.transform, false);
            var sttRt = stTextObj.AddComponent<RectTransform>();
            sttRt.anchorMin = Vector2.zero;
            sttRt.anchorMax = Vector2.one;
            sttRt.offsetMin = new Vector2(8f, 6f);
            sttRt.offsetMax = new Vector2(-8f, -6f);

            slide07StatusText = stTextObj.AddComponent<TextMeshProUGUI>();
            if (font != null) slide07StatusText.font = font;
            slide07StatusText.fontSize = 9.5f;
            slide07StatusText.alignment = TextAlignmentOptions.TopLeft;

            slide07ControlsPanel = panelObj;
        }

        public void OnSlide07DirectVorClicked()
        {
            var s7 = FindFirstObjectByType<Slide07_CirclingApproachesController>();
            if (s7 != null) s7.SetFlightMode(Slide07FlightMode.DirectVor09);
            UpdateSlide07UI(Slide07FlightMode.DirectVor09);
            UpdateFormulaText();
            if (collapsedBySlide07LostVisual)
            {
                collapsedBySlide07LostVisual = false;
                SetInteractiveDrawerOpen(true, true);
            }

            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null)
            {
                camCtrl.UpdateCockpitCameraFarClip();
                if (camCtrl.CurrentView == ATPLCameraView.SideProfile)
                {
                    camCtrl.SetCameraView(ATPLCameraView.SideProfile, false);
                }
            }
        }

        public void OnSlide07CircleSouthClicked()
        {
            var s7 = FindFirstObjectByType<Slide07_CirclingApproachesController>();
            if (s7 != null) s7.SetFlightMode(Slide07FlightMode.CircleSouth27);
            UpdateSlide07UI(Slide07FlightMode.CircleSouth27);
            UpdateFormulaText();
            if (collapsedBySlide07LostVisual)
            {
                collapsedBySlide07LostVisual = false;
                SetInteractiveDrawerOpen(true, true);
            }

            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null) camCtrl.UpdateCockpitCameraFarClip();
        }

        public void OnSlide07LostVisualClicked()
        {
            var s7 = FindFirstObjectByType<Slide07_CirclingApproachesController>();
            if (s7 != null) s7.SetFlightMode(Slide07FlightMode.LostVisualGoAround);
            UpdateSlide07UI(Slide07FlightMode.LostVisualGoAround);
            UpdateFormulaText();

            // Collapse the Slide 07 right panel upward (dropup) so Lost Visual view stays clear
            collapsedBySlide07LostVisual = true;
            SetInteractiveDrawerOpen(false, true);

            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null) camCtrl.UpdateCockpitCameraFarClip();
        }

        public void UpdateSlide07UI(Slide07FlightMode mode)
        {
            EnsureSlide07UIExists();

            // Toggle Multi-Phase Side Camera row: Only visible for Mode 2 & 3 circuit
            // Mode 1 has only 1 dedicated side view matching Slide 01!
            if (slide07SideCamRow != null)
            {
                slide07SideCamRow.SetActive(mode != Slide07FlightMode.DirectVor09);
            }

            // Button 1: Direct VOR 09
            bool isDirect = (mode == Slide07FlightMode.DirectVor09);
            if (btnS7DirectVorHighlight != null) btnS7DirectVorHighlight.SetActive(isDirect);

            // Button 2: Circle South 27
            bool isCircle = (mode == Slide07FlightMode.CircleSouth27);
            if (btnS7CircleSouthHighlight != null) btnS7CircleSouthHighlight.SetActive(isCircle);

            // Button 3: Lost Visual
            bool isLost = (mode == Slide07FlightMode.LostVisualGoAround);
            if (btnS7LostVisualHighlight != null) btnS7LostVisualHighlight.SetActive(isLost);

            if (slide07StatusText != null)
            {
                switch (mode)
                {
                    case Slide07FlightMode.DirectVor09:
                        slide07StatusText.text =
                            "<b>STATUS:</b> <color=#38BDF8>STRAIGHT-IN VOR APPROACH TO RWY 25R</color>\n" +
                            "• Inbound on VOR radial step-down fixes.\n" +
                            "• <color=#FF4444>⚠️ CRITICAL TAILWIND HAZARD:</color> 22 kt tailwind on RWY 25R exceeds typical airliner structural limit (10–15 kt)!\n" +
                            "• <b>PILOT ACTION:</b> Break off at Circling MDA/H and circle to land into wind on RWY 07L.";
                        break;

                    case Slide07FlightMode.CircleSouth27:
                        slide07StatusText.text =
                            "<b>STATUS:</b> <color=#10B981>SOUTHERN VISUAL CIRCLING TO RWY 07L — VM(C)</color>\n" +
                            "• Descends to Circling MDA/H, breaks off right South of the airfield.\n" +
                            "• Flies southern downwind leg at level MDA/H, keeping runway threshold in continuous sight.\n" +
                            "• <color=#00FF88>✓ HEADWIND ADVANTAGE:</color> Touchdown on RWY 07L directly into 22 kt headwind!\n" +
                            "• <b>NORTH SECTOR:</b> High terrain ridge marked prohibited in red.";
                        break;

                    case Slide07FlightMode.LostVisualGoAround:
                        slide07StatusText.text =
                            "<b>STATUS:</b> <color=#F59E0B>🚨 LOST VISUAL ON DOWNWIND — CLIMBING LEFT TURN</color>\n" +
                            "• Flies the circling circuit for Runway 07L.\n" +
                            "• Visual contact is lost on the downwind leg.\n" +
                            "• <color=#FFD700>PILOT ACTION:</color> TOGA thrust, pitch up and turn LEFT toward the runway!\n" +
                            "• Climbs away on the missed approach to the missed approach altitude.";
                        break;
                }
            }

            var s7Ctrl = FindFirstObjectByType<Slide07_CirclingApproachesController>();
            if (s7Ctrl != null)
            {
                HighlightSideCamButtons((int)s7Ctrl.ActiveSideViewMode);
            }
        }

        private Button CreateSideCamButton(Transform parent, string name, string label, int modeIdx, TMP_FontAsset font)
        {
            GameObject bObj = new GameObject(name);
            bObj.transform.SetParent(parent, false);
            var img = bObj.AddComponent<Image>();
            img.color = (modeIdx == 0) ? new Color(0f, 0.55f, 0.75f, 1f) : new Color(0.12f, 0.18f, 0.28f, 1f);
            var btn = bObj.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => OnSlide07SideCamModeClicked(modeIdx));

            GameObject tObj = new GameObject("Text");
            tObj.transform.SetParent(bObj.transform, false);
            var tRt = tObj.AddComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            var txt = tObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txt.font = font;
            txt.fontSize = 8.5f;
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = TextAlignmentOptions.Center;
            txt.text = label;
            return btn;
        }

        public void OnSlide07SideCamModeClicked(int modeIndex)
        {
            var s7 = FindFirstObjectByType<Slide07_CirclingApproachesController>();
            if (s7 != null)
            {
                s7.SetSideViewMode((Slide07SideViewMode)modeIndex);
            }
            HighlightSideCamButtons(modeIndex);
        }

        private void HighlightSideCamButtons(int activeIndex)
        {
            Color activeColor = new Color(0f, 0.55f, 0.75f, 1f);
            Color dimColor = new Color(0.12f, 0.18f, 0.28f, 1f);

            SetBtnColor(btnS7SideAuto, activeIndex == 0 ? activeColor : dimColor);
            SetBtnColor(btnS7Side1, activeIndex == 1 ? activeColor : dimColor);
            SetBtnColor(btnS7Side2, activeIndex == 2 ? activeColor : dimColor);
            SetBtnColor(btnS7Side3, activeIndex == 3 ? activeColor : dimColor);
            SetBtnColor(btnS7Side4, activeIndex == 4 ? activeColor : dimColor);
        }

        #endregion



        #region Slide 08 - Approach Ban (1,000 ft Gate) UI

        public void EnsureSlide08UIExists()
        {
            if (slide08ControlsPanel != null) return;

            Transform parentTransform = null;
            if (slide07ControlsPanel != null)
            {
                parentTransform = slide07ControlsPanel.transform.parent;
            }
            else if (slide06ControlsPanel != null)
            {
                parentTransform = slide06ControlsPanel.transform.parent;
            }
            else if (slide05ControlsPanel != null)
            {
                parentTransform = slide05ControlsPanel.transform.parent;
            }
            else if (tabContentLab != null)
            {
                var content = tabContentLab.transform.Find("Scroll View/Viewport/Content");
                parentTransform = content != null ? content : tabContentLab.transform;
            }

            if (parentTransform == null) return;

            var existing = parentTransform.Find("Slide08ControlsPanel");
            if (existing != null)
            {
                slide08ControlsPanel = existing.gameObject;
                SetPanelWidthTo300(slide08ControlsPanel);
                return;
            }

            GameObject panelObj = new GameObject("Slide08ControlsPanel");
            panelObj.transform.SetParent(parentTransform, false);

            RectTransform pRt = panelObj.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(0.5f, 1f);
            pRt.sizeDelta = new Vector2(300f, 260f);

            var le = panelObj.AddComponent<LayoutElement>();
            le.minWidth = 300f;
            le.preferredWidth = 300f;

            var vlg = panelObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = panelObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = labTitleText != null ? labTitleText.font : null;

            // 1. Header Label
            GameObject hdrObj = new GameObject("HeaderLabel8");
            hdrObj.transform.SetParent(panelObj.transform, false);
            var hdrTmp = hdrObj.AddComponent<TextMeshProUGUI>();
            if (font != null) hdrTmp.font = font;
            hdrTmp.fontSize = 12f;
            hdrTmp.fontStyle = FontStyles.Bold;
            hdrTmp.text = "<color=#00E5FF>SECTION 8.12 APPROACH BAN (1,000 FT GATE) SIMULATOR</color>";
            hdrTmp.alignment = TextAlignmentOptions.Center;

            // 2. Slider 1: Aircraft Height (AAL)
            if (sliderGroup1 != null)
            {
                GameObject altGroup = Instantiate(sliderGroup1, panelObj.transform);
                altGroup.name = "SliderGroup_S8_Alt";
                altGroup.SetActive(true);

                TextMeshProUGUI[] tmps = altGroup.GetComponentsInChildren<TextMeshProUGUI>();
                if (tmps.Length > 0) tmps[0].text = "AIRCRAFT HEIGHT (AAL)";
                if (tmps.Length > 1)
                {
                    txtS8AircraftAltVal = tmps[1];
                    txtS8AircraftAltVal.text = "1000 ft (Locked until Gate)";
                }

                sliderS8AircraftAlt = altGroup.GetComponentInChildren<Slider>();
                if (sliderS8AircraftAlt != null)
                {
                    sliderS8AircraftAlt.minValue = 300f;
                    sliderS8AircraftAlt.maxValue = 1000f;
                    sliderS8AircraftAlt.wholeNumbers = true;
                    sliderS8AircraftAlt.value = 1000f;
                    sliderS8AircraftAlt.onValueChanged.RemoveAllListeners();
                    sliderS8AircraftAlt.onValueChanged.AddListener(OnSlide08AltChanged);
                }
            }

            // 3. Slider 2: Reported RVR
            if (sliderGroup1 != null)
            {
                GameObject rvrGroup = Instantiate(sliderGroup1, panelObj.transform);
                rvrGroup.name = "SliderGroup_S8_RVR";
                rvrGroup.SetActive(true);

                TextMeshProUGUI[] tmpsRvr = rvrGroup.GetComponentsInChildren<TextMeshProUGUI>();
                if (tmpsRvr.Length > 0) tmpsRvr[0].text = "ATC REPORTED RVR (REQ MINIMA: 550 m)";
                if (tmpsRvr.Length > 1)
                {
                    txtS8ReportedRVRVal = tmpsRvr[1];
                    txtS8ReportedRVRVal.text = "550 m (Locked until Gate)";
                }

                sliderS8ReportedRVR = rvrGroup.GetComponentInChildren<Slider>();
                if (sliderS8ReportedRVR != null)
                {
                    sliderS8ReportedRVR.minValue = 200f;
                    sliderS8ReportedRVR.maxValue = 800f;
                    sliderS8ReportedRVR.wholeNumbers = true;
                    sliderS8ReportedRVR.value = 550f;
                    sliderS8ReportedRVR.onValueChanged.RemoveAllListeners();
                    sliderS8ReportedRVR.onValueChanged.AddListener(OnSlide08RVRChanged);
                }
            }

            // 4. Status Verdict Callout Box
            GameObject statusCard = new GameObject("S8_StatusBadge");
            statusCard.transform.SetParent(panelObj.transform, false);
            var scRt = statusCard.AddComponent<RectTransform>();
            scRt.sizeDelta = new Vector2(0f, 62f);

            imgS8StatusBadge = statusCard.AddComponent<Image>();
            imgS8StatusBadge.color = new Color(0.48f, 0.12f, 0.12f, 1f);

            GameObject statusTxtObj = new GameObject("StatusText");
            statusTxtObj.transform.SetParent(statusCard.transform, false);
            var stRt = statusTxtObj.AddComponent<RectTransform>();
            stRt.anchorMin = Vector2.zero;
            stRt.anchorMax = Vector2.one;
            stRt.offsetMin = new Vector2(10f, 4f);
            stRt.offsetMax = new Vector2(-10f, -4f);

            txtS8StatusBadge = statusTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS8StatusBadge.font = font;
            txtS8StatusBadge.fontSize = 10f;
            txtS8StatusBadge.alignment = TextAlignmentOptions.Center;

            slide08ControlsPanel = panelObj;
            EnsureSlide08PlayOutButton(panelObj.transform);

            var s8 = FindFirstObjectByType<Slide08_ApproachBanController>();
            SubscribeToSlide08(s8);
            float initialAlt = s8 != null ? s8.AircraftAltAAL : 1000f;
            float initialRVR = s8 != null ? s8.ReportedRVR : 550f;
            if (sliderS8AircraftAlt != null) sliderS8AircraftAlt.SetValueWithoutNotify(initialAlt);
            if (sliderS8ReportedRVR != null) sliderS8ReportedRVR.SetValueWithoutNotify(initialRVR);
            SyncSlide08LockAndButtonState(s8);
            UpdateSlide08UI(initialAlt, initialRVR);
        }

        private void SubscribeToSlide08(Slide08_ApproachBanController s8)
        {
            if (subscribedSlide08 == s8) return;
            if (subscribedSlide08 != null)
            {
                subscribedSlide08.OnGatePhaseOrValuesChanged -= OnSlide08ControllerStateChanged;
            }
            subscribedSlide08 = s8;
            if (subscribedSlide08 != null)
            {
                subscribedSlide08.OnGatePhaseOrValuesChanged += OnSlide08ControllerStateChanged;
            }
        }

        private void OnSlide08ControllerStateChanged()
        {
            if (activeSceneData == null || activeSceneData.id != 8) return;
            var s8 = FindFirstObjectByType<Slide08_ApproachBanController>();
            if (s8 == null) return;

            if (sliderS8AircraftAlt != null) sliderS8AircraftAlt.SetValueWithoutNotify(s8.AircraftAltAAL);
            if (sliderS8ReportedRVR != null) sliderS8ReportedRVR.SetValueWithoutNotify(s8.ReportedRVR);
            SyncSlide08LockAndButtonState(s8);
            UpdateSlide08UI(s8.AircraftAltAAL, s8.ReportedRVR);
            UpdateFormulaText();
        }

        private void EnsureSlide08PlayOutButton(Transform panelParent)
        {
            if (panelParent == null) return;

            Transform existing = panelParent.Find("Btn_S8_PlayOut");
            if (existing != null)
            {
                btnS8PlayOut = existing.GetComponent<Button>();
                imgS8PlayOutBg = existing.GetComponent<Image>();
                txtS8PlayOut = existing.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            if (btnS8PlayOut == null)
            {
                foreach (var b in panelParent.GetComponentsInChildren<Button>(true))
                {
                    string n = b.gameObject.name.ToLower();
                    if (n.Contains("playout") || n.Contains("play_out") || n.Contains("play out"))
                    {
                        btnS8PlayOut = b;
                        imgS8PlayOutBg = b.GetComponent<Image>();
                        txtS8PlayOut = b.GetComponentInChildren<TextMeshProUGUI>(true);
                        break;
                    }
                }
            }

            if (btnS8PlayOut == null)
            {
                GameObject btnObj = new GameObject("Btn_S8_PlayOut");
                btnObj.transform.SetParent(panelParent, false);

                RectTransform rt = btnObj.AddComponent<RectTransform>();
                bool hasLayoutGroup = panelParent.GetComponent<VerticalLayoutGroup>() != null ||
                                      panelParent.GetComponent<HorizontalLayoutGroup>() != null;
                if (hasLayoutGroup)
                {
                    rt.sizeDelta = new Vector2(0f, 40f);
                    var le = btnObj.AddComponent<LayoutElement>();
                    le.minHeight = 40f;
                    le.preferredHeight = 40f;
                }
                else
                {
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = new Vector2(0f, -150f);
                    rt.sizeDelta = new Vector2(358f, 38f);
                }

                imgS8PlayOutBg = btnObj.AddComponent<Image>();
                imgS8PlayOutBg.color = new Color(0.18f, 0.24f, 0.34f, 1f);
                btnS8PlayOut = btnObj.AddComponent<Button>();
                btnS8PlayOut.targetGraphic = imgS8PlayOutBg;

                GameObject txtObj = new GameObject("Text");
                txtObj.transform.SetParent(btnObj.transform, false);
                RectTransform tRt = txtObj.AddComponent<RectTransform>();
                tRt.anchorMin = Vector2.zero;
                tRt.anchorMax = Vector2.one;
                tRt.offsetMin = Vector2.zero;
                tRt.offsetMax = Vector2.zero;

                txtS8PlayOut = txtObj.AddComponent<TextMeshProUGUI>();
                if (labTitleText != null && labTitleText.font != null) txtS8PlayOut.font = labTitleText.font;
                txtS8PlayOut.fontSize = 12f;
                txtS8PlayOut.fontStyle = FontStyles.Bold;
                txtS8PlayOut.alignment = TextAlignmentOptions.Center;
                txtS8PlayOut.color = Color.white;
                txtS8PlayOut.text = "PLAY OUT";
            }

            btnS8PlayOut.onClick.RemoveAllListeners();
            btnS8PlayOut.onClick.AddListener(OnSlide08PlayOutClicked);
        }

        private void SyncSlide08LockAndButtonState(Slide08_ApproachBanController s8)
        {
            Slide08GatePhase phase = s8 != null ? s8.GatePhase : Slide08GatePhase.PausedAtGate;
            bool altUnlocked = s8 != null ? s8.IsAltSliderUnlocked : true;
            bool rvrUnlocked = s8 != null ? s8.IsRvrSliderUnlocked : true;
            bool canPlayOut = s8 != null ? s8.CanPlayOut : true;
            ShowSlide08RunwayChoice(phase == Slide08GatePhase.PausedAtDaDhGate);

            if (sliderS8AircraftAlt != null)
            {
                sliderS8AircraftAlt.minValue = (phase == Slide08GatePhase.PausedAtDaDhGate) ? 200f : 300f;
                if (s8 != null) sliderS8AircraftAlt.SetValueWithoutNotify(s8.AircraftAltAAL);
                sliderS8AircraftAlt.interactable = altUnlocked;
            }
            if (sliderS8ReportedRVR != null) sliderS8ReportedRVR.interactable = rvrUnlocked;

            if (btnS8PlayOut != null)
            {
                btnS8PlayOut.interactable = canPlayOut;
                if (txtS8PlayOut != null)
                {
                    txtS8PlayOut.text = phase switch
                    {
                        Slide08GatePhase.ApproachingGate => "APPROACHING 1,000 FT GATE...",
                        Slide08GatePhase.PausedAtGate => "▶ PLAY OUT FROM 1,000 FT GATE",
                        Slide08GatePhase.ApproachingDaDhGate => "DESCENDING TO DA/DH GATE...",
                        Slide08GatePhase.PausedAtDaDhGate => "▶ PLAY OUT FROM DA/DH GATE",
                        Slide08GatePhase.PlayingScenario => "PLAYING OUT SCENARIO...",
                        _ => "▶ PLAY OUT SCENARIO"
                    };
                }
            }
        }

        private GameObject btnS8SeenYes;
        private GameObject btnS8SeenNo;

        private void ShowSlide08RunwayChoice(bool show)
        {
            if (btnS8PlayOut == null) return;
            if (show)
            {
                if (btnS8SeenYes == null) btnS8SeenYes = CreateSlide08ChoiceButton("S8_SeenYes", "YES, VISUAL REFERENCE\nLAND", 0f, 0.49f, new Color(0.05f, 0.45f, 0.25f, 1f), true);
                if (btnS8SeenNo == null) btnS8SeenNo = CreateSlide08ChoiceButton("S8_SeenNo", "NO VISUAL REFERENCE\nGO AROUND", 0.51f, 1f, new Color(0.55f, 0.14f, 0.14f, 1f), false);
            }
            if (btnS8SeenYes != null) btnS8SeenYes.SetActive(show);
            if (btnS8SeenNo != null) btnS8SeenNo.SetActive(show);
            if (txtS8PlayOut != null) txtS8PlayOut.enabled = !show;
        }

        private GameObject CreateSlide08ChoiceButton(string name, string label, float xMin, float xMax, Color color, bool inSight)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(btnS8PlayOut.transform, false);
            var rt = (RectTransform)obj.transform;
            rt.anchorMin = new Vector2(xMin, 0f);
            rt.anchorMax = new Vector2(xMax, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = obj.AddComponent<Image>();
            img.color = color;
            var btn = obj.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                var s8 = FindFirstObjectByType<Slide08_ApproachBanController>();
                if (s8 != null) s8.AnswerRunwayInSight(inSight);
            });

            var txtObj = new GameObject("Text", typeof(RectTransform));
            txtObj.transform.SetParent(obj.transform, false);
            var tRt = (RectTransform)txtObj.transform;
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            var tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (txtS8PlayOut != null) tmp.font = txtS8PlayOut.font;
            tmp.fontSize = 10f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            tmp.text = label;
            return obj;
        }

        public void OnSlide08PlayOutClicked()
        {
            var s8 = FindFirstObjectByType<Slide08_ApproachBanController>();
            if (s8 != null && s8.CanPlayOut)
            {
                s8.PlayOutScenario();
            }
        }

        public void OnSlide08AltChanged(float val)
        {
            var s8 = FindFirstObjectByType<Slide08_ApproachBanController>();
            if (s8 != null)
            {
                if (!s8.IsAltSliderUnlocked)
                {
                    if (sliderS8AircraftAlt != null) sliderS8AircraftAlt.SetValueWithoutNotify(s8.AircraftAltAAL);
                    return;
                }
                s8.AircraftAltAAL = val;
                val = s8.AircraftAltAAL;
            }
            float rvr = sliderS8ReportedRVR != null ? sliderS8ReportedRVR.value : (s8 != null ? s8.ReportedRVR : 550f);
            UpdateSlide08UI(val, rvr);
            UpdateFormulaText();
        }

        public void OnSlide08RVRChanged(float val)
        {
            var s8 = FindFirstObjectByType<Slide08_ApproachBanController>();
            if (s8 != null)
            {
                if (!s8.IsRvrSliderUnlocked)
                {
                    if (sliderS8ReportedRVR != null) sliderS8ReportedRVR.SetValueWithoutNotify(s8.ReportedRVR);
                    return;
                }
                s8.ReportedRVR = val;
                val = s8.ReportedRVR;
            }
            float alt = sliderS8AircraftAlt != null ? sliderS8AircraftAlt.value : (s8 != null ? s8.AircraftAltAAL : 1000f);
            UpdateSlide08UI(alt, val);
            UpdateFormulaText();
        }

        public void UpdateSlide08UI(float alt, float rvr)
        {
            var s8 = FindFirstObjectByType<Slide08_ApproachBanController>();
            Slide08GatePhase phase = s8 != null ? s8.GatePhase : Slide08GatePhase.PausedAtGate;
            bool isAbove1000 = alt >= 1000f;
            bool isRvrLegal = rvr >= 550f;
            bool isDaDhPhase = (phase == Slide08GatePhase.ApproachingDaDhGate || phase == Slide08GatePhase.PausedAtDaDhGate);
            bool willLand = s8 != null ? s8.WillLand : (!isAbove1000 || isRvrLegal);

            if (txtS8AircraftAltVal != null)
            {
                string altSuffix = phase switch
                {
                    Slide08GatePhase.ApproachingGate => "Locked until 1,000 ft Gate",
                    Slide08GatePhase.ApproachingDaDhGate => "Descending to DA/DH",
                    Slide08GatePhase.PausedAtDaDhGate => "Locked at DA/DH (200 ft)",
                    _ => isAbove1000 ? "Above 1,000 ft Gate" : "Below 1,000 ft Gate"
                };
                txtS8AircraftAltVal.text = $"{alt:F0} ft ({altSuffix})";
            }

            if (txtS8ReportedRVRVal != null)
            {
                string rvrSuffix = (phase == Slide08GatePhase.ApproachingGate || phase == Slide08GatePhase.ApproachingDaDhGate)
                    ? "Locked in transit"
                    : (isRvrLegal ? "Legal ≥ 550 m" : "Below Minima");
                txtS8ReportedRVRVal.text = $"{rvr:F0} m ({rvrSuffix})";
            }

            if (txtS8StatusBadge != null)
            {
                if (phase == Slide08GatePhase.ApproachingGate)
                {
                    txtS8StatusBadge.text = "<b>APPROACHING 1,000 FT BAN GATE</b>\n" +
                                            "<size=8.5>Sliders locked at 1,000 ft & 550 m until aircraft pauses just before Gate 1.</size>";
                }
                else if (phase == Slide08GatePhase.ApproachingDaDhGate)
                {
                    txtS8StatusBadge.text = "<b>DESCENDING TO 200 FT DA/DH GATE</b>\n" +
                                            "<size=8.5>Passed 1,000 ft Gate. Pausing near tower for DA/DH minima check.</size>";
                }
                else if (phase == Slide08GatePhase.PausedAtDaDhGate)
                {
                    txtS8StatusBadge.text = "<b>DA/DH — DO YOU HAVE VISUAL REFERENCE?</b>\n" +
                                            "<size=8.5>RVR no longer decides here, only what you see. Approach or runway lights and markings count.</size>";
                }
                else if (s8 != null && s8.IsGoingAroundFromDaDh)
                {
                    txtS8StatusBadge.text = "<b>NO VISUAL REFERENCE — GOING AROUND</b>\n" +
                                            "<size=8.5>Missed approach from DA/DH.</size>";
                }
                else if (s8 != null && s8.IsGoingAroundFromGate1)
                {
                    txtS8StatusBadge.text = "<b>APPROACH BAN — GOING AROUND</b>\n" +
                                            "<size=8.5>RVR below 550 m at 1,000 ft. Missed approach in progress.</size>";
                }
                else if (phase == Slide08GatePhase.PlayingScenario)
                {
                    txtS8StatusBadge.text = "<b>VISUAL REFERENCE — LANDING RWY 25R</b>\n" +
                                            "<size=8.5>Continuing from DA/DH to touchdown.</size>";
                }
                else if (willLand)
                {
                    if (isRvrLegal)
                    {
                        txtS8StatusBadge.text = "<b>CLEARED PAST 1,000 FT GATE → DA/DH</b>\n" +
                                                "<size=8.5>Reported RVR ≥ 550m. Click PLAY OUT to descend to the DA/DH Gate.</size>";
                    }
                    else
                    {
                        txtS8StatusBadge.text = "<b>CONTINUATION PERMITTED TO DA/H</b>\n" +
                                                "<size=8.5>Below 1,000 ft when RVR dropped. Click PLAY OUT to continue to DA/DH Gate.</size>";
                    }
                }
                else
                {
                    txtS8StatusBadge.text = "<b>APPROACH BAN ACTIVE (1,000 FT & RVR < 550M)</b>\n" +
                                            "<size=8.5>Click PLAY OUT: aircraft executes missed approach directly from the 1,000 ft Gate.</size>";
                }
            }

            bool goingAroundFromDaDh = s8 != null && s8.IsGoingAroundFromDaDh;
            if (btnS8ClearedHighlight != null) btnS8ClearedHighlight.SetActive(isRvrLegal && !goingAroundFromDaDh);

            if (btnS8ApproachBanHighlight != null) btnS8ApproachBanHighlight.SetActive(!willLand && !goingAroundFromDaDh);

            bool isBelowExempt = !isAbove1000 && !isRvrLegal && !goingAroundFromDaDh;
            if (btnS8Below1000Highlight != null) btnS8Below1000Highlight.SetActive(isBelowExempt);

            // Update Slide 08 Screen Space Images as in HTML
            if (slide08ScreenSpaceImagesRoot == null)
            {
                FindSlide08ScreenSpaceImages();
            }

            if (slide08ScreenSpaceImagesRoot != null)
            {
                slide08ScreenSpaceImagesRoot.SetActive(true);
            }

            bool isBanActive = isAbove1000 && !isRvrLegal;

            if (imgS8RvrMinima != null)
            {
                imgS8RvrMinima.SetActive(isRvrLegal && !goingAroundFromDaDh);
            }
            if (imgS8Below1000ft != null)
            {
                imgS8Below1000ft.SetActive(isBelowExempt);
            }
            if (imgS8ApproachBanActive != null)
            {
                imgS8ApproachBanActive.SetActive(isBanActive);
            }
        }

        #endregion

        #region Slide 09 - Procedure Design & Characteristics UI

        public void EnsureSlide09UIExists()
        {
            if (slide09ControlsPanel != null) return;

            Transform parentTransform = null;
            if (slide08ControlsPanel != null)
            {
                parentTransform = slide08ControlsPanel.transform.parent;
            }
            else if (slide07ControlsPanel != null)
            {
                parentTransform = slide07ControlsPanel.transform.parent;
            }
            else if (tabContentLab != null)
            {
                var content = tabContentLab.transform.Find("Scroll View/Viewport/Content");
                parentTransform = content != null ? content : tabContentLab.transform;
            }

            if (parentTransform == null) return;

            var existing = parentTransform.Find("Slide09ControlsPanel");
            if (existing != null)
            {
                slide09ControlsPanel = existing.gameObject;
                SetPanelWidthTo300(slide09ControlsPanel);
                return;
            }

            GameObject panelObj = new GameObject("Slide09ControlsPanel");
            panelObj.transform.SetParent(parentTransform, false);

            RectTransform pRt = panelObj.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(0.5f, 1f);
            pRt.sizeDelta = new Vector2(300f, 360f);

            var le = panelObj.AddComponent<LayoutElement>();
            le.minWidth = 300f;
            le.preferredWidth = 300f;

            var vlg = panelObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = panelObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = labTitleText != null ? labTitleText.font : null;

            // 1. Header Label
            GameObject hdrObj = new GameObject("HeaderLabel09");
            hdrObj.transform.SetParent(panelObj.transform, false);
            var hdrTmp = hdrObj.AddComponent<TextMeshProUGUI>();
            if (font != null) hdrTmp.font = font;
            hdrTmp.fontSize = 11.5f;
            hdrTmp.fontStyle = FontStyles.Bold;
            hdrTmp.text = "<color=#10B981>PROCEDURE DESIGN & PHYSICAL CHARACTERISTICS</color>\n<size=8.5><color=#94A3B8>Primary (50%) & Secondary (2×25%) Areas</color></size>";
            hdrTmp.alignment = TextAlignmentOptions.Center;

            // 2. Obstacle Lateral Offset Slider
            if (sliderGroup1 != null)
            {
                GameObject latGroup = Instantiate(sliderGroup1, panelObj.transform);
                latGroup.name = "SliderGroup_S09_LateralOffset";
                latGroup.SetActive(true);

                TextMeshProUGUI[] tmps = latGroup.GetComponentsInChildren<TextMeshProUGUI>();
                if (tmps.Length > 0) tmps[0].text = "OBSTACLE LATERAL OFFSET (% OF HALF-WIDTH)";
                if (tmps.Length > 1)
                {
                    txtS09ObstacleLateralOffsetVal = tmps[1];
                    txtS09ObstacleLateralOffsetVal.text = "42% (Primary Area)";
                }

                sliderS09ObstacleLateralOffset = latGroup.GetComponentInChildren<Slider>();
                if (sliderS09ObstacleLateralOffset != null)
                {
                    sliderS09ObstacleLateralOffset.minValue = 0f;
                    sliderS09ObstacleLateralOffset.maxValue = 100f;
                    sliderS09ObstacleLateralOffset.wholeNumbers = true;
                    sliderS09ObstacleLateralOffset.value = 42f;
                    sliderS09ObstacleLateralOffset.onValueChanged.RemoveAllListeners();
                    sliderS09ObstacleLateralOffset.onValueChanged.AddListener(OnSlide09ObstacleLateralOffsetChanged);
                }
            }

            // 3. Along-Track Slicer Position Slider removed per Step 9 feedback

            // 4. Lock Tower Position Toggle Button
            GameObject lockBtnObj = new GameObject("S09_LockTowerButton");
            lockBtnObj.transform.SetParent(panelObj.transform, false);
            var lbRt = lockBtnObj.AddComponent<RectTransform>();
            lbRt.sizeDelta = new Vector2(0f, 30f);

            imgS09LockTowerBg = lockBtnObj.AddComponent<Image>();
            imgS09LockTowerBg.color = new Color(0.12f, 0.20f, 0.32f, 1f);

            btnS09LockTower = lockBtnObj.AddComponent<Button>();
            btnS09LockTower.targetGraphic = imgS09LockTowerBg;
            btnS09LockTower.onClick.AddListener(OnSlide09LockTowerClicked);

            GameObject lbTxtObj = new GameObject("Text");
            lbTxtObj.transform.SetParent(lockBtnObj.transform, false);
            var lbtRt = lbTxtObj.AddComponent<RectTransform>();
            lbtRt.anchorMin = Vector2.zero;
            lbtRt.anchorMax = Vector2.one;

            txtS09LockTowerVal = lbTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS09LockTowerVal.font = font;
            txtS09LockTowerVal.fontSize = 9.5f;
            txtS09LockTowerVal.alignment = TextAlignmentOptions.Center;
            txtS09LockTowerVal.text = "LOCK TOWER AT BASELINE Z: YES (ACTIVE)";

            // 5. Dynamic Status Badge
            GameObject statusCard = new GameObject("S09_StatusCard");
            statusCard.transform.SetParent(panelObj.transform, false);
            var scRt = statusCard.AddComponent<RectTransform>();
            scRt.sizeDelta = new Vector2(0f, 50f);
            imgS09StatusBadge = statusCard.AddComponent<Image>();
            imgS09StatusBadge.color = new Color(0.06f, 0.38f, 0.22f, 1f);

            GameObject statusTxtObj = new GameObject("StatusText");
            statusTxtObj.transform.SetParent(statusCard.transform, false);
            var stRt = statusTxtObj.AddComponent<RectTransform>();
            stRt.anchorMin = Vector2.zero;
            stRt.anchorMax = Vector2.one;
            stRt.offsetMin = new Vector2(8f, 3f);
            stRt.offsetMax = new Vector2(-8f, -3f);

            txtS09StatusBadge = statusTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS09StatusBadge.font = font;
            txtS09StatusBadge.fontSize = 9f;
            txtS09StatusBadge.alignment = TextAlignmentOptions.Center;

            // 6. Calculation / Theory Card
            GameObject calcCard = new GameObject("S09_CalculationCard");
            calcCard.transform.SetParent(panelObj.transform, false);
            var ccRt = calcCard.AddComponent<RectTransform>();
            ccRt.sizeDelta = new Vector2(0f, 75f);
            var ccImg = calcCard.AddComponent<Image>();
            ccImg.color = new Color(0.08f, 0.12f, 0.18f, 0.95f);

            GameObject calcTxtObj = new GameObject("CalcText");
            calcTxtObj.transform.SetParent(calcCard.transform, false);
            var ctRt = calcTxtObj.AddComponent<RectTransform>();
            ctRt.anchorMin = Vector2.zero;
            ctRt.anchorMax = Vector2.one;
            ctRt.offsetMin = new Vector2(8f, 4f);
            ctRt.offsetMax = new Vector2(-8f, -4f);

            txtS09CalculationCard = calcTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS09CalculationCard.font = font;
            txtS09CalculationCard.fontSize = 8.5f;
            txtS09CalculationCard.alignment = TextAlignmentOptions.TopLeft;

            slide09ControlsPanel = panelObj;
            SetPanelWidthTo300(slide09ControlsPanel);

            var s09 = FindFirstObjectByType<Slide09_ProcedureDesignCharacteristicsController>();
            UpdateSlide09UI(s09);
        }

        public void OnSlide09ObstacleLateralOffsetChanged(float val)
        {
            var s09 = FindFirstObjectByType<Slide09_ProcedureDesignCharacteristicsController>();
            if (s09 != null)
            {
                s09.SetObstacleLateralPercent(val);
            }
            UpdateSlide09UI(s09);
            UpdateFormulaText();
        }

        public void OnSlide09AlongTrackPositionChanged(float val)
        {
            var s09 = FindFirstObjectByType<Slide09_ProcedureDesignCharacteristicsController>();
            if (s09 != null)
            {
                s09.SetAlongTrackSlicerPercent(val);
            }
            UpdateSlide09UI(s09);
            UpdateFormulaText();
        }

        public void OnSlide09LockTowerClicked()
        {
            var s09 = FindFirstObjectByType<Slide09_ProcedureDesignCharacteristicsController>();
            if (s09 != null)
            {
                s09.ToggleLockTowerPosition();
            }
            UpdateSlide09UI(s09);
            UpdateFormulaText();
        }

        public void UpdateSlide09UI(Slide09_ProcedureDesignCharacteristicsController s09)
        {
            if (s09 == null) s09 = FindFirstObjectByType<Slide09_ProcedureDesignCharacteristicsController>();
            if (s09 == null) return;

            float latPct = s09.ObstacleLateralPercent;
            float posPct = s09.AlongTrackSlicerPercent;
            bool inPrim = s09.IsInPrimaryArea;
            float reqMocPct = s09.RequiredMocPercent;
            float reqMocFt = s09.RequiredMocFeet;
            bool isLocked = s09.LockTowerToInitialPosition;

            if (txtS09ObstacleLateralOffsetVal != null)
            {
                string zoneTag = inPrim ? "Primary (100% MOC)" : "Secondary (Taper)";
                txtS09ObstacleLateralOffsetVal.text = $"{latPct:F0}% ({zoneTag})";
            }

            if (txtS09AlongTrackPositionVal != null)
            {
                string segName = posPct > 70f ? "Final Segment" : (posPct > 35f ? "Intermediate Segment" : "Initial Segment");
                txtS09AlongTrackPositionVal.text = $"{posPct:F0}% ({segName})";
            }

            if (txtS09LockTowerVal != null)
            {
                string lockState = isLocked ? "YES (ACTIVE)" : "NO (FOLLOWS SLICER)";
                txtS09LockTowerVal.text = $"LOCK TOWER AT BASELINE Z: {lockState}";
            }

            if (btnS09LockTowerHighlight != null)
            {
                btnS09LockTowerHighlight.SetActive(isLocked);
            }

            if (txtS09StatusBadge != null)
            {
                ApplyLiveReadingFontSize(txtS09StatusBadge);
                string zoneStr = inPrim ? "PRIMARY (100% MOC)" : "SECONDARY (TAPERED)";
                txtS09StatusBadge.text = $"<b>ZONE:</b> {zoneStr} | <b>OFFSET:</b> {latPct:F0}%";
            }

            if (txtS09CalculationCard != null)
            {
                ApplyLiveReadingFontSize(txtS09CalculationCard);
                string planeStr = inPrim ? "Flat 100% Ceiling" : "Sloping 100%->0% Plane";
                txtS09CalculationCard.text = $"<b>REQ MOC:</b> {reqMocPct:F0}% ({reqMocFt:F0} FT) | <b>PLANE:</b> {planeStr}";
            }
        }

        #endregion

        #region Slide 10 - Navigation Aids, Fixes & Tolerances UI

        public void EnsureSlide10UIExists()
        {
            if (slide10ControlsPanel != null) return;

            Transform parentTransform = null;
            if (slide09ControlsPanel != null)
            {
                parentTransform = slide09ControlsPanel.transform.parent;
            }
            else if (slide08ControlsPanel != null)
            {
                parentTransform = slide08ControlsPanel.transform.parent;
            }
            else if (tabContentLab != null)
            {
                var content = tabContentLab.transform.Find("Scroll View/Viewport/Content");
                parentTransform = content != null ? content : tabContentLab.transform;
            }

            if (parentTransform == null) return;

            var existing = parentTransform.Find("Slide10ControlsPanel");
            if (existing != null)
            {
                slide10ControlsPanel = existing.gameObject;
                SetPanelWidthTo300(slide10ControlsPanel);
                return;
            }

            GameObject panelObj = new GameObject("Slide10ControlsPanel");
            panelObj.transform.SetParent(parentTransform, false);

            RectTransform pRt = panelObj.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(0.5f, 1f);
            pRt.sizeDelta = new Vector2(300f, 360f);

            var le = panelObj.AddComponent<LayoutElement>();
            le.minWidth = 300f;
            le.preferredWidth = 300f;

            var vlg = panelObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = panelObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = labTitleText != null ? labTitleText.font : null;

            // 1. Header Label
            GameObject hdrObj = new GameObject("HeaderLabel10");
            hdrObj.transform.SetParent(panelObj.transform, false);
            var hdrTmp = hdrObj.AddComponent<TextMeshProUGUI>();
            if (font != null) hdrTmp.font = font;
            hdrTmp.fontSize = 11.5f;
            hdrTmp.fontStyle = FontStyles.Bold;
            hdrTmp.text = "<color=#38BDF8>NAVIGATION AIDS, FIXES & TOLERANCES</color>\n<size=8.5><color=#94A3B8>Figure 8.5 • Fix Accuracy & Track Guidance Tolerances</color></size>";
            hdrTmp.alignment = TextAlignmentOptions.Center;

            // 2. Navaid Type Selector 3-Button Grid
            GameObject btnGrid = new GameObject("BtnGrid_S10_NavaidType");
            btnGrid.transform.SetParent(panelObj.transform, false);
            var bgRt = btnGrid.AddComponent<RectTransform>();
            bgRt.sizeDelta = new Vector2(0f, 32f);

            var hlg = btnGrid.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            // 2a. NDB Button (±6.9°)
            GameObject btnNdbObj = new GameObject("Btn_NDB");
            btnNdbObj.transform.SetParent(btnGrid.transform, false);
            imgS10AidNDBBg = btnNdbObj.AddComponent<Image>();
            imgS10AidNDBBg.color = new Color(0.12f, 0.16f, 0.24f, 1f);
            btnS10AidNDB = btnNdbObj.AddComponent<Button>();
            btnS10AidNDB.targetGraphic = imgS10AidNDBBg;
            btnS10AidNDB.onClick.AddListener(() => OnSlide10AidSelected(NavaidAidType.NDB));

            GameObject txtNdbObj = new GameObject("Text");
            txtNdbObj.transform.SetParent(btnNdbObj.transform, false);
            var tnRt = txtNdbObj.AddComponent<RectTransform>();
            tnRt.anchorMin = Vector2.zero;
            tnRt.anchorMax = Vector2.one;
            txtS10AidNDBLabel = txtNdbObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS10AidNDBLabel.font = font;
            txtS10AidNDBLabel.fontSize = 9f;
            txtS10AidNDBLabel.alignment = TextAlignmentOptions.Center;
            txtS10AidNDBLabel.text = "NDB (±6.9°)";

            // 2b. VOR Button (±5.2°)
            GameObject btnVorObj = new GameObject("Btn_VOR");
            btnVorObj.transform.SetParent(btnGrid.transform, false);
            imgS10AidVORBg = btnVorObj.AddComponent<Image>();
            imgS10AidVORBg.color = new Color(0.15f, 0.45f, 0.75f, 1f);
            btnS10AidVOR = btnVorObj.AddComponent<Button>();
            btnS10AidVOR.targetGraphic = imgS10AidVORBg;
            btnS10AidVOR.onClick.AddListener(() => OnSlide10AidSelected(NavaidAidType.VOR));

            GameObject txtVorObj = new GameObject("Text");
            txtVorObj.transform.SetParent(btnVorObj.transform, false);
            var tvRt = txtVorObj.AddComponent<RectTransform>();
            tvRt.anchorMin = Vector2.zero;
            tvRt.anchorMax = Vector2.one;
            txtS10AidVORLabel = txtVorObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS10AidVORLabel.font = font;
            txtS10AidVORLabel.fontSize = 9f;
            txtS10AidVORLabel.alignment = TextAlignmentOptions.Center;
            txtS10AidVORLabel.text = "VOR (±5.2°)";

            // 2c. ILS LOC Button (±2.4°)
            GameObject btnIlsObj = new GameObject("Btn_ILS");
            btnIlsObj.transform.SetParent(btnGrid.transform, false);
            imgS10AidILSBg = btnIlsObj.AddComponent<Image>();
            imgS10AidILSBg.color = new Color(0.12f, 0.16f, 0.24f, 1f);
            btnS10AidILS = btnIlsObj.AddComponent<Button>();
            btnS10AidILS.targetGraphic = imgS10AidILSBg;
            btnS10AidILS.onClick.AddListener(() => OnSlide10AidSelected(NavaidAidType.ILS));

            GameObject txtIlsObj = new GameObject("Text");
            txtIlsObj.transform.SetParent(btnIlsObj.transform, false);
            var tiRt = txtIlsObj.AddComponent<RectTransform>();
            tiRt.anchorMin = Vector2.zero;
            tiRt.anchorMax = Vector2.one;
            txtS10AidILSLabel = txtIlsObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS10AidILSLabel.font = font;
            txtS10AidILSLabel.fontSize = 9f;
            txtS10AidILSLabel.alignment = TextAlignmentOptions.Center;
            txtS10AidILSLabel.text = "ILS LOC (±2.4°)";

            // 3. Distance from Tracking Navaid to Fix Slider
            if (sliderGroup1 != null)
            {
                GameObject distGroup = Instantiate(sliderGroup1, panelObj.transform);
                distGroup.name = "SliderGroup_S10_Distance";
                distGroup.SetActive(true);

                TextMeshProUGUI[] tmps = distGroup.GetComponentsInChildren<TextMeshProUGUI>();
                if (tmps.Length > 0) tmps[0].text = "DISTANCE FROM TRACKING NAVAID TO FIX";
                if (tmps.Length > 1)
                {
                    txtS10DistanceNMVal = tmps[1];
                    txtS10DistanceNMVal.text = "12 NM";
                }

                sliderS10DistanceNM = distGroup.GetComponentInChildren<Slider>();
                if (sliderS10DistanceNM != null)
                {
                    sliderS10DistanceNM.minValue = 4f;
                    sliderS10DistanceNM.maxValue = 24f;
                    sliderS10DistanceNM.wholeNumbers = true;
                    sliderS10DistanceNM.value = 12f;
                    sliderS10DistanceNM.onValueChanged.RemoveAllListeners();
                    sliderS10DistanceNM.onValueChanged.AddListener(OnSlide10DistanceChanged);
                }
            }

            // 4. Status Badge
            GameObject statusCard = new GameObject("S10_StatusCard");
            statusCard.transform.SetParent(panelObj.transform, false);
            var scRt = statusCard.AddComponent<RectTransform>();
            scRt.sizeDelta = new Vector2(0f, 50f);
            imgS10StatusBadge = statusCard.AddComponent<Image>();
            imgS10StatusBadge.color = new Color(0.12f, 0.28f, 0.45f, 1f);

            GameObject statusTxtObj = new GameObject("StatusText");
            statusTxtObj.transform.SetParent(statusCard.transform, false);
            var stRt = statusTxtObj.AddComponent<RectTransform>();
            stRt.anchorMin = Vector2.zero;
            stRt.anchorMax = Vector2.one;
            stRt.offsetMin = new Vector2(8f, 3f);
            stRt.offsetMax = new Vector2(-8f, -3f);

            txtS10StatusBadge = statusTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS10StatusBadge.font = font;
            txtS10StatusBadge.fontSize = 9f;
            txtS10StatusBadge.alignment = TextAlignmentOptions.Center;

            // 5. Calculation / Theory Card
            GameObject calcCard = new GameObject("S10_CalculationCard");
            calcCard.transform.SetParent(panelObj.transform, false);
            var ccRt = calcCard.AddComponent<RectTransform>();
            ccRt.sizeDelta = new Vector2(0f, 85f);
            var ccImg = calcCard.AddComponent<Image>();
            ccImg.color = new Color(0.08f, 0.12f, 0.18f, 0.95f);

            GameObject calcTxtObj = new GameObject("CalcText");
            calcTxtObj.transform.SetParent(calcCard.transform, false);
            var ctRt = calcTxtObj.AddComponent<RectTransform>();
            ctRt.anchorMin = Vector2.zero;
            ctRt.anchorMax = Vector2.one;
            ctRt.offsetMin = new Vector2(8f, 4f);
            ctRt.offsetMax = new Vector2(-8f, -4f);

            txtS10CalculationCard = calcTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS10CalculationCard.font = font;
            txtS10CalculationCard.fontSize = 8.5f;
            txtS10CalculationCard.alignment = TextAlignmentOptions.TopLeft;

            slide10ControlsPanel = panelObj;
            SetPanelWidthTo300(slide10ControlsPanel);

            var s10 = FindFirstObjectByType<Slide10_NavigationAidsFixesTolerancesController>();
            UpdateSlide10UI(s10);
        }

        public void OnSlide10AidSelected(NavaidAidType type)
        {
            var s10 = FindFirstObjectByType<Slide10_NavigationAidsFixesTolerancesController>();
            if (s10 != null)
            {
                s10.SetAidType(type);
            }
            UpdateSlide10UI(s10);
            UpdateFormulaText();
        }

        public void OnSlide10DistanceChanged(float val)
        {
            var s10 = FindFirstObjectByType<Slide10_NavigationAidsFixesTolerancesController>();
            if (s10 != null)
            {
                s10.SetDistanceNM(val);
            }
            UpdateSlide10UI(s10);
            UpdateFormulaText();
        }

        public void UpdateSlide10UI(Slide10_NavigationAidsFixesTolerancesController s10)
        {
            if (s10 == null) s10 = FindFirstObjectByType<Slide10_NavigationAidsFixesTolerancesController>();
            if (s10 == null) return;

            NavaidAidType aid = s10.ActiveAidType;
            float distNM = s10.DistanceNM;
            var spec = s10.CurrentSpec;

            // 1. Highlight active button (Image.color overrides removed)
            Color activeColor = spec.color;

            // 2. Distance slider label
            if (txtS10DistanceNMVal != null)
            {
                txtS10DistanceNMVal.text = $"{distNM:F0} NM ({distNM * 1.852f:F1} km)";
            }

            // 3. Status Badge
            if (txtS10StatusBadge != null)
            {
                string hexCol = ColorUtility.ToHtmlStringRGB(activeColor);
                txtS10StatusBadge.text =
                    $"<b>FIG 8.5 FIX TOLERANCE AREA: {spec.name}</b>\n" +
                    $"<size=8.5>Track Accuracy: <b>±{spec.trackDeg:F1}°</b> | Cross-Fix Accuracy: <b>±{spec.fixDeg:F1}°</b> (2 SD / 95% Confidence)</size>";
            }

            // 4. Calculation Card
            if (txtS10CalculationCard != null)
            {
                float crossNM = s10.CrossTrackWidthNM;
                float alongNM = s10.AlongTrackLengthNM;
                float areaNM2 = s10.FixToleranceAreaNM2;

                txtS10CalculationCard.text =
                    $"<b>ICAO DOC 8168 TABLE A-2-1 ACCURACIES (2 SD):</b>\n" +
                    $"• Track Spread ({spec.name}): ±{spec.trackDeg:F1}° -> Cross-Track: ±{crossNM * 0.5f:F2} NM\n" +
                    $"• Intersect Spread: ±{spec.fixDeg:F1}° -> Along-Track: ±{alongNM * 0.5f:F2} NM\n" +
                    $"• <b>Total Fix Tolerance Area:</b> <b>{areaNM2:F2} NM²</b>\n" +
                    $"<size=8.0>Fix uncertainty expands with station distance (W = 2 × D × tan θ).</size>";
            }
        }

        #endregion

        #region Slide 11 - Standard Terminal Arrival (STAR) UI

        public void EnsureSlide11UIExists()
        {
            if (slide11ControlsPanel != null) return;

            Transform parentTransform = null;
            if (slide08ControlsPanel != null)
            {
                parentTransform = slide08ControlsPanel.transform.parent;
            }
            else if (slide07ControlsPanel != null)
            {
                parentTransform = slide07ControlsPanel.transform.parent;
            }
            else if (slide06ControlsPanel != null)
            {
                parentTransform = slide06ControlsPanel.transform.parent;
            }
            else if (slide05ControlsPanel != null)
            {
                parentTransform = slide05ControlsPanel.transform.parent;
            }
            else if (tabContentLab != null)
            {
                var content = tabContentLab.transform.Find("Scroll View/Viewport/Content");
                parentTransform = content != null ? content : tabContentLab.transform;
            }

            if (parentTransform == null) return;

            var existing = parentTransform.Find("Slide11ControlsPanel");
            if (existing != null)
            {
                slide11ControlsPanel = existing.gameObject;
                SetPanelWidthTo300(slide11ControlsPanel);
                return;
            }

            GameObject panelObj = new GameObject("Slide11ControlsPanel");
            panelObj.transform.SetParent(parentTransform, false);

            RectTransform pRt = panelObj.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(0.5f, 1f);
            pRt.sizeDelta = new Vector2(300f, 290f);

            var le = panelObj.AddComponent<LayoutElement>();
            le.minWidth = 300f;
            le.preferredWidth = 300f;

            var vlg = panelObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = panelObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = labTitleText != null ? labTitleText.font : null;

            // 1. Header Label
            GameObject hdrObj = new GameObject("HeaderLabel11");
            hdrObj.transform.SetParent(panelObj.transform, false);
            var hdrTmp = hdrObj.AddComponent<TextMeshProUGUI>();
            if (font != null) hdrTmp.font = font;
            hdrTmp.fontSize = 12f;
            hdrTmp.fontStyle = FontStyles.Bold;
            hdrTmp.text = "<color=#C084FC>SECTION 8.7 STANDARD TERMINAL ARRIVAL (STAR)</color>";
            hdrTmp.alignment = TextAlignmentOptions.Center;

            // 2. STAR Flight Progress Slider
            if (sliderGroup1 != null)
            {
                GameObject progGroup = Instantiate(sliderGroup1, panelObj.transform);
                progGroup.name = "SliderGroup_S11_Progress";
                progGroup.SetActive(true);

                TextMeshProUGUI[] tmps = progGroup.GetComponentsInChildren<TextMeshProUGUI>();
                if (tmps.Length > 0) tmps[0].text = "STAR ROUTE PROGRESS";
                if (tmps.Length > 1)
                {
                    txtS11ProgressVal = tmps[1];
                    txtS11ProgressVal.text = "0% (LOREL 10,000 FT)";
                }

                sliderS11Progress = progGroup.GetComponentInChildren<Slider>();
                if (sliderS11Progress != null)
                {
                    sliderS11Progress.minValue = 0f;
                    sliderS11Progress.maxValue = 1f;
                    sliderS11Progress.wholeNumbers = false;
                    sliderS11Progress.value = 0f;
                    sliderS11Progress.onValueChanged.RemoveAllListeners();
                    sliderS11Progress.onValueChanged.AddListener(OnSlide11ProgressChanged);
                }
            }

            // 3. Active Leg Card
            GameObject legCard = new GameObject("S11_ActiveLegCard");
            legCard.transform.SetParent(panelObj.transform, false);
            var lcRt = legCard.AddComponent<RectTransform>();
            lcRt.sizeDelta = new Vector2(0f, 38f);
            var lcImg = legCard.AddComponent<Image>();
            lcImg.color = new Color(0.12f, 0.16f, 0.24f, 1f);

            GameObject legTxtObj = new GameObject("LegText");
            legTxtObj.transform.SetParent(legCard.transform, false);
            var ltRt = legTxtObj.AddComponent<RectTransform>();
            ltRt.anchorMin = Vector2.zero;
            ltRt.anchorMax = Vector2.one;
            ltRt.offsetMin = new Vector2(8f, 2f);
            ltRt.offsetMax = new Vector2(-8f, -2f);

            txtS11ActiveLegVal = legTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS11ActiveLegVal.font = font;
            txtS11ActiveLegVal.fontSize = 10f;
            txtS11ActiveLegVal.alignment = TextAlignmentOptions.Center;
            txtS11ActiveLegVal.text = "<b>LEG:</b> LOREL -> BEXIL (10,000 FT -> 6,000 FT)";

            // 4. Live Telemetry Card
            GameObject telemCard = new GameObject("S11_TelemCard");
            telemCard.transform.SetParent(panelObj.transform, false);
            var tcRt = telemCard.AddComponent<RectTransform>();
            tcRt.sizeDelta = new Vector2(0f, 38f);
            var tcImg = telemCard.AddComponent<Image>();
            tcImg.color = new Color(0.10f, 0.14f, 0.20f, 1f);

            GameObject telemTxtObj = new GameObject("TelemText");
            telemTxtObj.transform.SetParent(telemCard.transform, false);
            var ttRt = telemTxtObj.AddComponent<RectTransform>();
            ttRt.anchorMin = Vector2.zero;
            ttRt.anchorMax = Vector2.one;
            ttRt.offsetMin = new Vector2(8f, 2f);
            ttRt.offsetMax = new Vector2(-8f, -2f);

            txtS11TelemetryVal = telemTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS11TelemetryVal.font = font;
            txtS11TelemetryVal.fontSize = 9.5f;
            txtS11TelemetryVal.alignment = TextAlignmentOptions.Center;
            txtS11TelemetryVal.text = "<b>ALT:</b> 10,000 FT | <b>SPD:</b> 250 KT | <b>DIST TO IAF:</b> 12.0 NM";

            // 5. Status Verdict Callout Box
            GameObject statusCard = new GameObject("S11_StatusBadge");
            statusCard.transform.SetParent(panelObj.transform, false);
            var scRt = statusCard.AddComponent<RectTransform>();
            scRt.sizeDelta = new Vector2(0f, 62f);

            imgS11StatusBadge = statusCard.AddComponent<Image>();
            imgS11StatusBadge.color = new Color(0.24f, 0.12f, 0.38f, 1f);

            GameObject statusTxtObj = new GameObject("StatusText");
            statusTxtObj.transform.SetParent(statusCard.transform, false);
            var stRt = statusTxtObj.AddComponent<RectTransform>();
            stRt.anchorMin = Vector2.zero;
            stRt.anchorMax = Vector2.one;
            stRt.offsetMin = new Vector2(10f, 4f);
            stRt.offsetMax = new Vector2(-10f, -4f);

            txtS11StatusBadge = statusTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS11StatusBadge.font = font;
            txtS11StatusBadge.fontSize = 10f;
            txtS11StatusBadge.alignment = TextAlignmentOptions.Center;

            slide11ControlsPanel = panelObj;

            var s11 = FindFirstObjectByType<Slide11_StandardTerminalArrivalController>();
            float initialProgress = s11 != null ? s11.StarProgress : 0f;
            if (sliderS11Progress != null) sliderS11Progress.value = initialProgress;
            UpdateSlide11UI(initialProgress);
        }

        public void OnSlide11ProgressChanged(float val)
        {
            var s11 = FindFirstObjectByType<Slide11_StandardTerminalArrivalController>();
            if (s11 != null)
            {
                s11.StarProgress = val;
            }
            UpdateSlide11UI(val);
            UpdateFormulaText();
        }

        public void UpdateSlide11UI(float progress)
        {
            if (slide10WorldSpaceImagesRoot == null)
            {
                FindSlide10WorldSpaceImages();
            }
            if (slide10WorldSpaceImagesRoot != null && !slide10WorldSpaceImagesRoot.activeSelf)
            {
                slide10WorldSpaceImagesRoot.SetActive(true);
            }

            var s11 = FindFirstObjectByType<Slide11_StandardTerminalArrivalController>();
            if (s11 != null && !s11.Show3DWaypointLabels)
            {
                s11.Remove3DTexts();
            }

            string legName = "LOREL -> BEXIL (10,000 FT -> 6,000 FT)";
            float altFt = 10000f;
            float spdKt = 250f;
            float distToIAFNM = 12f;
            bool isTerminated = progress >= 0.98f;

            if (s11 != null)
            {
                s11.GetActiveTelemetry(out legName, out altFt, out spdKt, out distToIAFNM, out isTerminated);
            }

            if (txtS11ProgressVal != null)
            {
                txtS11ProgressVal.text = $"{progress * 100f:F0}% ({altFt:F0} ft)";
            }

            if (txtS11ActiveLegVal != null)
            {
                ApplyLiveReadingFontSize(txtS11ActiveLegVal);
                txtS11ActiveLegVal.text = $"<b>CURRENT LEG:</b> {legName}";
            }

            if (txtS11TelemetryVal != null)
            {
                ApplyLiveReadingFontSize(txtS11TelemetryVal);
                txtS11TelemetryVal.text = $"<b>ALT:</b> {altFt:F0} FT | <b>IAS:</b> {spdKt:F0} KT | <b>IAF DIST:</b> {distToIAFNM:F1} NM";
            }

            if (txtS11StatusBadge != null)
            {
                if (isTerminated)
                {
                    txtS11StatusBadge.text = "<b>STAR OFFICIALLY TERMINATED AT IAF DELTA (2,000 FT)</b>\n" +
                                             "<size=8.5>ICAO Doc 8168 Rule: Arrival Route ends here. Initial Approach Segment begins.</size>";
                }
                else
                {
                    txtS11StatusBadge.text = "<b>STANDARD TERMINAL ARRIVAL IN PROGRESS</b>\n" +
                                             "<size=8.5>Step-down altitude gates & speed constraints active from en-route airway to IAF.</size>";
                }
            }
        }

        #endregion

        #region Slide 12 - 5 Approach Segments UI

        public void EnsureSlide12UIExists()
        {
            if (slide12ControlsPanel != null) return;

            Transform parentTransform = null;
            if (slide11ControlsPanel != null) parentTransform = slide11ControlsPanel.transform.parent;
            else if (slide08ControlsPanel != null) parentTransform = slide08ControlsPanel.transform.parent;
            else if (tabContentLab != null)
            {
                var content = tabContentLab.transform.Find("Scroll View/Viewport/Content");
                parentTransform = content != null ? content : tabContentLab.transform;
            }

            if (parentTransform == null) return;

            var existing = parentTransform.Find("Slide12ControlsPanel");
            if (existing != null)
            {
                slide12ControlsPanel = existing.gameObject;
                SetPanelWidthTo300(slide12ControlsPanel);
                return;
            }

            GameObject panelObj = new GameObject("Slide12ControlsPanel");
            panelObj.transform.SetParent(parentTransform, false);

            RectTransform pRt = panelObj.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(0.5f, 1f);
            pRt.sizeDelta = new Vector2(300f, 340f);

            var le = panelObj.AddComponent<LayoutElement>();
            le.minWidth = 300f;
            le.preferredWidth = 300f;

            var vlg = panelObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = panelObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = labTitleText != null ? labTitleText.font : null;

            // 1. Header Label
            GameObject hdrObj = new GameObject("HeaderLabel12");
            hdrObj.transform.SetParent(panelObj.transform, false);
            var hdrTmp = hdrObj.AddComponent<TextMeshProUGUI>();
            if (font != null) hdrTmp.font = font;
            hdrTmp.fontSize = 11.5f;
            hdrTmp.fontStyle = FontStyles.Bold;
            hdrTmp.text = "<color=#38BDF8>THE 5 SEGMENTS OF AN APPROACH (ICAO DOC 8168)</color>";
            hdrTmp.alignment = TextAlignmentOptions.Center;

            // 2. 4 Segment Interactive Buttons (All Unlocked)
            btnS12Initial = CreateSegmentButton(panelObj.transform, "1. INITIAL APPROACH", "IAF -> IF | 300m MOC", new Color(0.0f, 0.45f, 0.65f, 1f), 0, font, out imgS12InitialHighlight);
            btnS12Intermediate = CreateSegmentButton(panelObj.transform, "2. INTERMEDIATE APPROACH", "IF -> FAF | 150m MOC", new Color(0.38f, 0.15f, 0.55f, 1f), 1, font, out imgS12IntermediateHighlight);
            btnS12Final = CreateSegmentButton(panelObj.transform, "3. FINAL APPROACH", "FAF -> MAPt | 3.0° CDFA", new Color(0.12f, 0.45f, 0.25f, 1f), 2, font, out imgS12FinalHighlight);
            btnS12Missed = CreateSegmentButton(panelObj.transform, "4. MISSED APPROACH", "MAPt -> HOLDING | 2.5% Climb", new Color(0.55f, 0.30f, 0.08f, 1f), 3, font, out imgS12MissedHighlight);

            // 3. Active Segment Details Card
            GameObject segCard = new GameObject("S12_ActiveSegCard");
            segCard.transform.SetParent(panelObj.transform, false);
            var scRt = segCard.AddComponent<RectTransform>();
            scRt.sizeDelta = new Vector2(0f, 32f);
            var scImg = segCard.AddComponent<Image>();
            scImg.color = new Color(0.12f, 0.16f, 0.24f, 1f);

            GameObject segTxtObj = new GameObject("SegText");
            segTxtObj.transform.SetParent(segCard.transform, false);
            var stRt = segTxtObj.AddComponent<RectTransform>();
            stRt.anchorMin = Vector2.zero;
            stRt.anchorMax = Vector2.one;
            stRt.offsetMin = new Vector2(8f, 2f);
            stRt.offsetMax = new Vector2(-8f, -2f);

            txtS12ActiveSegmentVal = segTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS12ActiveSegmentVal.font = font;
            txtS12ActiveSegmentVal.fontSize = 10f;
            txtS12ActiveSegmentVal.alignment = TextAlignmentOptions.Center;
            txtS12ActiveSegmentVal.text = "<b>PHASE:</b> 1. INITIAL APPROACH (IAF -> IF)";

            // 4. Telemetry Card
            GameObject telemCard = new GameObject("S12_TelemCard");
            telemCard.transform.SetParent(panelObj.transform, false);
            var tcRt = telemCard.AddComponent<RectTransform>();
            tcRt.sizeDelta = new Vector2(0f, 32f);
            var tcImg = telemCard.AddComponent<Image>();
            tcImg.color = new Color(0.10f, 0.14f, 0.20f, 1f);

            GameObject telemTxtObj = new GameObject("TelemText");
            telemTxtObj.transform.SetParent(telemCard.transform, false);
            var ttRt = telemTxtObj.AddComponent<RectTransform>();
            ttRt.anchorMin = Vector2.zero;
            ttRt.anchorMax = Vector2.one;
            ttRt.offsetMin = new Vector2(8f, 2f);
            ttRt.offsetMax = new Vector2(-8f, -2f);

            txtS12TelemetryVal = telemTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS12TelemetryVal.font = font;
            txtS12TelemetryVal.fontSize = 9.5f;
            txtS12TelemetryVal.alignment = TextAlignmentOptions.Center;
            txtS12TelemetryVal.text = "<b>ALT:</b> 5,000 FT | <b>SPD:</b> 210 KT | <b>CONFIG:</b> Clean";

            // 5. MOC Buffer Card
            GameObject mocCard = new GameObject("S12_MocCard");
            mocCard.transform.SetParent(panelObj.transform, false);
            var mcRt = mocCard.AddComponent<RectTransform>();
            mcRt.sizeDelta = new Vector2(0f, 44f);
            var mcImg = mocCard.AddComponent<Image>();
            mcImg.color = new Color(0.15f, 0.18f, 0.28f, 1f);

            GameObject mocTxtObj = new GameObject("MocText");
            mocTxtObj.transform.SetParent(mocCard.transform, false);
            var mtRt = mocTxtObj.AddComponent<RectTransform>();
            mtRt.anchorMin = Vector2.zero;
            mtRt.anchorMax = Vector2.one;
            mtRt.offsetMin = new Vector2(8f, 2f);
            mtRt.offsetMax = new Vector2(-8f, -2f);

            txtS12MocVal = mocTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS12MocVal.font = font;
            txtS12MocVal.fontSize = 9.5f;
            txtS12MocVal.alignment = TextAlignmentOptions.Center;
            txtS12MocVal.text = "<b>MOC: 300 m (984 ft)</b>\n<size=8.5>Speed reduction & initial alignment. Minimum obstacle clearance buffer guaranteed.</size>";

            slide12ControlsPanel = panelObj;

            var s12 = FindFirstObjectByType<Slide12_FiveApproachSegmentsController>();
            int initialSeg = s12 != null ? s12.ActiveSegmentIndex : 0;
            UpdateSlide12UI(initialSeg);
        }

        private Button CreateSegmentButton(Transform parent, string title, string sub, Color baseColor, int segIndex, TMP_FontAsset font, out Image highlightBorder)
        {
            GameObject btnObj = new GameObject("Btn_Seg_" + segIndex);
            btnObj.transform.SetParent(parent, false);

            var rt = btnObj.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, 36f);

            var bgImg = btnObj.AddComponent<Image>();
            bgImg.color = baseColor;

            var outline = btnObj.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.5f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            highlightBorder = bgImg;

            var btn = btnObj.AddComponent<Button>();
            btn.interactable = true;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => OnSlide12SegmentClicked(segIndex));

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(btnObj.transform, false);
            var txtRt = txtObj.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(6f, 2f);
            txtRt.offsetMax = new Vector2(-6f, -2f);

            var tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = 9.5f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.text = $"<b>{title}</b>  <size=8.5><color=#E2E8F0>({sub})</color></size>";

            return btn;
        }

        public void OnSlide12SegmentClicked(int segIndex)
        {
            var s12 = FindFirstObjectByType<Slide12_FiveApproachSegmentsController>();
            if (s12 != null)
            {
                s12.SelectSegment(segIndex);
            }
            UpdateSlide12UI(segIndex, isArrivalOverride: false);
            UpdateFormulaText();

            // Play corresponding VO for Slide 11 segment button (no overlapping)
            AudioClip clip = GetSlide11SegmentClip(segIndex);
            if (clip != null)
            {
                PlayCustomVoiceOver(clip);
            }

            // Update left side text content (and VO transcript) for this segment
            string segText = GetSlide11SegmentText(segIndex);
            if (!string.IsNullOrEmpty(segText))
            {
                UpdateSlideText(segText);
            }
        }

        public void UpdateSlide12UI(int activeSeg, bool? isArrivalOverride = null)
        {
            if (isArrivalOverride.HasValue)
            {
                slide12IsArrivalSelected = isArrivalOverride.Value;
            }
            bool isArrival = slide12IsArrivalSelected;

            var s12 = FindFirstObjectByType<Slide12_FiveApproachSegmentsController>();
            string segName = "1. INITIAL APPROACH (IAF -> IF)";
            float altFt = 5000f;
            float spdKt = 210f;
            string moc = "300 m (984 ft) Obstacle Clearance";
            string config = "Speed Reduction & Course Alignment";

            if (isArrival)
            {
                segName = "0. ARRIVAL SEGMENT (En-Route -> IAF)";
                altFt = 7000f;
                spdKt = 250f;
                moc = "1000 ft (2000 ft Mountainous)";
                config = "Feeder Route & Transition to IAF";
            }
            else if (s12 != null)
            {
                activeSeg = s12.ActiveSegmentIndex;
                s12.GetActiveTelemetry(out segName, out altFt, out spdKt, out moc, out config);
            }

            // Button Child Highlights - Enable active child Image, disable others (matching Slides 1, 2, 3)
            if (btnS12ArrivalHighlight != null) btnS12ArrivalHighlight.SetActive(isArrival);
            if (btnS12InitialHighlight != null) btnS12InitialHighlight.SetActive(!isArrival && activeSeg == 0);
            if (btnS12IntermediateHighlight != null) btnS12IntermediateHighlight.SetActive(!isArrival && activeSeg == 1);
            if (btnS12FinalHighlight != null) btnS12FinalHighlight.SetActive(!isArrival && activeSeg == 2);
            if (btnS12MissedHighlight != null) btnS12MissedHighlight.SetActive(!isArrival && activeSeg == 3);

            if (txtS12ActiveSegmentVal != null)
            {
                ApplyLiveReadingFontSize(txtS12ActiveSegmentVal);
                txtS12ActiveSegmentVal.text = $"<b>ACTIVE SEGMENT:</b> {segName}";
            }

            if (txtS12TelemetryVal != null)
            {
                ApplyLiveReadingFontSize(txtS12TelemetryVal);
                txtS12TelemetryVal.text = $"<b>ALT:</b> {altFt:F0} FT | <b>IAS:</b> {spdKt:F0} KT | <b>STATE:</b> {config}";
            }

            if (txtS12MocVal != null)
            {
                txtS12MocVal.text = $"<b>MOC: {moc}</b>\n<size=8.5>Procedure standard per ICAO Doc 8168 & Oxford ATPL Chapter 8.</size>";
            }
        }

        #endregion

        #region Slide 13 UI Construction & Event Handlers

        public void EnsureSlide13UIExists()
        {
            if (slide13ControlsPanel != null) return;

            Transform parentTransform = null;
            if (slide12ControlsPanel != null) parentTransform = slide12ControlsPanel.transform.parent;
            else if (slide11ControlsPanel != null) parentTransform = slide11ControlsPanel.transform.parent;
            else if (slide08ControlsPanel != null) parentTransform = slide08ControlsPanel.transform.parent;
            else if (tabContentLab != null)
            {
                var content = tabContentLab.transform.Find("Scroll View/Viewport/Content");
                parentTransform = content != null ? content : tabContentLab.transform;
            }

            if (parentTransform == null) return;

            var existing = parentTransform.Find("Slide13ControlsPanel");
            if (existing != null)
            {
                slide13ControlsPanel = existing.gameObject;
                SetPanelWidthTo300(slide13ControlsPanel);
                return;
            }

            GameObject panelObj = new GameObject("Slide13ControlsPanel");
            panelObj.transform.SetParent(parentTransform, false);

            RectTransform pRt = panelObj.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(0.5f, 1f);
            pRt.sizeDelta = new Vector2(300f, 380f);

            var le = panelObj.AddComponent<LayoutElement>();
            le.minWidth = 300f;
            le.preferredWidth = 300f;

            var vlg = panelObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = panelObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = labTitleText != null ? labTitleText.font : null;

            // 1. Header Label
            GameObject hdrObj = new GameObject("HeaderLabel13");
            hdrObj.transform.SetParent(panelObj.transform, false);
            var hdrTmp = hdrObj.AddComponent<TextMeshProUGUI>();
            if (font != null) hdrTmp.font = font;
            hdrTmp.fontSize = 11.5f;
            hdrTmp.fontStyle = FontStyles.Bold;
            hdrTmp.text = "<color=#38BDF8>SYSTEM MINIMA & MINIMA CALCULATIONS (ICAO / OXFORD)</color>";
            hdrTmp.alignment = TextAlignmentOptions.Center;

            // 2. Facility Buttons Grid (2 rows of 3 buttons)
            string[] facLabels = new string[]
            {
                "ILS 200'", "LOC 250'", "VOR/DME 250'",
                "VOR 300'", "NDB/DME 300'", "NDB 350'"
            };

            for (int r = 0; r < 2; r++)
            {
                GameObject rowObj = new GameObject($"S13_FacilityRow_{r}");
                rowObj.transform.SetParent(panelObj.transform, false);
                var rowRt = rowObj.AddComponent<RectTransform>();
                rowRt.sizeDelta = new Vector2(0f, 28f);

                var hlg = rowObj.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 4f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;

                for (int c = 0; c < 3; c++)
                {
                    int index = r * 3 + c;
                    btnS13Facilities[index] = CreateFacilityButton(rowObj.transform, facLabels[index], index, font, out imgS13FacilityHighlights[index]);
                }
            }

            // 3. Dominant Obstacle Height Slider
            if (sliderGroup1 != null)
            {
                GameObject obsGroup = Instantiate(sliderGroup1, panelObj.transform);
                obsGroup.name = "SliderGroup_S13_ObstacleHeight";
                obsGroup.SetActive(true);

                TextMeshProUGUI[] tmps = obsGroup.GetComponentsInChildren<TextMeshProUGUI>();
                if (tmps.Length > 0) tmps[0].text = "DOMINANT OBSTACLE HEIGHT (TOWER)";
                if (tmps.Length > 1)
                {
                    txtS13ObstacleHeightVal = tmps[1];
                    txtS13ObstacleHeightVal.text = "180 FT (55 M)";
                }

                sliderS13ObstacleHeight = obsGroup.GetComponentInChildren<Slider>();
                if (sliderS13ObstacleHeight != null)
                {
                    sliderS13ObstacleHeight.minValue = 50f;
                    sliderS13ObstacleHeight.maxValue = 400f;
                    sliderS13ObstacleHeight.value = 180f;
                    sliderS13ObstacleHeight.wholeNumbers = true;
                    sliderS13ObstacleHeight.onValueChanged.RemoveAllListeners();
                    sliderS13ObstacleHeight.onValueChanged.AddListener(OnSlide13ObstacleHeightChanged);
                }
            }

            // 4. Approach Groundspeed Slider removed per Step 12 requirement

            // 5. Threshold Datum Depression Toggle Button
            GameObject datumBtnObj = new GameObject("Btn_S13_ThresholdDatum");
            datumBtnObj.transform.SetParent(panelObj.transform, false);
            var dRt = datumBtnObj.AddComponent<RectTransform>();
            dRt.sizeDelta = new Vector2(0f, 32f);

            imgS13ThresholdDatumBg = datumBtnObj.AddComponent<Image>();
            imgS13ThresholdDatumBg.color = new Color(0.12f, 0.18f, 0.28f, 1f);

            var dOutline = datumBtnObj.AddComponent<Outline>();
            dOutline.effectColor = new Color(0.2f, 0.6f, 0.9f, 0.4f);
            dOutline.effectDistance = new Vector2(1f, -1f);

            btnS13ThresholdDatum = datumBtnObj.AddComponent<Button>();
            btnS13ThresholdDatum.onClick.RemoveAllListeners();
            btnS13ThresholdDatum.onClick.AddListener(OnSlide13ThresholdDatumToggled);

            GameObject dTxtObj = new GameObject("Text");
            dTxtObj.transform.SetParent(datumBtnObj.transform, false);
            var dtRt = dTxtObj.AddComponent<RectTransform>();
            dtRt.anchorMin = Vector2.zero;
            dtRt.anchorMax = Vector2.one;
            dtRt.offsetMin = new Vector2(6f, 2f);
            dtRt.offsetMax = new Vector2(-6f, -2f);

            txtS13ThresholdDatumVal = dTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS13ThresholdDatumVal.font = font;
            txtS13ThresholdDatumVal.fontSize = 9.5f;
            txtS13ThresholdDatumVal.alignment = TextAlignmentOptions.Center;
            txtS13ThresholdDatumVal.text = "<b>DATUM:</b> AERODROME ELEVATION (450 FT) <i>[Toggle THR > 7ft]</i>";

            // 6. Live Minima Calculation Card
            GameObject calcCard = new GameObject("S13_CalcCard");
            calcCard.transform.SetParent(panelObj.transform, false);
            var ccRt = calcCard.AddComponent<RectTransform>();
            ccRt.sizeDelta = new Vector2(0f, 44f);
            var ccImg = calcCard.AddComponent<Image>();
            ccImg.color = new Color(0.10f, 0.14f, 0.22f, 1f);

            GameObject calcTxtObj = new GameObject("CalcText");
            calcTxtObj.transform.SetParent(calcCard.transform, false);
            var ctRt = calcTxtObj.AddComponent<RectTransform>();
            ctRt.anchorMin = Vector2.zero;
            ctRt.anchorMax = Vector2.one;
            ctRt.offsetMin = new Vector2(8f, 2f);
            ctRt.offsetMax = new Vector2(-8f, -2f);

            txtS13CalculationCard = calcTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS13CalculationCard.font = font;
            txtS13CalculationCard.fontSize = 9.5f;
            txtS13CalculationCard.alignment = TextAlignmentOptions.Center;

            slide13ControlsPanel = panelObj;

            var s13 = FindFirstObjectByType<Slide13_MinimaDatumStackerController>();
            UpdateSlide13UI(s13);
        }

        private Button CreateFacilityButton(Transform parent, string title, int facIndex, TMP_FontAsset font, out Image highlightBorder)
        {
            GameObject btnObj = new GameObject("Btn_Fac_" + facIndex);
            btnObj.transform.SetParent(parent, false);

            var bgImg = btnObj.AddComponent<Image>();
            bgImg.color = new Color(0.12f, 0.18f, 0.28f, 1f);

            var outline = btnObj.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.5f);
            outline.effectDistance = new Vector2(1f, -1f);

            highlightBorder = bgImg;

            var btn = btnObj.AddComponent<Button>();
            btn.interactable = true;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => OnSlide13FacilityClicked(facIndex));

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(btnObj.transform, false);
            var txtRt = txtObj.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(4f, 2f);
            txtRt.offsetMax = new Vector2(-4f, -2f);

            var tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = 9f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.text = $"<b>{title}</b>";

            return btn;
        }

        public void UpdateSlide13UI(Slide13_MinimaDatumStackerController s13)
        {
            if (s13 == null) s13 = FindFirstObjectByType<Slide13_MinimaDatumStackerController>();
            if (s13 == null) return;

            int activeIndex = (int)s13.ActiveFacility;

            for (int i = 0; i < 6; i++)
            {
                if (slide13FacilityButtonHighlights != null && i < slide13FacilityButtonHighlights.Length && slide13FacilityButtonHighlights[i] != null)
                {
                    slide13FacilityButtonHighlights[i].SetActive(i == activeIndex);
                }
            }

            if (txtS13ObstacleHeightVal != null)
            {
                txtS13ObstacleHeightVal.text = $"{s13.ObstacleHeightFt:F0} FT ({(s13.ObstacleHeightFt * 0.3048f):F0} M)";
            }

            if (txtS13GroundSpeedVal != null)
            {
                txtS13GroundSpeedVal.text = $"{s13.GroundSpeedKnots:F0} KT  |  ROD: {s13.RateOfDescentFtMin:F0} FT/MIN";
            }

            if (txtS13ThresholdDatumVal != null)
            {
                if (s13.IsThresholdDepressed)
                {
                    txtS13ThresholdDatumVal.text = "<b>DATUM:</b> THRESHOLD ELEV (438 FT) <i>[> 7 FT DEPRESSION ACTIVE]</i>";
                }
                else
                {
                    txtS13ThresholdDatumVal.text = "<b>DATUM:</b> AERODROME ELEVATION (450 FT) <i>[Click to test >7ft THR rule]</i>";
                }
            }

            if (txtS13CalculationCard != null)
            {
                string tagType = s13.IsPrecision ? "PRECISION (DA)" : "NON-PRECISION (MDA)";
                string levelInfo = s13.IsPrecision ? "<color=#10B981>CONTINUING 3° DESCENT</color>" : "<color=#F59E0B>LEVEL-OFF AT MDA FLOOR</color>";
                txtS13CalculationCard.text =
                    $"<b>{tagType}:</b> {s13.GovernedDhOrMdhFt:F0} FT AGL ({s13.FinalDaOrMdaFt:F0} FT MSL)\n" +
                    $"<size=8.5>OCH: {s13.OchFt:F0} FT (Obs {s13.ObstacleHeightFt:F0}' + MOC {s13.MocFt:F0}') | SysMin: {s13.SystemMinimumFt} FT | State: {levelInfo}</size>";
                txtS13CalculationCard.text = txtS13CalculationCard.text.Replace("(Fig 8.3)", "").Replace("Fig 8.3", "").Replace("(FIG 8.3)", "");
            }
        }

        public void OnSlide13FacilityClicked(int facIndex)
        {
            var s13 = FindFirstObjectByType<Slide13_MinimaDatumStackerController>();
            if (s13 != null)
            {
                s13.SelectFacility((Slide13Facility)facIndex);
            }
            UpdateSlide13UI(s13);
            UpdateFormulaText();
        }

        public void OnSlide13ObstacleHeightChanged(float val)
        {
            var s13 = FindFirstObjectByType<Slide13_MinimaDatumStackerController>();
            if (s13 != null)
            {
                s13.SetObstacleHeight(val);
            }
            UpdateSlide13UI(s13);
            UpdateFormulaText();
        }

        public void OnSlide13GroundSpeedChanged(float val)
        {
            var s13 = FindFirstObjectByType<Slide13_MinimaDatumStackerController>();
            if (s13 != null)
            {
                s13.SetGroundSpeed(val);
            }
            UpdateSlide13UI(s13);
            UpdateFormulaText();
        }

        public void OnSlide13ThresholdDatumToggled()
        {
            var s13 = FindFirstObjectByType<Slide13_MinimaDatumStackerController>();
            if (s13 != null)
            {
                s13.SetThresholdDepressed(!s13.IsThresholdDepressed);
            }
            UpdateSlide13UI(s13);
            UpdateFormulaText();
        }

        #endregion

        #region Slide 14 - Track Reversals & Procedure Turns UI

        public void EnsureSlide14UIExists()
        {
            if (slide14ControlsPanel != null) return;

            Transform parentTransform = null;
            if (slide13ControlsPanel != null) parentTransform = slide13ControlsPanel.transform.parent;
            else if (slide12ControlsPanel != null) parentTransform = slide12ControlsPanel.transform.parent;
            else if (slide11ControlsPanel != null) parentTransform = slide11ControlsPanel.transform.parent;
            else if (slide08ControlsPanel != null) parentTransform = slide08ControlsPanel.transform.parent;
            else if (tabContentLab != null)
            {
                var content = tabContentLab.transform.Find("Scroll View/Viewport/Content");
                parentTransform = content != null ? content : tabContentLab.transform;
            }

            if (parentTransform == null) return;

            var existing = parentTransform.Find("Slide14ControlsPanel");
            if (existing != null)
            {
                slide14ControlsPanel = existing.gameObject;
                SetPanelWidthTo300(slide14ControlsPanel);
                return;
            }

            GameObject panelObj = new GameObject("Slide14ControlsPanel");
            panelObj.transform.SetParent(parentTransform, false);

            RectTransform pRt = panelObj.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(0.5f, 1f);
            pRt.sizeDelta = new Vector2(300f, 380f);

            var le = panelObj.AddComponent<LayoutElement>();
            le.minWidth = 300f;
            le.preferredWidth = 300f;

            var vlg = panelObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = panelObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = labTitleText != null ? labTitleText.font : null;

            // 1. Header Label
            GameObject hdrObj = new GameObject("HeaderLabel14");
            hdrObj.transform.SetParent(panelObj.transform, false);
            var hdrTmp = hdrObj.AddComponent<TextMeshProUGUI>();
            if (font != null) hdrTmp.font = font;
            hdrTmp.fontSize = 11.5f;
            hdrTmp.fontStyle = FontStyles.Bold;
            hdrTmp.text = "<color=#38BDF8>TRACK REVERSALS & PROCEDURE TURNS (OXFORD CH 8)</color>";
            hdrTmp.alignment = TextAlignmentOptions.Center;

            // 2. Procedure Type Selection (2 rows of 2 buttons)
            string[] procLabels = new string[]
            {
                "45°/180° Turn",
                "80°/260° Turn",
                "Base Turn / Teardrop",
                "Racetrack Pattern"
            };

            for (int r = 0; r < 2; r++)
            {
                GameObject rowObj = new GameObject($"S14_ProcRow_{r}");
                rowObj.transform.SetParent(panelObj.transform, false);
                var rowRt = rowObj.AddComponent<RectTransform>();
                rowRt.sizeDelta = new Vector2(0f, 30f);

                var hlg = rowObj.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 4f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;

                for (int c = 0; c < 2; c++)
                {
                    int index = r * 2 + c;
                    btnS14Procedures[index] = CreateProcedureButton(rowObj.transform, procLabels[index], index, font, out imgS14ProcedureHighlights[index]);
                }
            }

            // 3. Category Selector Row (1 row of 2 buttons)
            GameObject catRowObj = new GameObject("S14_CatRow");
            catRowObj.transform.SetParent(panelObj.transform, false);
            var catRowRt = catRowObj.AddComponent<RectTransform>();
            catRowRt.sizeDelta = new Vector2(0f, 28f);

            var catHlg = catRowObj.AddComponent<HorizontalLayoutGroup>();
            catHlg.spacing = 4f;
            catHlg.childControlWidth = true;
            catHlg.childControlHeight = true;
            catHlg.childForceExpandWidth = true;
            catHlg.childForceExpandHeight = true;

            string[] catLabels = new string[] { "Cat A/B (1 min)", "Cat C/D/E (1 min 15s)" };
            for (int i = 0; i < 2; i++)
            {
                int catIdx = i;
                btnS14Categories[i] = CreateCategoryButton(catRowObj.transform, catLabels[i], catIdx, font, out imgS14CategoryHighlights[i]);
            }

            // 4. Flight Speed Slider
            if (sliderGroup1 != null)
            {
                GameObject spdGroup = Instantiate(sliderGroup1, panelObj.transform);
                spdGroup.name = "SliderGroup_S14_FlightSpeed";
                spdGroup.SetActive(true);

                TextMeshProUGUI[] tmps = spdGroup.GetComponentsInChildren<TextMeshProUGUI>();
                if (tmps.Length > 0) tmps[0].text = "FLIGHT SPEED (GROUNDSPEED / TAS)";
                if (tmps.Length > 1)
                {
                    txtS14SpeedVal = tmps[1];
                    txtS14SpeedVal.text = "150 KT";
                }

                sliderS14Speed = spdGroup.GetComponentInChildren<Slider>();
                if (sliderS14Speed != null)
                {
                    sliderS14Speed.minValue = 90f;
                    sliderS14Speed.maxValue = 220f;
                    sliderS14Speed.value = 150f;
                    sliderS14Speed.wholeNumbers = true;
                    sliderS14Speed.onValueChanged.RemoveAllListeners();
                    sliderS14Speed.onValueChanged.AddListener(OnSlide14SpeedChanged);
                }
            }

            // 5. Replay Procedure Button
            GameObject replayBtnObj = new GameObject("Btn_S14_Replay");
            replayBtnObj.transform.SetParent(panelObj.transform, false);
            var repRt = replayBtnObj.AddComponent<RectTransform>();
            repRt.sizeDelta = new Vector2(0f, 32f);

            imgS14ReplayBg = replayBtnObj.AddComponent<Image>();
            imgS14ReplayBg.color = new Color(0.12f, 0.18f, 0.28f, 1f);

            var repOutline = replayBtnObj.AddComponent<Outline>();
            repOutline.effectColor = new Color(0.2f, 0.6f, 0.9f, 0.4f);
            repOutline.effectDistance = new Vector2(1f, -1f);

            btnS14Replay = replayBtnObj.AddComponent<Button>();
            btnS14Replay.onClick.RemoveAllListeners();
            btnS14Replay.onClick.AddListener(OnSlide14ReplayClicked);

            GameObject rTxtObj = new GameObject("Text");
            rTxtObj.transform.SetParent(replayBtnObj.transform, false);
            var rtRt = rTxtObj.AddComponent<RectTransform>();
            rtRt.anchorMin = Vector2.zero;
            rtRt.anchorMax = Vector2.one;
            rtRt.offsetMin = new Vector2(6f, 2f);
            rtRt.offsetMax = new Vector2(-6f, -2f);

            var rTmp = rTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) rTmp.font = font;
            rTmp.fontSize = 10f;
            rTmp.alignment = TextAlignmentOptions.Center;
            rTmp.text = "<color=#38BDF8><b>&#x25B6; REPLAY PROCEDURE (OVERHEAD VOR)</b></color>";

            // 6. Live Telemetry Card
            GameObject calcCard = new GameObject("S14_TelemetryCard");
            calcCard.transform.SetParent(panelObj.transform, false);
            var ccRt = calcCard.AddComponent<RectTransform>();
            ccRt.sizeDelta = new Vector2(0f, 54f);
            var ccImg = calcCard.AddComponent<Image>();
            ccImg.color = new Color(0.10f, 0.14f, 0.22f, 1f);

            GameObject calcTxtObj = new GameObject("TelemetryText");
            calcTxtObj.transform.SetParent(calcCard.transform, false);
            var ctRt = calcTxtObj.AddComponent<RectTransform>();
            ctRt.anchorMin = Vector2.zero;
            ctRt.anchorMax = Vector2.one;
            ctRt.offsetMin = new Vector2(8f, 2f);
            ctRt.offsetMax = new Vector2(-8f, -2f);

            txtS14CalculationCard = calcTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS14CalculationCard.font = font;
            txtS14CalculationCard.fontSize = 9.5f;
            txtS14CalculationCard.alignment = TextAlignmentOptions.Center;

            slide14ControlsPanel = panelObj;

            var s14 = FindFirstObjectByType<Slide14_TrackReversalsController>();
            UpdateSlide14UI(s14);
        }

        private Button CreateProcedureButton(Transform parent, string title, int procIndex, TMP_FontAsset font, out Image highlightBorder)
        {
            GameObject btnObj = new GameObject("Btn_Proc_" + procIndex);
            btnObj.transform.SetParent(parent, false);

            var bgImg = btnObj.AddComponent<Image>();
            bgImg.color = new Color(0.12f, 0.18f, 0.28f, 1f);

            var outline = btnObj.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.5f);
            outline.effectDistance = new Vector2(1f, -1f);

            highlightBorder = bgImg;

            var btn = btnObj.AddComponent<Button>();
            btn.interactable = true;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => OnSlide14ProcedureClicked(procIndex));

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(btnObj.transform, false);
            var txtRt = txtObj.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(4f, 2f);
            txtRt.offsetMax = new Vector2(-4f, -2f);

            var tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = 9f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.text = $"<b>{title}</b>";

            return btn;
        }

        private Button CreateCategoryButton(Transform parent, string title, int catIndex, TMP_FontAsset font, out Image highlightBorder)
        {
            GameObject btnObj = new GameObject("Btn_Cat_" + catIndex);
            btnObj.transform.SetParent(parent, false);

            var bgImg = btnObj.AddComponent<Image>();
            bgImg.color = new Color(0.12f, 0.18f, 0.28f, 1f);

            var outline = btnObj.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.5f);
            outline.effectDistance = new Vector2(1f, -1f);

            highlightBorder = bgImg;

            var btn = btnObj.AddComponent<Button>();
            btn.interactable = true;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => OnSlide14CategoryClicked(catIndex));

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(btnObj.transform, false);
            var txtRt = txtObj.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(4f, 2f);
            txtRt.offsetMax = new Vector2(-4f, -2f);

            var tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = 9.5f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.text = $"<b>{title}</b>";

            return btn;
        }

        public void OnSlide14ProcedureClicked(int procIndex)
        {
            var s14 = FindFirstObjectByType<Slide14_TrackReversalsController>();
            if (s14 != null)
            {
                s14.SelectReversalType((Slide14ReversalType)procIndex);
            }
            UpdateSlide14UI(s14);
            UpdateFormulaText();

            // Play corresponding VO for Slide 13 procedure button (no overlapping)
            AudioClip clip = GetSlide13ProcedureClip(procIndex);
            if (clip != null)
            {
                PlayCustomVoiceOver(clip);
            }

            // Update left side text content (and VO transcript) for this procedure
            string procText = GetSlide13ProcedureText(procIndex);
            if (!string.IsNullOrEmpty(procText))
            {
                UpdateSlideText(procText);
            }
        }

        public void OnSlide14CategoryClicked(int catIndex)
        {
            var s14 = FindFirstObjectByType<Slide14_TrackReversalsController>();
            if (s14 != null)
            {
                s14.SelectCategory((Slide14AircraftCategory)catIndex);
            }
            UpdateSlide14UI(s14);
            UpdateFormulaText();
        }

        public void OnSlide14SpeedChanged(float val)
        {
            var s14 = FindFirstObjectByType<Slide14_TrackReversalsController>();
            if (s14 != null)
            {
                s14.SetFlightSpeedKnots(val);
            }
            UpdateSlide14UI(s14);
            UpdateFormulaText();
        }

        public void OnSlide14ReplayClicked()
        {
            var s14 = FindFirstObjectByType<Slide14_TrackReversalsController>();
            if (s14 != null)
            {
                s14.ReplayProcedure();
            }
            UpdateSlide14UI(s14);
        }

        public void UpdateSlide14UI(Slide14_TrackReversalsController s14)
        {
            int activeProc = s14 != null ? (int)s14.ActiveType : 0;
            int activeCat = s14 != null ? (int)s14.ActiveCategory : 0;
            float speedKt = s14 != null ? s14.FlightSpeedKnots : 150f;
            float heading = s14 != null ? s14.CurrentDisplayHeading : 0f;
            float altFt = s14 != null ? s14.CurrentAltitudeFeet : 3200f;
            string phase = s14 != null ? s14.CurrentPhaseDescription : "OVERHEAD VOR FACILITY";

            // Update procedure button highlights
            for (int i = 0; i < 4; i++)
            {
                if (slide14ProcedureButtonHighlights != null && i < slide14ProcedureButtonHighlights.Length && slide14ProcedureButtonHighlights[i] != null)
                {
                    slide14ProcedureButtonHighlights[i].SetActive(i == activeProc);
                }
            }

            // Update speed slider text (bank angle removed per Step 13)
            if (txtS14SpeedVal != null)
            {
                txtS14SpeedVal.text = $"{speedKt:F0} KT";
            }

            if (txtS14ActiveProcVal != null)
            {
                ApplyLiveReadingFontSize(txtS14ActiveProcVal);
                txtS14ActiveProcVal.text = $"<b>PHASE:</b> {phase}";
            }

            if (txtS14CalculationCard != null)
            {
                ApplyLiveReadingFontSize(txtS14CalculationCard);
                if (txtS14ActiveProcVal != null)
                {
                    txtS14CalculationCard.text = $"<b>ALT:</b> {altFt:F0} FT | <b>HDG:</b> {heading:000}°";
                }
                else
                {
                    txtS14CalculationCard.text = $"<b>PHASE:</b> {phase}\n<b>ALT:</b> {altFt:F0} FT | <b>HDG:</b> {heading:000}°";
                }
                txtS14CalculationCard.text = txtS14CalculationCard.text.Replace("(Fig 8.3)", "").Replace("Fig 8.3", "").Replace("(FIG 8.3)", "");
            }
        }

        #endregion

        #region Slide 15 - Missed Approach Segments UI

        public void EnsureSlide15UIExists()
        {
            if (slide15ControlsPanel != null) return;

            Transform parentTransform = null;
            if (slide14ControlsPanel != null) parentTransform = slide14ControlsPanel.transform.parent;
            else if (slide13ControlsPanel != null) parentTransform = slide13ControlsPanel.transform.parent;
            else if (slide12ControlsPanel != null) parentTransform = slide12ControlsPanel.transform.parent;
            else if (tabContentLab != null)
            {
                var content = tabContentLab.transform.Find("Scroll View/Viewport/Content");
                parentTransform = content != null ? content : tabContentLab.transform;
            }

            if (parentTransform == null) return;

            var existing = parentTransform.Find("Slide15ControlsPanel");
            if (existing != null)
            {
                slide15ControlsPanel = existing.gameObject;
                SetPanelWidthTo300(slide15ControlsPanel);
            SetPanelWidthTo300(slide16ControlsPanel);
                return;
            }

            GameObject panelObj = new GameObject("Slide15ControlsPanel");
            panelObj.transform.SetParent(parentTransform, false);

            RectTransform pRt = panelObj.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(0.5f, 1f);
            pRt.sizeDelta = new Vector2(300f, 380f);

            var le = panelObj.AddComponent<LayoutElement>();
            le.minWidth = 300f;
            le.preferredWidth = 300f;

            var vlg = panelObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = panelObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = labTitleText != null ? labTitleText.font : null;

            // 1. Header Label
            GameObject hdrObj = new GameObject("HeaderLabel15");
            hdrObj.transform.SetParent(panelObj.transform, false);
            var hdrTmp = hdrObj.AddComponent<TextMeshProUGUI>();
            if (font != null) hdrTmp.font = font;
            hdrTmp.fontSize = 11.5f;
            hdrTmp.fontStyle = FontStyles.Bold;
            hdrTmp.alignment = TextAlignmentOptions.Center;
            hdrTmp.text = "<b>MISSED APPROACH SEGMENTS & HAZARD</b>";
            hdrTmp.color = new Color(0.95f, 0.95f, 0.95f, 1f);

            // 2. Mode Selection Buttons
            // Button A: Fly to MAPt First (Legal & Safe)
            GameObject btnLegalObj = new GameObject("Btn_FlyToMAPt");
            btnLegalObj.transform.SetParent(panelObj.transform, false);
            var lRt = btnLegalObj.AddComponent<RectTransform>();
            lRt.sizeDelta = new Vector2(0f, 32f);
            imgS15FlyToMAPtBg = btnLegalObj.AddComponent<Image>();
            imgS15FlyToMAPtBg.color = new Color(0.01f, 0.52f, 0.78f, 1f); // Active cyan

            btnS15FlyToMAPt = btnLegalObj.AddComponent<Button>();
            btnS15FlyToMAPt.onClick.AddListener(() => OnSlide15ModeClicked(0));

            GameObject txtLegalObj = new GameObject("Text");
            txtLegalObj.transform.SetParent(btnLegalObj.transform, false);
            var txtLegalRt = txtLegalObj.AddComponent<RectTransform>();
            txtLegalRt.anchorMin = Vector2.zero;
            txtLegalRt.anchorMax = Vector2.one;
            var tmpLegal = txtLegalObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmpLegal.font = font;
            tmpLegal.fontSize = 9.5f;
            tmpLegal.alignment = TextAlignmentOptions.Center;
            tmpLegal.text = "<b>1. FLY TO MAPt FIRST (LEGAL & SAFE)</b>";

            // Button B: Turn Early at 2.5 NM (Hazard)
            GameObject btnHazardObj = new GameObject("Btn_TurnEarly");
            btnHazardObj.transform.SetParent(panelObj.transform, false);
            var hRt = btnHazardObj.AddComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(0f, 32f);
            imgS15TurnEarlyBg = btnHazardObj.AddComponent<Image>();
            imgS15TurnEarlyBg.color = new Color(0.12f, 0.18f, 0.28f, 1f);

            btnS15TurnEarly = btnHazardObj.AddComponent<Button>();
            btnS15TurnEarly.onClick.AddListener(() => OnSlide15ModeClicked(1));

            GameObject txtHazardObj = new GameObject("Text");
            txtHazardObj.transform.SetParent(btnHazardObj.transform, false);
            var txtHazardRt = txtHazardObj.AddComponent<RectTransform>();
            txtHazardRt.anchorMin = Vector2.zero;
            txtHazardRt.anchorMax = Vector2.one;
            var tmpHazard = txtHazardObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmpHazard.font = font;
            tmpHazard.fontSize = 9.5f;
            tmpHazard.alignment = TextAlignmentOptions.Center;
            tmpHazard.text = "<b>2. TURN EARLY AT 2.5 NM (HAZARD)</b>";

            // 3. Slider 1: Go-Around Distance
            if (sliderGroup1 != null)
            {
                GameObject gaDistGroup = Instantiate(sliderGroup1, panelObj.transform);
                gaDistGroup.name = "SliderGroupS15_Dist";
                gaDistGroup.SetActive(true);

                var lbl = gaDistGroup.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
                if (lbl != null) lbl.text = "Go-Around Distance to MAPt";

                sliderS15GoAroundDist = gaDistGroup.GetComponentInChildren<Slider>();
                txtS15GoAroundDistVal = gaDistGroup.transform.Find("Value")?.GetComponent<TextMeshProUGUI>();

                if (sliderS15GoAroundDist != null)
                {
                    sliderS15GoAroundDist.minValue = 0.5f;
                    sliderS15GoAroundDist.maxValue = 5.0f;
                    sliderS15GoAroundDist.value = 2.5f;
                    sliderS15GoAroundDist.onValueChanged.RemoveAllListeners();
                    sliderS15GoAroundDist.onValueChanged.AddListener(OnSlide15GoAroundDistChanged);
                }
            }

            // 4. Slider 2: Climb Gradient
            if (sliderGroup1 != null)
            {
                GameObject gradGroup = Instantiate(sliderGroup1, panelObj.transform);
                gradGroup.name = "SliderGroupS15_Gradient";
                gradGroup.SetActive(true);

                var lbl = gradGroup.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
                if (lbl != null) lbl.text = "Climb Gradient (%)";

                sliderS15ClimbGradient = gradGroup.GetComponentInChildren<Slider>();
                txtS15ClimbGradientVal = gradGroup.transform.Find("Value")?.GetComponent<TextMeshProUGUI>();

                if (sliderS15ClimbGradient != null)
                {
                    sliderS15ClimbGradient.minValue = 2.5f;
                    sliderS15ClimbGradient.maxValue = 7.0f;
                    sliderS15ClimbGradient.value = 3.5f;
                    sliderS15ClimbGradient.onValueChanged.RemoveAllListeners();
                    sliderS15ClimbGradient.onValueChanged.AddListener(OnSlide15ClimbGradientChanged);
                }
            }

            // 5. Telemetry & Phase Card
            GameObject calcCard = new GameObject("CalculationCard15");
            calcCard.transform.SetParent(panelObj.transform, false);
            var ccRt = calcCard.AddComponent<RectTransform>();
            ccRt.sizeDelta = new Vector2(0f, 75f);
            var ccImg = calcCard.AddComponent<Image>();
            ccImg.color = new Color(0.06f, 0.09f, 0.16f, 0.95f);
            var ccOutline = calcCard.AddComponent<Outline>();
            ccOutline.effectColor = new Color(0.18f, 0.35f, 0.55f, 0.5f);

            GameObject ccTxtObj = new GameObject("Text");
            ccTxtObj.transform.SetParent(calcCard.transform, false);
            var cctRt = ccTxtObj.AddComponent<RectTransform>();
            cctRt.anchorMin = Vector2.zero;
            cctRt.anchorMax = Vector2.one;
            cctRt.offsetMin = new Vector2(8f, 4f);
            cctRt.offsetMax = new Vector2(-8f, -4f);
            txtS15CalculationCard = ccTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS15CalculationCard.font = font;
            txtS15CalculationCard.fontSize = 8.5f;
            txtS15CalculationCard.lineSpacing = 2f;
            txtS15CalculationCard.color = Color.white;

            slide15ControlsPanel = panelObj;
        }

        public void OnSlide15ModeClicked(int modeIndex)
        {
            var s15 = FindFirstObjectByType<Slide15_MissedApproachSegmentsController>();
            Slide15Mode targetMode = (Slide15Mode)modeIndex;
            if (s15 != null)
            {
                s15.SetMode(targetMode);
                UpdateSlide15UI(s15.ActiveMode, s15.GoAroundDistNM, s15.ClimbGradientPercent);
            }
            else
            {
                UpdateSlide15UI(targetMode, modeIndex == 1 ? 2.5f : 0f, 2.5f);
            }
            UpdateFormulaText();

            if (targetMode == Slide15Mode.TurnEarlyAt2_5NM)
            {
                // Play dedicated VO for early turn
                AudioClip earlyClip = GetSlide14EarlyTurnClip();
                if (earlyClip != null)
                {
                    PlayCustomVoiceOver(earlyClip);
                }

                // Update text content box with the warning text
                string warningText = GetSlide14EarlyTurnText();
                UpdateSlideText(warningText);
            }
            else
            {
                // Restored standard Fly To MAPt First mode
                AudioClip initClip = GetSlide14InitialClip();
                if (initClip != null)
                {
                    PlayCustomVoiceOver(initClip);
                }

                string initText = GetSlide14InitialText();
                if (!string.IsNullOrEmpty(initText))
                {
                    UpdateSlideText(initText);
                }
            }
        }

        public void OnSlide15GoAroundDistChanged(float val)
        {
            var s15 = FindFirstObjectByType<Slide15_MissedApproachSegmentsController>();
            if (s15 != null)
            {
                s15.SetGoAroundDistance(val);
                UpdateSlide15UI(s15.ActiveMode, s15.GoAroundDistNM, s15.ClimbGradientPercent);
            }
            UpdateFormulaText();
        }

        public void OnSlide15ClimbGradientChanged(float val)
        {
            var s15 = FindFirstObjectByType<Slide15_MissedApproachSegmentsController>();
            if (s15 != null)
            {
                s15.SetClimbGradient(val);
                UpdateSlide15UI(s15.ActiveMode, s15.GoAroundDistNM, s15.ClimbGradientPercent);
            }
            UpdateFormulaText();
        }

        public void UpdateSlide15UI(Slide15Mode mode, float distNM, float gradientPercent)
        {
            if (btnS15FlyToMAPtHighlight != null) btnS15FlyToMAPtHighlight.SetActive(mode == Slide15Mode.FlyToMaptFirst);
            if (btnS15TurnEarlyHighlight != null) btnS15TurnEarlyHighlight.SetActive(mode == Slide15Mode.TurnEarlyAt2_5NM);

            if (txtS15GoAroundDistVal != null) txtS15GoAroundDistVal.text = $"{distNM:F1} NM before MAPt";
            if (txtS15ClimbGradientVal != null) txtS15ClimbGradientVal.text = $"{gradientPercent:F1}% ({gradientPercent * 60.76f:F0} FT/NM)";

            if (txtS15ModeVal != null && txtS15PhaseVal != null && txtS15CalculationCard != null)
            {
                ApplyLiveReadingFontSize(txtS15ModeVal);
                ApplyLiveReadingFontSize(txtS15PhaseVal);
                ApplyLiveReadingFontSize(txtS15CalculationCard);

                var s15 = FindFirstObjectByType<Slide15_MissedApproachSegmentsController>();
                string phaseStr = s15 != null ? s15.GetActivePhaseDescription() : "";

                if (mode == Slide15Mode.FlyToMaptFirst)
                {
                    txtS15ModeVal.text = "<b>MODE:</b> LEGAL MISSED APPROACH (ICAO DOC 8168)";
                    txtS15PhaseVal.text = $"<b>PHASE:</b> {phaseStr}";
                    txtS15CalculationCard.text = "Rule: Initial dip absorbed -> climb to 50m MOC";
                }
                else
                {
                    float targetAlt = s15 != null ? s15.BrisbaneTargetAltitude : 1800f;
                    string note = (s15 != null && s15.HasReachedObstacleStop)
                        ? "Stopped before impact"
                        : $"Warning: Obstacle collision ({targetAlt:F0}m MSL)!";

                    txtS15ModeVal.text = "<b>MODE:</b> HAZARDOUS EARLY TURN (TERRAIN THREAT)";
                    txtS15PhaseVal.text = $"<b>PHASE:</b> {phaseStr}";
                    txtS15CalculationCard.text = $"{note}";
                }
            }
            else if (txtS15CalculationCard != null)
            {
                ApplyLiveReadingFontSize(txtS15CalculationCard);
                var s15 = FindFirstObjectByType<Slide15_MissedApproachSegmentsController>();
                string phaseStr = s15 != null ? s15.GetActivePhaseDescription() : "";

                if (mode == Slide15Mode.FlyToMaptFirst)
                {
                    txtS15CalculationCard.text =
                        "<b>MODE: LEGAL MISSED APPROACH (ICAO DOC 8168)</b>\n" +
                        $"<b>PHASE:</b> {phaseStr}\n" +
                        "<size=8>Rule: Initial dip absorbed -> straight climb to 50m MOC -> straight climb-out.</size>";
                }
                else
                {
                    float targetAlt = s15 != null ? s15.BrisbaneTargetAltitude : 1800f;
                    string note = (s15 != null && s15.HasReachedObstacleStop)
                        ? "Aircraft stopped before impact to demonstrate fatal obstacle collision course."
                        : $"Warning: Direct collision trajectory with Wheel of Brisbane ({targetAlt:F0}m MSL)!";

                    txtS15CalculationCard.text =
                        "<b>MODE: HAZARDOUS EARLY TURN (TERRAIN THREAT)</b>\n" +
                        $"<b>PHASE:</b> {phaseStr}\n" +
                        $"<size=8>{note}</size>";
                }
            }
        }

        #endregion

        #region Slide 16 UI Implementation

        public void EnsureSlide16UIExists()
        {
            if (slide16ControlsPanel != null) return;

            Transform parentTransform = null;
            if (slide15ControlsPanel != null) parentTransform = slide15ControlsPanel.transform.parent;
            else if (slide14ControlsPanel != null) parentTransform = slide14ControlsPanel.transform.parent;
            else if (slide13ControlsPanel != null) parentTransform = slide13ControlsPanel.transform.parent;
            else if (tabContentLab != null)
            {
                var content = tabContentLab.transform.Find("Scroll View/Viewport/Content");
                parentTransform = content != null ? content : tabContentLab.transform;
            }

            if (parentTransform == null) return;

            var existing = parentTransform.Find("Slide16ControlsPanel");
            if (existing != null)
            {
                slide16ControlsPanel = existing.gameObject;
                SetPanelWidthTo300(slide16ControlsPanel);
                return;
            }

            GameObject panelObj = new GameObject("Slide16ControlsPanel");
            panelObj.transform.SetParent(parentTransform, false);

            RectTransform pRt = panelObj.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(0.5f, 1f);
            pRt.sizeDelta = new Vector2(300f, 400f);

            var le = panelObj.AddComponent<LayoutElement>();
            le.minWidth = 300f;
            le.preferredWidth = 300f;

            var vlg = panelObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = panelObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = labTitleText != null ? labTitleText.font : null;

            // 1. Header Label
            GameObject headerObj = new GameObject("Header");
            headerObj.transform.SetParent(panelObj.transform, false);
            var hRt = headerObj.AddComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(0f, 22f);
            var hTxt = headerObj.AddComponent<TextMeshProUGUI>();
            if (font != null) hTxt.font = font;
            hTxt.text = "<color=#38BDF8>FIG 8.29 RNAV BASIC-T & CAPABILITY</color>";
            hTxt.fontSize = 10.5f;
            hTxt.fontStyle = FontStyles.Bold;
            hTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // 2. Subheader: Minima Capability
            GameObject subMinObj = new GameObject("SubheaderMinima");
            subMinObj.transform.SetParent(panelObj.transform, false);
            var sMinRt = subMinObj.AddComponent<RectTransform>();
            sMinRt.sizeDelta = new Vector2(0f, 16f);
            var sMinTxt = subMinObj.AddComponent<TextMeshProUGUI>();
            if (font != null) sMinTxt.font = font;
            sMinTxt.text = "<color=#94A3B8><b>APPROACH MINIMA (3 CAPABILITIES):</b></color>";
            sMinTxt.fontSize = 9f;
            sMinTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // Row 1: 3 Minima Buttons (LPV, LNAV/VNAV, LNAV)
            GameObject rowMinObj = new GameObject("Row_MinimaButtons");
            rowMinObj.transform.SetParent(panelObj.transform, false);
            var rMinRt = rowMinObj.AddComponent<RectTransform>();
            rMinRt.sizeDelta = new Vector2(0f, 30f);
            var hlgMin = rowMinObj.AddComponent<HorizontalLayoutGroup>();
            hlgMin.spacing = 4f;
            hlgMin.childControlWidth = true;
            hlgMin.childControlHeight = true;
            hlgMin.childForceExpandWidth = true;
            hlgMin.childForceExpandHeight = true;

            // Minima Button 1: LPV (SBAS DA)
            GameObject btnLpvObj = new GameObject("Btn_LPV");
            btnLpvObj.transform.SetParent(rowMinObj.transform, false);
            imgS16LpvBg = btnLpvObj.AddComponent<Image>();
            imgS16LpvBg.color = new Color(0.06f, 0.73f, 0.51f, 1f); // Active green
            btnS16Lpv = btnLpvObj.AddComponent<Button>();
            GameObject tLpvObj = new GameObject("Text");
            tLpvObj.transform.SetParent(btnLpvObj.transform, false);
            var tLpvRt = tLpvObj.AddComponent<RectTransform>();
            tLpvRt.anchorMin = Vector2.zero;
            tLpvRt.anchorMax = Vector2.one;
            tLpvRt.offsetMin = Vector2.zero;
            tLpvRt.offsetMax = Vector2.zero;
            var tLpv = tLpvObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tLpv.font = font;
            tLpv.text = "LPV (SBAS DA)";
            tLpv.fontSize = 8.5f;
            tLpv.fontStyle = FontStyles.Bold;
            tLpv.alignment = TextAlignmentOptions.Center;
            tLpv.color = Color.white;
            btnS16Lpv.onClick.AddListener(() => OnSlide16MinimaClicked(0));

            // Minima Button 2: LNAV/VNAV
            GameObject btnLnavVnavObj = new GameObject("Btn_LNAV_VNAV");
            btnLnavVnavObj.transform.SetParent(rowMinObj.transform, false);
            imgS16LnavVnavBg = btnLnavVnavObj.AddComponent<Image>();
            imgS16LnavVnavBg.color = new Color(0.12f, 0.16f, 0.23f, 1f);
            btnS16LnavVnav = btnLnavVnavObj.AddComponent<Button>();
            GameObject tLvObj = new GameObject("Text");
            tLvObj.transform.SetParent(btnLnavVnavObj.transform, false);
            var tLvRt = tLvObj.AddComponent<RectTransform>();
            tLvRt.anchorMin = Vector2.zero;
            tLvRt.anchorMax = Vector2.one;
            tLvRt.offsetMin = Vector2.zero;
            tLvRt.offsetMax = Vector2.zero;
            var tLv = tLvObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tLv.font = font;
            tLv.text = "LNAV/VNAV";
            tLv.fontSize = 8.5f;
            tLv.fontStyle = FontStyles.Bold;
            tLv.alignment = TextAlignmentOptions.Center;
            tLv.color = Color.white;
            btnS16LnavVnav.onClick.AddListener(() => OnSlide16MinimaClicked(1));

            // Minima Button 3: LNAV (2D MDA)
            GameObject btnLnavObj = new GameObject("Btn_LNAV");
            btnLnavObj.transform.SetParent(rowMinObj.transform, false);
            imgS16LnavBg = btnLnavObj.AddComponent<Image>();
            imgS16LnavBg.color = new Color(0.12f, 0.16f, 0.23f, 1f);
            btnS16Lnav = btnLnavObj.AddComponent<Button>();
            GameObject tLnavObj = new GameObject("Text");
            tLnavObj.transform.SetParent(btnLnavObj.transform, false);
            var tLnavRt = tLnavObj.AddComponent<RectTransform>();
            tLnavRt.anchorMin = Vector2.zero;
            tLnavRt.anchorMax = Vector2.one;
            tLnavRt.offsetMin = Vector2.zero;
            tLnavRt.offsetMax = Vector2.zero;
            var tLnav = tLnavObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tLnav.font = font;
            tLnav.text = "LNAV (2D MDA)";
            tLnav.fontSize = 8.5f;
            tLnav.fontStyle = FontStyles.Bold;
            tLnav.alignment = TextAlignmentOptions.Center;
            tLnav.color = Color.white;
            btnS16Lnav.onClick.AddListener(() => OnSlide16MinimaClicked(2));

            // 3. Subheader: IAF Entry Fix
            GameObject subIafObj = new GameObject("SubheaderIAF");
            subIafObj.transform.SetParent(panelObj.transform, false);
            var sIafRt = subIafObj.AddComponent<RectTransform>();
            sIafRt.sizeDelta = new Vector2(0f, 16f);
            var sIafTxt = subIafObj.AddComponent<TextMeshProUGUI>();
            if (font != null) sIafTxt.font = font;
            sIafTxt.text = "<color=#94A3B8><b>IAF ENTRY FIX (CONSTELLATION):</b></color>";
            sIafTxt.fontSize = 9f;
            sIafTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // Row 2: 3 IAF Route Buttons (IAF Left, IAF Center, IAF Right)
            GameObject rowIafObj = new GameObject("Row_IAFButtons");
            rowIafObj.transform.SetParent(panelObj.transform, false);
            var rIafRt = rowIafObj.AddComponent<RectTransform>();
            rIafRt.sizeDelta = new Vector2(0f, 30f);
            var hlgIaf = rowIafObj.AddComponent<HorizontalLayoutGroup>();
            hlgIaf.spacing = 4f;
            hlgIaf.childControlWidth = true;
            hlgIaf.childControlHeight = true;
            hlgIaf.childForceExpandWidth = true;
            hlgIaf.childForceExpandHeight = true;

            // Button 1: IAF Left
            GameObject btnLeftObj = new GameObject("Btn_IAFLeft");
            btnLeftObj.transform.SetParent(rowIafObj.transform, false);
            imgS16LeftBg = btnLeftObj.AddComponent<Image>();
            imgS16LeftBg.color = new Color(0.12f, 0.18f, 0.28f, 1f);
            btnS16Left = btnLeftObj.AddComponent<Button>();
            GameObject b2TxtObj = new GameObject("Text");
            b2TxtObj.transform.SetParent(btnLeftObj.transform, false);
            var b2tRt = b2TxtObj.AddComponent<RectTransform>();
            b2tRt.anchorMin = Vector2.zero;
            b2tRt.anchorMax = Vector2.one;
            b2tRt.offsetMin = Vector2.zero;
            b2tRt.offsetMax = Vector2.zero;
            var b2Txt = b2TxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) b2Txt.font = font;
            b2Txt.text = "IAF Left";
            b2Txt.fontSize = 9f;
            b2Txt.fontStyle = FontStyles.Bold;
            b2Txt.alignment = TextAlignmentOptions.Center;
            b2Txt.color = Color.white;
            btnS16Left.onClick.AddListener(() => OnSlide16RouteClicked(1));

            // Button 2: IAF Center
            GameObject btnCenterObj = new GameObject("Btn_IAFCenter");
            btnCenterObj.transform.SetParent(rowIafObj.transform, false);
            imgS16CenterBg = btnCenterObj.AddComponent<Image>();
            imgS16CenterBg.color = new Color(0.12f, 0.18f, 0.28f, 1f);
            btnS16Center = btnCenterObj.AddComponent<Button>();
            GameObject b3TxtObj = new GameObject("Text");
            b3TxtObj.transform.SetParent(btnCenterObj.transform, false);
            var b3tRt = b3TxtObj.AddComponent<RectTransform>();
            b3tRt.anchorMin = Vector2.zero;
            b3tRt.anchorMax = Vector2.one;
            b3tRt.offsetMin = Vector2.zero;
            b3tRt.offsetMax = Vector2.zero;
            var b3Txt = b3TxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) b3Txt.font = font;
            b3Txt.text = "IAF Center";
            b3Txt.fontSize = 9f;
            b3Txt.fontStyle = FontStyles.Bold;
            b3Txt.alignment = TextAlignmentOptions.Center;
            b3Txt.color = Color.white;
            btnS16Center.onClick.AddListener(() => OnSlide16RouteClicked(2));

            // Button 3: IAF Right
            GameObject btnRightObj = new GameObject("Btn_IAFRight");
            btnRightObj.transform.SetParent(rowIafObj.transform, false);
            imgS16RightBg = btnRightObj.AddComponent<Image>();
            imgS16RightBg.color = new Color(0.01f, 0.52f, 0.78f, 1f);
            btnS16Right = btnRightObj.AddComponent<Button>();
            GameObject b1TxtObj = new GameObject("Text");
            b1TxtObj.transform.SetParent(btnRightObj.transform, false);
            var b1tRt = b1TxtObj.AddComponent<RectTransform>();
            b1tRt.anchorMin = Vector2.zero;
            b1tRt.anchorMax = Vector2.one;
            b1tRt.offsetMin = Vector2.zero;
            b1tRt.offsetMax = Vector2.zero;
            var b1Txt = b1TxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) b1Txt.font = font;
            b1Txt.text = "IAF Right";
            b1Txt.fontSize = 9f;
            b1Txt.fontStyle = FontStyles.Bold;
            b1Txt.alignment = TextAlignmentOptions.Center;
            b1Txt.color = Color.white;
            btnS16Right.onClick.AddListener(() => OnSlide16RouteClicked(0));

            // 4. Slider: Flight Speed
            if (sliderGroup1 != null)
            {
                GameObject spdGroup = Instantiate(sliderGroup1, panelObj.transform);
                spdGroup.name = "SliderGroupS16_Speed";
                spdGroup.SetActive(true);

                var lbl = spdGroup.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
                if (lbl != null) lbl.text = "Flight Traversal Speed";

                sliderS16Speed = spdGroup.GetComponentInChildren<Slider>();
                txtS16SpeedVal = spdGroup.transform.Find("Value")?.GetComponent<TextMeshProUGUI>();

                if (sliderS16Speed != null)
                {
                    sliderS16Speed.minValue = 100f;
                    sliderS16Speed.maxValue = 600f;
                    sliderS16Speed.value = 260f;
                    sliderS16Speed.onValueChanged.RemoveAllListeners();
                    sliderS16Speed.onValueChanged.AddListener(OnSlide16SpeedChanged);
                }
            }

            // 5. Telemetry Card
            GameObject calcCard = new GameObject("CalculationCard16");
            calcCard.transform.SetParent(panelObj.transform, false);
            var ccRt = calcCard.AddComponent<RectTransform>();
            ccRt.sizeDelta = new Vector2(0f, 90f);
            var ccImg = calcCard.AddComponent<Image>();
            ccImg.color = new Color(0.06f, 0.09f, 0.16f, 0.95f);
            var ccOutline = calcCard.AddComponent<Outline>();
            ccOutline.effectColor = new Color(0.18f, 0.35f, 0.55f, 0.5f);

            GameObject ccTxtObj = new GameObject("Text");
            ccTxtObj.transform.SetParent(calcCard.transform, false);
            var cctRt = ccTxtObj.AddComponent<RectTransform>();
            cctRt.anchorMin = Vector2.zero;
            cctRt.anchorMax = Vector2.one;
            cctRt.offsetMin = new Vector2(8f, 4f);
            cctRt.offsetMax = new Vector2(-8f, -4f);
            txtS16CalculationCard = ccTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) txtS16CalculationCard.font = font;
            txtS16CalculationCard.fontSize = 8.5f;
            txtS16CalculationCard.lineSpacing = 2f;
            txtS16CalculationCard.color = Color.white;

            slide16ControlsPanel = panelObj;
        }

        public void OnSlide16MinimaClicked(int minimaIndex)
        {
            var s16 = FindFirstObjectByType<Slide16_RNAVBasicTController>();
            if (s16 != null)
            {
                s16.SetMinimaMode(minimaIndex);
                UpdateSlide16UI(s16.ActiveRoute, s16.FlightSpeed, s16.ActiveMinimaMode);
            }
            UpdateFormulaText();
        }

        public void OnSlide16RouteClicked(int routeIndex)
        {
            var s16 = FindFirstObjectByType<Slide16_RNAVBasicTController>();
            if (s16 != null)
            {
                s16.SetRoute(routeIndex);
                UpdateSlide16UI(s16.ActiveRoute, s16.FlightSpeed, s16.ActiveMinimaMode);
            }
            UpdateFormulaText();
        }

        public void OnSlide16SpeedChanged(float val)
        {
            var s16 = FindFirstObjectByType<Slide16_RNAVBasicTController>();
            if (s16 != null)
            {
                s16.SetFlightSpeed(val);
                UpdateSlide16UI(s16.ActiveRoute, s16.FlightSpeed, s16.ActiveMinimaMode);
            }
            UpdateFormulaText();
        }

        public void UpdateSlide16UI(BasicTRoute route, float speed, RNAVMinimaMode minima)
        {
            var s16 = FindFirstObjectByType<Slide16_RNAVBasicTController>();
            if (s16 != null)
            {
                s16.UpdateScreenSpaceImages();
            }

            // Minima styling
            if (btnS16LpvHighlight != null) btnS16LpvHighlight.SetActive(minima == RNAVMinimaMode.LPV);
            if (btnS16LnavVnavHighlight != null) btnS16LnavVnavHighlight.SetActive(minima == RNAVMinimaMode.LNAV_VNAV);
            if (btnS16LnavHighlight != null) btnS16LnavHighlight.SetActive(minima == RNAVMinimaMode.LNAV);

            // Route styling
            if (btnS16LeftHighlight != null) btnS16LeftHighlight.SetActive(route == BasicTRoute.LeftTurnEntry);
            if (btnS16CenterHighlight != null) btnS16CenterHighlight.SetActive(route == BasicTRoute.CenterStraightIn);
            if (btnS16RightHighlight != null) btnS16RightHighlight.SetActive(route == BasicTRoute.RightTurnEntry);

            if (txtS16SpeedVal != null) txtS16SpeedVal.text = $"{speed:F0} U/S";

            if (txtS16RouteVal != null && txtS16MinimaVal != null && txtS16CalculationCard != null)
            {
                ApplyLiveReadingFontSize(txtS16RouteVal);
                ApplyLiveReadingFontSize(txtS16MinimaVal);
                ApplyLiveReadingFontSize(txtS16CalculationCard);

                if (s16 == null) s16 = FindFirstObjectByType<Slide16_RNAVBasicTController>();
                string phaseStr = s16 != null ? s16.GetActivePhaseDescription() : "";
                string rName = (route == BasicTRoute.RightTurnEntry)
                    ? "IAF-RIGHT (CURVE AHEAD)"
                    : (route == BasicTRoute.LeftTurnEntry ? "IAF-LEFT (MIRRORED CURVE)" : "IAF-CENTER (STRAIGHT-IN)");
                string minName = minima switch
                {
                    RNAVMinimaMode.LPV => "LPV (200 FT DA | SBAS)",
                    RNAVMinimaMode.LNAV_VNAV => "LNAV/VNAV (350 FT DA)",
                    RNAVMinimaMode.LNAV => "LNAV ONLY (480 FT MDA)",
                    _ => "LPV"
                };

                txtS16RouteVal.text = $"<b>ROUTE:</b> {rName}";
                txtS16MinimaVal.text = $"<b>MINIMA:</b> {minName}";
                txtS16CalculationCard.text = $"<b>PHASE:</b> {phaseStr}";
            }
            else if (txtS16CalculationCard != null)
            {
                ApplyLiveReadingFontSize(txtS16CalculationCard);
                if (s16 == null) s16 = FindFirstObjectByType<Slide16_RNAVBasicTController>();
                string phaseStr = s16 != null ? s16.GetActivePhaseDescription() : "";
                string rName = (route == BasicTRoute.RightTurnEntry)
                    ? "IAF-RIGHT (SLIDE 12 CURVE MOVED AHEAD)"
                    : (route == BasicTRoute.LeftTurnEntry ? "IAF-LEFT (MIRRORED CURVE MOVED AHEAD)" : "IAF-CENTER (STRAIGHT-IN)");
                string minName = minima switch
                {
                    RNAVMinimaMode.LPV => "LPV (200 FT DA | SBAS ANGULAR)",
                    RNAVMinimaMode.LNAV_VNAV => "LNAV/VNAV (350 FT DA | BARO-VNAV)",
                    RNAVMinimaMode.LNAV => "LNAV ONLY (480 FT MDA | 2D NPA)",
                    _ => "LPV"
                };

                txtS16CalculationCard.text =
                    $"<b>ROUTE:</b> {rName}\n" +
                    $"<b>MINIMA:</b> {minName}\n" +
                    $"<b>PHASE:</b> {phaseStr}\n" +
                    "<size=8>ICAO Doc 8168 Fig 8.29: 3 IAFs feed into IF -> FAF -> Runway 25R.</size>";
            }
        }

        public void UpdateSlide16UI(BasicTRoute route, float speed)
        {
            var s16 = FindFirstObjectByType<Slide16_RNAVBasicTController>();
            RNAVMinimaMode m = s16 != null ? s16.ActiveMinimaMode : RNAVMinimaMode.LPV;
            UpdateSlide16UI(route, speed, m);
        }

        #endregion

        private void Update()
        {
            UpdateLiveAnimState();
            SyncActiveSlideButtonTextColors();

            if (activeSceneData != null && activeSceneData.id == 10)
            {
                var s11 = FindFirstObjectByType<Slide11_StandardTerminalArrivalController>();
                if (s11 != null && s11.IsSlide11Active)
                {
                    if (!s11.IsPaused && sliderS11Progress != null)
                    {
                        sliderS11Progress.SetValueWithoutNotify(s11.StarProgress);
                    }
                    UpdateSlide11UI(s11.StarProgress);
                }
            }
            else if (activeSceneData != null && activeSceneData.id == 11)
            {
                var s12 = FindFirstObjectByType<Slide12_FiveApproachSegmentsController>();
                if (s12 != null && s12.IsSlide12Active)
                {
                    UpdateSlide12UI(s12.ActiveSegmentIndex);
                }
            }
            else if (activeSceneData != null && activeSceneData.id == 12)
            {
                var s13 = FindFirstObjectByType<Slide13_MinimaDatumStackerController>();
                if (s13 != null && s13.IsSlide13Active)
                {
                    UpdateSlide13UI(s13);
                }
            }
            else if (activeSceneData != null && activeSceneData.id == 13)
            {
                var s14 = FindFirstObjectByType<Slide14_TrackReversalsController>();
                if (s14 != null && s14.IsSlide14Active)
                {
                    UpdateSlide14UI(s14);
                }
            }
            else if (activeSceneData != null && activeSceneData.id == 14)
            {
                var s15 = FindFirstObjectByType<Slide15_MissedApproachSegmentsController>();
                if (s15 != null && s15.IsSlide15Active)
                {
                    UpdateSlide15UI(s15.ActiveMode, s15.GoAroundDistNM, s15.ClimbGradientPercent);
                }
            }
            else if (activeSceneData != null && activeSceneData.id == 15)
            {
                var s16 = FindFirstObjectByType<Slide16_RNAVBasicTController>();
                if (s16 != null && s16.IsSlide16Active)
                {
                    UpdateSlide16UI(s16.ActiveRoute, s16.FlightSpeed, s16.ActiveMinimaMode);
                }
            }
        }

        public void SwitchTab(int tabIndex)
        {
            activeTabIndex = tabIndex;
            if (tabContentLab != null) tabContentLab.SetActive(tabIndex == 0);
            if (tabContentVO != null) tabContentVO.SetActive(tabIndex == 1);
            if (tabContentCrew != null) tabContentCrew.SetActive(tabIndex == 2);
        }

        public void OnTogglePlayPauseClicked()
        {
            if (activeSceneData != null && activeSceneData.id == 2)
            {
                var s2 = FindFirstObjectByType<Slide02_StraightInAndMinimaController>();
                if (s2 != null)
                {
                    s2.TogglePause();
                    UpdatePlayPauseButtonState(s2.IsPaused);
                }
                return;
            }

            if (activeSceneData != null && activeSceneData.id == 3)
            {
                var s3 = FindFirstObjectByType<Slide03_SpeedCategoriesController>();
                if (s3 != null)
                {
                    s3.TogglePause();
                    UpdatePlayPauseButtonState(s3.IsPaused);
                }
                return;
            }

            if (activeSceneData != null && activeSceneData.id == 4)
            {
                var s4 = FindFirstObjectByType<Slide04_MinimumSectorAltitudeController>();
                if (s4 != null)
                {
                    s4.TogglePause();
                    UpdatePlayPauseButtonState(s4.IsPaused);
                }
                return;
            }

            if (activeSceneData != null && activeSceneData.id == 5)
            {
                var s5 = FindFirstObjectByType<Slide05_ILSGlideslopeController>();
                if (s5 != null)
                {
                    s5.TogglePause();
                    UpdatePlayPauseButtonState(s5.IsPaused);
                }
                return;
            }

            if (activeSceneData != null && activeSceneData.id == 7)
            {
                var s7 = FindFirstObjectByType<Slide07_CirclingApproachesController>();
                if (s7 != null)
                {
                    s7.TogglePause();
                    UpdatePlayPauseButtonState(s7.IsPaused);
                }
                return;
            }

            if (activeSceneData != null && activeSceneData.id == 8)
            {
                var s8 = FindFirstObjectByType<Slide08_ApproachBanController>();
                if (s8 != null)
                {
                    s8.TogglePause();
                    UpdatePlayPauseButtonState(s8.IsPaused);
                }
                return;
            }

            if (activeSceneData != null && activeSceneData.id == 9)
            {
                var s09 = FindFirstObjectByType<Slide09_ProcedureDesignCharacteristicsController>();
                if (s09 != null)
                {
                    s09.TogglePause();
                    UpdatePlayPauseButtonState(s09.IsPaused);
                }
                return;
            }

            if (activeSceneData != null && activeSceneData.id == 10)
            {
                var s11 = FindFirstObjectByType<Slide11_StandardTerminalArrivalController>();
                if (s11 != null)
                {
                    s11.TogglePause();
                    UpdatePlayPauseButtonState(s11.IsPaused);
                }
                return;
            }

            if (activeSceneData != null && activeSceneData.id == 11)
            {
                var s12 = FindFirstObjectByType<Slide12_FiveApproachSegmentsController>();
                if (s12 != null)
                {
                    s12.TogglePause();
                    UpdatePlayPauseButtonState(s12.IsPaused);
                }
                return;
            }

            if (activeSceneData != null && activeSceneData.id == 12)
            {
                var s13 = FindFirstObjectByType<Slide13_MinimaDatumStackerController>();
                if (s13 != null)
                {
                    s13.TogglePause();
                    UpdatePlayPauseButtonState(s13.IsPaused);
                }
                return;
            }

            if (activeSceneData != null && activeSceneData.id == 13)
            {
                var s14 = FindFirstObjectByType<Slide14_TrackReversalsController>();
                if (s14 != null)
                {
                    s14.TogglePause();
                    UpdatePlayPauseButtonState(s14.IsPaused);
                }
                return;
            }

            if (activeSceneData != null && activeSceneData.id == 14)
            {
                var s15 = FindFirstObjectByType<Slide15_MissedApproachSegmentsController>();
                if (s15 != null)
                {
                    s15.TogglePause();
                    UpdatePlayPauseButtonState(s15.IsPaused);
                }
                return;
            }

            if (activeSceneData != null && activeSceneData.id == 15)
            {
                var s16 = FindFirstObjectByType<Slide16_RNAVBasicTController>();
                if (s16 != null)
                {
                    s16.TogglePause();
                    UpdatePlayPauseButtonState(s16.IsPaused);
                }
                return;
            }

            if (activeSceneData != null && activeSceneData.id == 1)
            {
                var s1 = FindFirstObjectByType<Slide01_ProblemFramingController>();
                if (s1 != null)
                {
                    s1.TogglePause();
                    UpdatePlayPauseButtonState(s1.IsPaused);
                    return;
                }
            }

            // Fallback for slides without an animation controller (e.g. Slide 06) or missing controller
            bool currentlyPaused = (btnPlayPauseText != null && btnPlayPauseText.text == "RESUME");
            UpdatePlayPauseButtonState(!currentlyPaused);
        }

        public void UpdatePlayPauseButtonState(bool isPaused)
        {
            if (btnPlayPauseText != null)
            {
                btnPlayPauseText.text = isPaused ? "RESUME" : "PAUSE";
            }
            if (btnPlayPause != null)
            {
                btnPlayPause.image.color = isPaused ? new Color(0.12f, 0.45f, 0.25f, 1f) : new Color(0.25f, 0.15f, 0.35f, 1f);
            }
            if (imgCamPlayPauseHighlight != null)
            {
                imgCamPlayPauseHighlight.SetActive(isPaused);
            }

            if (voAudioSource != null)
            {
                if (isPaused)
                {
                    if (voAudioSource.isPlaying)
                    {
                        voAudioSource.Pause();
                        wasAudioPausedByButton = true;
                    }
                }
                else
                {
                    if (wasAudioPausedByButton)
                    {
                        voAudioSource.UnPause();
                        wasAudioPausedByButton = false;
                    }
                }
            }
        }

        public void EnsureVoiceAudioSource()
        {
            if (voAudioSource == null)
            {
                var go = GameObject.Find("Audio_Source") ?? GameObject.Find("audio_source") ?? GameObject.Find("AudioSource");
                if (go != null)
                {
                    voAudioSource = go.GetComponent<AudioSource>();
                    if (voAudioSource == null)
                    {
                        voAudioSource = go.AddComponent<AudioSource>();
                    }
                }
                if (voAudioSource == null)
                {
                    var allSources = Resources.FindObjectsOfTypeAll<AudioSource>();
                    foreach (var src in allSources)
                    {
                        if (src.gameObject.name.IndexOf("Audio_Source", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            voAudioSource = src;
                            break;
                        }
                    }
                }
                if (voAudioSource == null)
                {
                    voAudioSource = FindFirstObjectByType<AudioSource>();
                }
                if (voAudioSource == null)
                {
                    voAudioSource = gameObject.AddComponent<AudioSource>();
                }
            }

            if (voAudioSource != null)
            {
                voAudioSource.playOnAwake = false;
                voAudioSource.loop = false;
                voAudioSource.spatialBlend = 0f; // 2D flat narration audio
                voAudioSource.mute = false;
                if (voAudioSource.volume < 0.1f) voAudioSource.volume = 1f;
            }

            // Ensure an AudioListener is present in the scene so voice audio is heard through the speakers
            if (FindFirstObjectByType<AudioListener>() == null)
            {
                var mainCam = Camera.main;
                if (mainCam != null)
                {
                    mainCam.gameObject.AddComponent<AudioListener>();
                }
                else if (voAudioSource != null)
                {
                    voAudioSource.gameObject.AddComponent<AudioListener>();
                }
            }
        }

        public AudioClip LoadVoiceClipForSlide(int slideId)
        {
            if (slideVoiceClips != null && slideId >= 0 && slideId < slideVoiceClips.Length && slideVoiceClips[slideId] != null)
            {
                return slideVoiceClips[slideId];
            }

            AudioClip clip = null;

            if (slideId == 5) clip = voSlide05Initial ?? GetSlide05InitialClip();
            else if (slideId == 11) clip = voSlide11Initial ?? GetSlide11InitialClip();
            else if (slideId == 13) clip = voSlide13Initial ?? GetSlide13InitialClip();

#if UNITY_EDITOR
            if (clip == null)
            {
                string fileName = slideId == 5 ? "Slide05_initial.mp3" :
                                  slideId == 11 ? "Slide11-initial.mp3" :
                                  slideId == 13 ? "Slide13-initial.mp3" :
                                  $"Slide{slideId:D2}.mp3";
                clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Art/VO_FInal/Approach_Procedures_Final_VO/{fileName}");
            }
            if (clip == null)
            {
                clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Voice_clips/Slide{slideId:D2}.mp3");
            }
            if (clip == null)
            {
                clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Resources/Voice_clips/Slide{slideId:D2}.mp3");
            }
#endif

            if (clip == null)
            {
                string resName = slideId == 5 ? "Voice_clips/Slide05_initial" :
                                 slideId == 11 ? "Voice_clips/Slide11_initial" :
                                 slideId == 13 ? "Voice_clips/Slide13_initial" :
                                 $"Voice_clips/Slide{slideId:D2}";
                clip = Resources.Load<AudioClip>(resName);
            }
            if (clip == null)
            {
                clip = Resources.Load<AudioClip>($"Voice_clips/Slide{slideId:D2}");
            }
            if (clip == null)
            {
                clip = Resources.Load<AudioClip>($"Slide{slideId:D2}");
            }

            if (slideVoiceClips == null || slideVoiceClips.Length < 16)
            {
                System.Array.Resize(ref slideVoiceClips, 16);
            }
            if (clip != null && slideId >= 0 && slideId < slideVoiceClips.Length)
            {
                slideVoiceClips[slideId] = clip;
            }

            return clip;
        }

        public void EnsureAllVoiceClipsLoaded()
        {
            if (slideVoiceClips == null || slideVoiceClips.Length < 16)
            {
                slideVoiceClips = new AudioClip[16];
            }
            for (int i = 1; i <= 15; i++)
            {
                if (slideVoiceClips[i] == null)
                {
                    slideVoiceClips[i] = LoadVoiceClipForSlide(i);
                }
            }
        }

        public string GetSlideTextContent(int slideId, string fallback = null)
        {
            if (slideTextContents != null && slideId >= 0 && slideId < slideTextContents.Length)
            {
                if (!string.IsNullOrEmpty(slideTextContents[slideId]))
                {
                    return slideTextContents[slideId];
                }
            }
            return fallback;
        }

        [ContextMenu("Reload Default Text from Database")]
        public void ReloadDefaultTextFromDatabase()
        {
            var scenes = ATPL_CurriculumDatabase.GetScenes();
            if (slideTextContents == null || slideTextContents.Length < scenes.Count + 1)
            {
                slideTextContents = new string[scenes.Count + 1];
            }
            slideTextContents[0] = "";
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].id < slideTextContents.Length)
                {
                    slideTextContents[scenes[i].id] = scenes[i].theory;
                }
            }

            textSlide05Initial = "A Precision Approach gives both lateral and vertical guidance. The VHF Localizer guides laterally within \u00b12.5\u00b0 full-scale; the UHF Glideslope guides vertically on a 3\u00b0 nominal slope, \u00b10.7\u00b0 full-scale.";
            textSlide05RedGlideslope = "the red Glideslope flag drops and the approach immediately downgrades to a Non-Precision, Localizer-Only (2D) approach, flown to the higher published LOC-only MDA/H (system minimum \u2265 250 ft).";
            textSlide11Initial = "The 5 Segments of an Instrument Approach\nSelect a segment button below to inspect its operational task, altitude, airspeed, and obstacle clearance profile.";
            textSlide11IafToIf = "Initial Approach (IAF \u2192 IF): Leaves the en-route/arrival structure, aligns the aircraft toward the runway axis (via straight tracks, DME arcs, or procedure turns), and begins initial descent.";
            textSlide11IfToFaf = "Intermediate Approach (IF \u2192 FAF/FAP): Slows the aircraft, configures flaps and landing gear, and stabilizes on the final approach track before glidepath intercept.";
            textSlide11FafToMapt = "Final Approach (FAF/FAP \u2192 MAPt/Runway): Executes a stabilized descent aligned with the runway down to the DA/DH (precision/APV) or MDA/MDH (non-precision) to transition visually for landing.";
            textSlide11DhToHolding = "Missed Approach (MAPt or DA/DH \u2192 Holding Fix): Initiates an immediate climb along a protected track away from obstacles if visual references are not acquired or a safe landing cannot be made.";
            textSlide13Initial = "Arriving over a single facility without an omnidirectional/DME arc IAF, you fly a Track Reversal at 25\u00b0 bank (Rate 1 = 3\u00b0/sec).";
            textSlide13Turn45 = "45\u00b0/180\u00b0 Procedure Turn: turn 45\u00b0 off the outbound track for 1 min or 1 min 15 sec then turn 180\u00b0 the opposite way to intercept inbound.";
            textSlide13Turn80 = "80\u00b0/260\u00b0 Procedure Turn: turn 80\u00b0 off outbound, after establishing the required heading then immediately reverse 260\u00b0 onto inbound";
            textSlide13Base = "Base Turn / Teardrop: diverging outbound track, then turn inbound.";
            textSlide13Racetrack = "Racetrack: holding-shaped oval with a 1\u20133 min outbound leg.";
            textSlide15Lpv = "LPV (Localizer Performance with Vertical Guidance): Uses SBAS satellite augmentation to provide precision-like angular lateral and vertical guidance down to a Decision Altitude (DA) of 200 ft, with course sensitivity narrowing as you approach the runway.";
            textSlide15LnavVnav = "LNAV/VNAV (Approach with Vertical Guidance \u2014 APV): Combines 2D lateral GNSS guidance with barometric vertical navigation (Baro-VNAV) to fly a stabilized 3\u00b0 glidepath down to a Decision Altitude (DA) of 350 ft, subject to cold-temperature corrections.";
            textSlide15Lnav = "LNAV (2D Non-Precision Approach): Provides lateral GNSS guidance only with no vertical glidepath, flown to a Minimum Descent Altitude (MDA) hard floor of 480 ft where the crew must level off or go around if visual references are not acquired.";
        }

        public void UpdateSlideText(string newText)
        {
            if (string.IsNullOrEmpty(newText)) return;
            if (activeSceneData != null)
            {
                activeSceneData.theory = newText;
                activeSceneData.voScript = newText;
            }
            if (txtIntroTheory != null) txtIntroTheory.text = newText;
            SyncGuideExplanationVoText(newText);
            if (voTranscriptText != null) voTranscriptText.text = newText;
            if (labFormulaText != null && activeSceneData != null && string.IsNullOrEmpty(activeSceneData.formulaTemplate))
            {
                labFormulaText.text = newText;
            }
        }

        private void SyncGuideExplanationVoText(string voText)
        {
            currentVoExplanationText = voText ?? string.Empty;

            Transform viewport = null;
            if (guideExplanationText == null)
            {
                var canvasScreenSpace = GameObject.Find("Canvas Screen Space");
                if (canvasScreenSpace != null)
                {
                    foreach (var t in canvasScreenSpace.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name == "ExplanationScrollViewport")
                        {
                            viewport = t;
                            break;
                        }
                    }
                }
                if (viewport == null)
                {
                    var vpObj = FindSceneObjectByNames("ExplanationScrollViewport", "ExplanationScrollViewport");
                    if (vpObj != null) viewport = vpObj.transform;
                }

                if (viewport != null)
                {
                    foreach (var t in viewport.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name == "GuideExplanation")
                        {
                            guideExplanationText = t.GetComponent<TMP_Text>();
                            if (guideExplanationText != null) break;
                        }
                    }
                }

                if (guideExplanationText == null)
                {
                    var geObj = FindSceneObjectByNames("GuideExplanation", "GuideExplanation");
                    if (geObj != null) guideExplanationText = geObj.GetComponent<TMP_Text>();
                }
            }
            else if (guideExplanationText.transform.parent != null && guideExplanationText.transform.parent.name == "ExplanationScrollViewport")
            {
                viewport = guideExplanationText.transform.parent;
            }

            if (guideExplanationText == null) return;

            int activeId = activeSceneData != null ? activeSceneData.id : 1;
            guideExplanationText.text = isAboutTabActive ? GetSlideAboutDefinition(activeId) : currentVoExplanationText;

            // Ensure GuideExplanation grows vertically inside ExplanationScrollViewport so ScrollRect can scroll long text
            RectTransform geRect = guideExplanationText.rectTransform;
            if (geRect != null)
            {
                var csf = guideExplanationText.GetComponent<ContentSizeFitter>();
                if (csf == null)
                {
                    csf = guideExplanationText.gameObject.AddComponent<ContentSizeFitter>();
                    csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                    csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                }
                LayoutRebuilder.ForceRebuildLayoutImmediate(geRect);
                if (geRect.parent is RectTransform parentRect)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(parentRect);
                }
            }

            ScrollRect sr = guideExplanationText.GetComponentInParent<ScrollRect>(true);
            if (sr == null && viewport != null)
            {
                sr = viewport.gameObject.GetComponent<ScrollRect>();
                if (sr == null)
                {
                    sr = viewport.gameObject.AddComponent<ScrollRect>();
                }
                if (sr != null && sr.viewport == null)
                {
                    sr.viewport = viewport as RectTransform;
                }
            }
            if (sr != null)
            {
                if (sr.content == null) sr.content = geRect;
                sr.vertical = true;
                sr.horizontal = false;
                sr.movementType = ScrollRect.MovementType.Clamped;
                sr.inertia = true;
                sr.scrollSensitivity = 35f;
                if (sr.gameObject.activeInHierarchy)
                {
                    sr.verticalNormalizedPosition = 1f;
                }
            }
        }

        private string GetSlideAboutDefinition(int slideId)
        {
            int idx = slideId - 1;
            if (slideAboutDefinitions != null && idx >= 0 && idx < slideAboutDefinitions.Length && !string.IsNullOrEmpty(slideAboutDefinitions[idx]))
            {
                return slideAboutDefinitions[idx];
            }
            return currentVoExplanationText;
        }

        public void SelectVoTab(bool showAbout)
        {
            isAboutTabActive = showAbout;
            UpdateVoTabVisuals();
            SyncGuideExplanationVoText(currentVoExplanationText);
        }

        private void UpdateVoTabVisuals()
        {
            ApplyTabVisual(tabExplanationButton, !isAboutTabActive);
            ApplyTabVisual(tabAboutButton, isAboutTabActive);

            if (tabExplanationButton != null)
            {
                Transform expUnderline = tabExplanationButton.transform.Find("Underline");
                if (expUnderline != null) expUnderline.gameObject.SetActive(!isAboutTabActive);

                Transform defUnderline = tabExplanationButton.transform.Find("Underline (1)");
                if (defUnderline == null && tabAboutButton != null)
                {
                    defUnderline = tabAboutButton.transform.Find("Underline");
                }
                if (defUnderline != null) defUnderline.gameObject.SetActive(isAboutTabActive);
            }
        }

        private static void ApplyTabVisual(Button btn, bool active)
        {
            if (btn == null) return;
            var img = btn.GetComponent<Image>();
            if (img != null)
            {
                Color c = img.color;
                c.a = active ? 1f : 0.45f;
                img.color = c;
            }
            var lbl = btn.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null)
            {
                lbl.color = active ? Color.white : new Color(0.7f, 0.75f, 0.82f, 0.75f);
            }
        }

        private void EnsureYellowModuleUIActive()
        {
            GameObject canvasScreenSpace = GameObject.Find("Canvas Screen Space");
            if (canvasScreenSpace == null) return;

            Transform yellowModule = canvasScreenSpace.transform.Find("ModuleUI");
            if (yellowModule == null)
            {
                var root = canvasScreenSpace.GetComponentInChildren<MHCockpit.ModuleUI.ModuleUIRoot>(true);
                if (root != null) yellowModule = root.transform;
            }
            if (yellowModule == null) return;

            if (!yellowModule.gameObject.activeSelf)
            {
                yellowModule.gameObject.SetActive(true);
            }

            GameObject legacyCanvas = GameObject.Find("ModuleUI Canvas");
            if (legacyCanvas != null && legacyCanvas.activeSelf)
            {
                legacyCanvas.SetActive(false);
            }
        }

        private void AutoBindVoButtonAndPanel()
        {
            GameObject canvasScreenSpace = GameObject.Find("Canvas Screen Space");

            if (voToggleButton == null)
            {
                var btnObj = FindChildInRootOrScene(canvasScreenSpace, "VOBtn");
                if (btnObj != null) voToggleButton = btnObj.GetComponent<Button>();
            }

            if (voTextPanelRoot == null)
            {
                var viewportObj = FindChildInRootOrScene(canvasScreenSpace, "ExplanationScrollViewport");
                if (viewportObj != null && viewportObj.transform.parent != null)
                {
                    voTextPanelRoot = viewportObj.transform.parent.gameObject;
                }
            }

            if (liveAnimAnimator == null)
            {
                var liveObj = FindChildInRootOrScene(canvasScreenSpace, "Live_anim");
                if (liveObj != null) liveAnimAnimator = liveObj.GetComponent<Animator>();
            }

            GameObject tabSearchRoot = voTextPanelRoot != null ? voTextPanelRoot : canvasScreenSpace;
            if (tabExplanationButton == null)
            {
                var expTabObj = FindChildInRootOrScene(tabSearchRoot, "Tab_Explanation");
                if (expTabObj != null) tabExplanationButton = expTabObj.GetComponent<Button>();
            }
            if (tabAboutButton == null)
            {
                var aboutTabObj = FindChildInRootOrScene(tabSearchRoot, "Tab_About");
                if (aboutTabObj != null) tabAboutButton = aboutTabObj.GetComponent<Button>();
            }

            if (tabExplanationButton != null)
            {
                tabExplanationButton.onClick.RemoveAllListeners();
                tabExplanationButton.onClick.AddListener(() => SelectVoTab(false));
            }
            if (tabAboutButton != null)
            {
                tabAboutButton.onClick.RemoveAllListeners();
                tabAboutButton.onClick.AddListener(() => SelectVoTab(true));
            }
            isAboutTabActive = false;
            UpdateVoTabVisuals();

            if (voToggleButton != null)
            {
                voToggleButtonRect = voToggleButton.GetComponent<RectTransform>();
                voToggleButton.onClick.RemoveListener(ToggleVoPanel);
                voToggleButton.onClick.AddListener(ToggleVoPanel);
                CacheVoToggleButtonLabels();
            }

            if (voTextPanelRoot != null)
            {
                voTextPanelRect = voTextPanelRoot.GetComponent<RectTransform>();
                voTextPanelCanvasGroup = voTextPanelRoot.GetComponent<CanvasGroup>();
                if (voTextPanelCanvasGroup == null) voTextPanelCanvasGroup = voTextPanelRoot.AddComponent<CanvasGroup>();
            }

            if (!hasCachedVoPositions && voToggleButtonRect != null && voTextPanelRect != null)
            {
                voToggleButtonOriginalPos = voToggleButtonRect.anchoredPosition;
                voTextPanelOpenPos = voTextPanelRect.anchoredPosition;
                hasCachedVoPositions = true;
            }

            // Start open as requested
            isVoPanelOpen = true;
            SetVoPanelOpen(true, immediate: true);
            UpdateLiveAnimState();
        }

        private GameObject FindChildInRootOrScene(GameObject root, string targetName)
        {
            if (root != null)
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == targetName) return t.gameObject;
                }
            }
            return FindSceneObjectByNames(targetName, targetName);
        }

        public void ToggleVoPanel()
        {
            SetVoPanelOpen(!isVoPanelOpen, immediate: false);
        }

        private GameObject voBtnDefaultTextObj;
        private GameObject voBtnHideExpTextObj;

        private void CacheVoToggleButtonLabels()
        {
            if (voToggleButton == null) return;
            for (int i = 0; i < voToggleButton.transform.childCount; i++)
            {
                Transform child = voToggleButton.transform.GetChild(i);
                if (child == null) continue;
                if (string.Equals(child.name, "Hide exp", StringComparison.OrdinalIgnoreCase))
                {
                    voBtnHideExpTextObj = child.gameObject;
                }
                else if (voBtnDefaultTextObj == null && child.GetComponent<TMP_Text>() != null)
                {
                    voBtnDefaultTextObj = child.gameObject;
                }
            }
        }

        private void UpdateVoToggleButtonLabel(bool isOpen)
        {
            if (voBtnHideExpTextObj == null && voBtnDefaultTextObj == null)
            {
                CacheVoToggleButtonLabels();
            }
            if (voBtnHideExpTextObj != null) voBtnHideExpTextObj.SetActive(isOpen);
            if (voBtnDefaultTextObj != null) voBtnDefaultTextObj.SetActive(!isOpen);
        }

        public void SetVoPanelOpen(bool open, bool immediate = false)
        {
            isVoPanelOpen = open;
            UpdateVoToggleButtonLabel(open);
            if (voTextPanelRoot == null || voTextPanelRect == null || voToggleButtonRect == null) return;

            if (voPanelAnimCoroutine != null)
            {
                StopCoroutine(voPanelAnimCoroutine);
                voPanelAnimCoroutine = null;
            }

            if (immediate || !gameObject.activeInHierarchy)
            {
                voTextPanelRoot.SetActive(open);
                voTextPanelRect.anchoredPosition = open ? voTextPanelOpenPos : (voTextPanelOpenPos + new Vector2(0f, -28f));
                voTextPanelRect.localScale = open ? Vector3.one : new Vector3(0.96f, 0.96f, 1f);
                if (voTextPanelCanvasGroup != null)
                {
                    voTextPanelCanvasGroup.alpha = open ? 1f : 0f;
                    voTextPanelCanvasGroup.interactable = open;
                    voTextPanelCanvasGroup.blocksRaycasts = open;
                }
                voToggleButtonRect.anchoredPosition = open ? ComputeVoButtonOpenPos() : voToggleButtonOriginalPos;
                return;
            }

            voPanelAnimCoroutine = StartCoroutine(AnimateVoPanelRoutine(open));
        }

        private Vector2 ComputeVoButtonOpenPos()
        {
            if (voToggleButtonRect == null || voTextPanelRect == null || voToggleButtonRect.parent == null)
                return voToggleButtonOriginalPos;

            Vector3[] panelCorners = new Vector3[4];
            voTextPanelRect.GetWorldCorners(panelCorners);
            // Temporarily evaluate panel top at its open anchoredPosition
            Vector2 prevPanelPos = voTextPanelRect.anchoredPosition;
            Vector3 prevPanelScale = voTextPanelRect.localScale;
            voTextPanelRect.anchoredPosition = voTextPanelOpenPos;
            voTextPanelRect.localScale = Vector3.one;
            voTextPanelRect.GetWorldCorners(panelCorners);
            voTextPanelRect.anchoredPosition = prevPanelPos;
            voTextPanelRect.localScale = prevPanelScale;

            Vector3[] btnCorners = new Vector3[4];
            Vector2 prevBtnPos = voToggleButtonRect.anchoredPosition;
            voToggleButtonRect.anchoredPosition = voToggleButtonOriginalPos;
            voToggleButtonRect.GetWorldCorners(btnCorners);
            voToggleButtonRect.anchoredPosition = prevBtnPos;

            Transform parentTr = voToggleButtonRect.parent;
            float panelTopLocalY = parentTr.InverseTransformPoint(panelCorners[1]).y;
            float btnBottomLocalY = parentTr.InverseTransformPoint(btnCorners[0]).y;
            float deltaY = (panelTopLocalY + voPanelGapAbovePanel) - btnBottomLocalY;
            return voToggleButtonOriginalPos + new Vector2(0f, deltaY);
        }

        private System.Collections.IEnumerator AnimateVoPanelRoutine(bool open)
        {
            if (open && !voTextPanelRoot.activeSelf)
            {
                voTextPanelRoot.SetActive(true);
            }

            if (voTextPanelCanvasGroup != null)
            {
                voTextPanelCanvasGroup.interactable = open;
                voTextPanelCanvasGroup.blocksRaycasts = open;
            }

            float duration = Mathf.Max(0.08f, voPanelAnimDuration);
            float elapsed = 0f;

            Vector2 startPanelPos = open ? (voTextPanelOpenPos + new Vector2(0f, -28f)) : voTextPanelRect.anchoredPosition;
            Vector2 endPanelPos = open ? voTextPanelOpenPos : (voTextPanelOpenPos + new Vector2(0f, -28f));

            Vector3 startScale = open ? new Vector3(0.96f, 0.96f, 1f) : voTextPanelRect.localScale;
            Vector3 endScale = open ? Vector3.one : new Vector3(0.96f, 0.96f, 1f);

            float startAlpha = voTextPanelCanvasGroup != null ? (open ? 0f : voTextPanelCanvasGroup.alpha) : (open ? 0f : 1f);
            float endAlpha = open ? 1f : 0f;

            Vector2 startBtnPos = voToggleButtonRect.anchoredPosition;
            Vector2 endBtnPos = open ? ComputeVoButtonOpenPos() : voToggleButtonOriginalPos;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                // Smooth cubic ease-out for crisp UI motion
                float ease = 1f - Mathf.Pow(1f - u, 3f);

                voTextPanelRect.anchoredPosition = Vector2.LerpUnclamped(startPanelPos, endPanelPos, ease);
                voTextPanelRect.localScale = Vector3.LerpUnclamped(startScale, endScale, ease);
                if (voTextPanelCanvasGroup != null)
                {
                    voTextPanelCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, ease);
                }
                voToggleButtonRect.anchoredPosition = Vector2.LerpUnclamped(startBtnPos, endBtnPos, ease);
                yield return null;
            }

            voTextPanelRect.anchoredPosition = endPanelPos;
            voTextPanelRect.localScale = endScale;
            if (voTextPanelCanvasGroup != null) voTextPanelCanvasGroup.alpha = endAlpha;
            voToggleButtonRect.anchoredPosition = endBtnPos;

            if (!open)
            {
                voTextPanelRoot.SetActive(false);
            }
            voPanelAnimCoroutine = null;
        }

        private void UpdateLiveAnimState()
        {
            if (liveAnimAnimator == null)
            {
                var liveObj = FindChildInRootOrScene(GameObject.Find("Canvas Screen Space"), "Live_anim");
                if (liveObj != null) liveAnimAnimator = liveObj.GetComponent<Animator>();
            }
            if (liveAnimAnimator == null) return;

            bool isVoPlaying = voAudioSource != null && voAudioSource.isPlaying;
            float targetSpeed = isVoPlaying ? 1f : 0f;
            if (!Mathf.Approximately(liveAnimAnimator.speed, targetSpeed))
            {
                liveAnimAnimator.speed = targetSpeed;
            }
        }

        private void AutoBindBottomLearningPanel()
        {
            GameObject canvasScreenSpace = GameObject.Find("Canvas Screen Space");
            if (bottomLearningPanel == null)
            {
                bottomLearningPanel = FindChildInRootOrScene(canvasScreenSpace, "BottomLearningPanel");
            }

            if (bottomLearningPanel != null)
            {
                bottomLearningPanel.SetActive(true);

                if (txtBottomStepTitle == null)
                {
                    var stObj = FindChildInRootOrScene(bottomLearningPanel, "StepTitle");
                    if (stObj != null) txtBottomStepTitle = stObj.GetComponent<TMP_Text>();
                }
                if (txtBottomTaskDescription == null)
                {
                    var tdObj = FindChildInRootOrScene(bottomLearningPanel, "TaskDescription");
                    if (tdObj != null) txtBottomTaskDescription = tdObj.GetComponent<TMP_Text>();
                }
            }
        }

        private void UpdateBottomLearningPanel(ATPLSceneData scene)
        {
            AutoBindBottomLearningPanel();
            if (bottomLearningPanel != null && !bottomLearningPanel.activeSelf)
            {
                bottomLearningPanel.SetActive(true);
            }
            if (scene == null) return;

            if (txtBottomStepTitle != null)
            {
                txtBottomStepTitle.text = StripParenthesesFromTitle(scene.title);
            }
            if (txtBottomTaskDescription != null)
            {
                txtBottomTaskDescription.text = GetSlideTaskDescription(scene.id, scene.theory);
            }
        }

        private static string StripParenthesesFromTitle(string rawTitle)
        {
            if (string.IsNullOrEmpty(rawTitle)) return string.Empty;
            string cleaned = System.Text.RegularExpressions.Regex.Replace(rawTitle, @"\s*\([^)]*\)", string.Empty).Trim();
            return string.IsNullOrEmpty(cleaned) ? rawTitle.Trim() : cleaned;
        }

        private string GetSlideTaskDescription(int slideId, string fallback)
        {
            int idx = slideId - 1;
            if (slideTaskDescriptions != null && idx >= 0 && idx < slideTaskDescriptions.Length && !string.IsNullOrEmpty(slideTaskDescriptions[idx]))
            {
                // the text saved in the scene still asks for an RVR check at DA/DH
                return slideTaskDescriptions[idx].Replace("check RVR Minima at the DA/DH Gate", "answer whether you can see the runway at the DA/DH Gate");
            }
            switch (slideId)
            {
                case 1: return "Click the 4 scenario buttons (Clear View, Fog View, Night View, Parallel Runways) to observe how low-visibility and night cues affect approach framing.";
                case 2: return "Switch between DA (Precision) and MDA (Non-Precision) modes, and drag the Track Offset Angle and Point 3 sliders to inspect Straight-In vs Circling limits.";
                case 3: return "Click each Aircraft Speed Category button (Cat A through Cat E) to compare approach speeds (Vat), turn radii, and protected airspace widths.";
                case 4: return "Select each MSA Sector button to inspect the controlling obstacle, 1,000 ft MOC buffer, and protected entry racetrack.";
                case 5: return "Drag the Localizer and Glideslope sliders to displace the aircraft/path, click Centerline to re-align, or click Trigger GS Out to simulate Glideslope Failure.";
                case 6: return "Click each ILS Category button (CAT I, CAT II, CAT IIIA, CAT IIIB, CAT IIIC) to compare Decision Height (DH), RVR minima, and runway lighting.";
                case 7: return "Click Direct VOR, Circle South, and Lost Visual to observe straight-in landing, visual circling, and missed approach on loss of visual contact.";
                case 8: return "Wait for the pause at the 1,000 ft Gate, adjust Altitude & RVR, click Play Out, then at the DA/DH Gate answer whether you can see the runway.";
                case 9: return "Drag the Obstacle Lateral Offset slider to move the tower between Primary (100% MOC) and Secondary (tapered MOC) areas, and orbit/zoom in Side View.";
                case 10: return "Drag the STAR Progress slider (or watch the flight) to step through LOREL, BEXIL, KOPOR, and IAF DELTA where the STAR terminates.";
                case 11: return "Click Initial, Intermediate, Final, and Missed Approach buttons to inspect each segment's protected airspace and flight profile.";
                case 12: return "Switch between Precision and Non-Precision modes and adjust the OCH slider to see whether OCH or System Minima governs the final DA/DH or MDA/MDH.";
                case 13: return "Click 45°/180°, 80°/260°, Base Turn, and Racetrack buttons to compare procedure turn geometry, live heading, and runway rollout.";
                case 14: return "Switch between Standard Missed Approach (3 Phases) and Early Turn Hazard to compare safe obstacle clearance against an unlawful early turn.";
                case 15: return "Click Left IAF, Center IAF, and Right IAF buttons to watch how RNAV Basic-T routes the aircraft into the IF/FAF without a procedure turn.";
                default: return string.IsNullOrEmpty(fallback) ? string.Empty : fallback;
            }
        }

        private void RebuildActiveSlideButtonHighlightBindings()
        {
            activeSlideButtonBindings.Clear();
            lastBoundSlideBody = interactiveDrawerBody;
            if (interactiveDrawerBody == null) return;

            Button[] buttons = interactiveDrawerBody.GetComponentsInChildren<Button>(true);
            for (int bIdx = 0; bIdx < buttons.Length; bIdx++)
            {
                Button b = buttons[bIdx];
                if (b == null) continue;

                GameObject hl = GetButtonHighlightImage(b);
                if (hl == null) continue;

                TMP_Text[] tmps = b.GetComponentsInChildren<TMP_Text>(true);
                Color[] origTmps = new Color[tmps.Length];
                for (int i = 0; i < tmps.Length; i++)
                {
                    if (tmps[i] == null) continue;
                    if (!originalSlideBtnTmpColors.TryGetValue(tmps[i], out Color cachedCol))
                    {
                        cachedCol = tmps[i].color;
                        originalSlideBtnTmpColors[tmps[i]] = cachedCol;
                    }
                    origTmps[i] = cachedCol;
                }

                UnityEngine.UI.Text[] legs = b.GetComponentsInChildren<UnityEngine.UI.Text>(true);
                Color[] origLegs = new Color[legs.Length];
                for (int i = 0; i < legs.Length; i++)
                {
                    if (legs[i] == null) continue;
                    if (!originalSlideBtnLegacyColors.TryGetValue(legs[i], out Color cachedCol))
                    {
                        cachedCol = legs[i].color;
                        originalSlideBtnLegacyColors[legs[i]] = cachedCol;
                    }
                    origLegs[i] = cachedCol;
                }

                activeSlideButtonBindings.Add(new SlideButtonHighlightBinding
                {
                    highlightObj = hl,
                    tmpTexts = tmps,
                    origTmpColors = origTmps,
                    legacyTexts = legs,
                    origLegacyColors = origLegs
                });
            }
        }

        private void SyncActiveSlideButtonTextColors()
        {
            if (interactiveDrawerBody == null) return;
            if (interactiveDrawerBody != lastBoundSlideBody)
            {
                RebuildActiveSlideButtonHighlightBindings();
            }

            for (int bIdx = 0; bIdx < activeSlideButtonBindings.Count; bIdx++)
            {
                var binding = activeSlideButtonBindings[bIdx];
                bool isHighlighted = binding.highlightObj != null && binding.highlightObj.activeSelf;

                if (binding.tmpTexts != null)
                {
                    for (int i = 0; i < binding.tmpTexts.Length; i++)
                    {
                        var t = binding.tmpTexts[i];
                        if (t == null) continue;
                        Color targetCol = isHighlighted ? Color.black : binding.origTmpColors[i];
                        if (t.color != targetCol) t.color = targetCol;
                    }
                }

                if (binding.legacyTexts != null)
                {
                    for (int i = 0; i < binding.legacyTexts.Length; i++)
                    {
                        var t = binding.legacyTexts[i];
                        if (t == null) continue;
                        Color targetCol = isHighlighted ? Color.black : binding.origLegacyColors[i];
                        if (t.color != targetCol) t.color = targetCol;
                    }
                }
            }
        }

        public string GetSlide05InitialText()
        {
            if (!string.IsNullOrEmpty(textSlide05Initial)) return textSlide05Initial;
            return "A Precision Approach gives both lateral and vertical guidance. The VHF Localizer guides laterally within \u00b12.5\u00b0 full-scale; the UHF Glideslope guides vertically on a 3\u00b0 nominal slope, \u00b10.7\u00b0 full-scale.";
        }

        public string GetSlide05RedGlideslopeText()
        {
            if (!string.IsNullOrEmpty(textSlide05RedGlideslope)) return textSlide05RedGlideslope;
            return "the red Glideslope flag drops and the approach immediately downgrades to a Non-Precision, Localizer-Only (2D) approach, flown to the higher published LOC-only MDA/H (system minimum \u2265 250 ft).";
        }

        public string GetSlide06InitialText()
        {
            if (!string.IsNullOrEmpty(textSlide06Initial)) return textSlide06Initial;
            return GetSlideTextContent(6, activeSceneData != null ? activeSceneData.theory : string.Empty);
        }

        public string GetSlide06CategoryText(int catIndex)
        {
            if (textSlide06Categories != null && catIndex >= 0 && catIndex < textSlide06Categories.Length &&
                !string.IsNullOrEmpty(textSlide06Categories[catIndex]))
            {
                return textSlide06Categories[catIndex];
            }

            switch (catIndex)
            {
                case 0: return "CAT I: Decision Height (DH) not lower than 200 ft (60 m), with visibility not less than 800 m or RVR not less than 550 m.";
                case 1: return "CAT II: Decision Height (DH) lower than 200 ft (60 m) but not lower than 100 ft (30 m), with RVR not less than 300 m.";
                case 2: return "CAT IIIA: Decision Height (DH) lower than 100 ft (30 m) or no DH, with RVR not less than 175 m (200 m ICAO).";
                case 3: return "CAT IIIB: Decision Height (DH) lower than 50 ft (15 m) or no DH, with RVR less than 175 m (200 m) but not less than 50 m (75 m).";
                case 4: return "CAT IIIC: No Decision Height (DH) and no Runway Visual Range (RVR) limitations (0 ft / 0 m).";
                default: return GetSlide06InitialText();
            }
        }

        public string GetSlide11InitialText()
        {
            if (!string.IsNullOrEmpty(textSlide11Initial)) return textSlide11Initial;
            return "The 5 Segments of an Instrument Approach\nSelect a segment button below to inspect its operational task, altitude, airspeed, and obstacle clearance profile.";
        }

        public string GetSlide11SegmentText(int segIndex)
        {
            switch (segIndex)
            {
                case 0:
                    return !string.IsNullOrEmpty(textSlide11IafToIf) ? textSlide11IafToIf :
                        "Initial Approach (IAF \u2192 IF): Leaves the en-route/arrival structure, aligns the aircraft toward the runway axis (via straight tracks, DME arcs, or procedure turns), and begins initial descent.";
                case 1:
                    return !string.IsNullOrEmpty(textSlide11IfToFaf) ? textSlide11IfToFaf :
                        "Intermediate Approach (IF \u2192 FAF/FAP): Slows the aircraft, configures flaps and landing gear, and stabilizes on the final approach track before glidepath intercept.";
                case 2:
                    return !string.IsNullOrEmpty(textSlide11FafToMapt) ? textSlide11FafToMapt :
                        "Final Approach (FAF/FAP \u2192 MAPt/Runway): Executes a stabilized descent aligned with the runway down to the DA/DH (precision/APV) or MDA/MDH (non-precision) to transition visually for landing.";
                case 3:
                    return !string.IsNullOrEmpty(textSlide11DhToHolding) ? textSlide11DhToHolding :
                        "Missed Approach (MAPt or DA/DH \u2192 Holding Fix): Initiates an immediate climb along a protected track away from obstacles if visual references are not acquired or a safe landing cannot be made.";
                default:
                    return GetSlide11InitialText();
            }
        }

        public string GetSlide13InitialText()
        {
            if (!string.IsNullOrEmpty(textSlide13Initial)) return textSlide13Initial;
            return "Arriving over a single facility without an omnidirectional/DME arc IAF, you fly a Track Reversal at 25\u00b0 bank (Rate 1 = 3\u00b0/sec).";
        }

        public string GetSlide13ProcedureText(int procIndex)
        {
            switch (procIndex)
            {
                case 0:
                    return !string.IsNullOrEmpty(textSlide13Turn45) ? textSlide13Turn45 :
                        "45\u00b0/180\u00b0 Procedure Turn: turn 45\u00b0 off the outbound track for 1 min or 1 min 15 sec then turn 180\u00b0 the opposite way to intercept inbound.";
                case 1:
                    return !string.IsNullOrEmpty(textSlide13Turn80) ? textSlide13Turn80 :
                        "80\u00b0/260\u00b0 Procedure Turn: turn 80\u00b0 off outbound, after establishing the required heading then immediately reverse 260\u00b0 onto inbound";
                case 2:
                    return !string.IsNullOrEmpty(textSlide13Base) ? textSlide13Base :
                        "Base Turn / Teardrop: diverging outbound track, then turn inbound.";
                case 3:
                    return !string.IsNullOrEmpty(textSlide13Racetrack) ? textSlide13Racetrack :
                        "Racetrack: holding-shaped oval with a 1\u20133 min outbound leg.";
                default:
                    return GetSlide13InitialText();
            }
        }

        public string GetSlide14InitialText()
        {
            if (!string.IsNullOrEmpty(textSlide14Initial)) return textSlide14Initial;
            return GetSlideTextContent(14, "The Missed Approach unfold in across three phases:\n1.  Initial : MAPt to Start of Climb . Arrest descent and establish climb. No turns > 15°.\n2.  Intermediate: Start of climb to the first point with 50 m (164 ft) MOC. Nominal 2.5% climb gradient. MOC 30 m (98 ft) in primary area. Max 15° track change.\n3.  Final : from the 50 m MOC point to holding/en-route. MOC 50 m (164 ft). Turns > 15° finally permitted.");
        }

        public string GetSlide14EarlyTurnText()
        {
            if (!string.IsNullOrEmpty(textSlide14EarlyTurn)) return textSlide14EarlyTurn;
            return "It is not advised to turn before MAPt to avoid terrain/obstacle.";
        }

        public void PlaySlide15MinimaExplanation(int minimaIndex)
        {
            UpdateSlideText(GetSlide15MinimaText(minimaIndex));
            AudioClip clip = GetSlide15MinimaClip(minimaIndex);
            if (clip != null)
            {
                PlayCustomVoiceOver(clip);
            }
        }

        public string GetSlide15MinimaText(int minimaIndex)
        {
            switch (minimaIndex)
            {
                case 0:
                    return !string.IsNullOrEmpty(textSlide15Lpv) ? textSlide15Lpv :
                        "LPV (Localizer Performance with Vertical Guidance): Uses SBAS satellite augmentation to provide precision-like angular lateral and vertical guidance down to a Decision Altitude (DA) of 200 ft, with course sensitivity narrowing as you approach the runway.";
                case 1:
                    return !string.IsNullOrEmpty(textSlide15LnavVnav) ? textSlide15LnavVnav :
                        "LNAV/VNAV (Approach with Vertical Guidance \u2014 APV): Combines 2D lateral GNSS guidance with barometric vertical navigation (Baro-VNAV) to fly a stabilized 3\u00b0 glidepath down to a Decision Altitude (DA) of 350 ft, subject to cold-temperature corrections.";
                case 2:
                    return !string.IsNullOrEmpty(textSlide15Lnav) ? textSlide15Lnav :
                        "LNAV (2D Non-Precision Approach): Provides lateral GNSS guidance only with no vertical glidepath, flown to a Minimum Descent Altitude (MDA) hard floor of 480 ft where the crew must level off or go around if visual references are not acquired.";
                default:
                    return GetSlideTextContent(15, string.Empty);
            }
        }

        private AudioClip GetSlide15MinimaClip(int minimaIndex)
        {
            if (minimaIndex < 0 || minimaIndex >= 3) return null;
            if (voSlide15Minima == null || voSlide15Minima.Length < 3)
            {
                voSlide15Minima = new AudioClip[3];
            }
            if (voSlide15Minima[minimaIndex] != null) return voSlide15Minima[minimaIndex];

            string[] fileNames =
            {
                "LPV (Localizer Performance with Vertical Guidance)",
                "LNAV-VNAV (Approach with Vertical Guidance)",
                "LNAV (2D Non-Precision Approach)"
            };
            string fileName = fileNames[minimaIndex];
#if UNITY_EDITOR
            voSlide15Minima[minimaIndex] = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Art/VO_FInal/Slide15_VO/{fileName}.mp3");
            if (voSlide15Minima[minimaIndex] != null) return voSlide15Minima[minimaIndex];
#endif
            voSlide15Minima[minimaIndex] = Resources.Load<AudioClip>($"Voice_clips/Slide15_VO/{fileName}");
            return voSlide15Minima[minimaIndex];
        }

        public void PlayCustomVoiceOver(AudioClip clip)
        {
            if (clip == null) return;
            EnsureVoiceAudioSource();
            if (voAudioSource == null) return;

            if (voAudioSource.isPlaying)
            {
                voAudioSource.Stop();
            }
            wasAudioPausedByButton = false;

            voAudioSource.clip = clip;
            voAudioSource.time = 0f;
            voAudioSource.Play();
        }

        private AudioClip GetSlide05InitialClip()
        {
            if (voSlide05Initial != null) return voSlide05Initial;
#if UNITY_EDITOR
            voSlide05Initial = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/VO_FInal/Approach_Procedures_Final_VO/Slide05_initial.mp3");
            if (voSlide05Initial != null) return voSlide05Initial;
#endif
            voSlide05Initial = Resources.Load<AudioClip>("Voice_clips/Slide05_initial") ?? Resources.Load<AudioClip>("Voice_clips/Slide05");
            return voSlide05Initial;
        }

        private AudioClip GetSlide11InitialClip()
        {
            if (voSlide11Initial != null) return voSlide11Initial;
#if UNITY_EDITOR
            voSlide11Initial = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/VO_FInal/Approach_Procedures_Final_VO/Slide11-initial.mp3");
            if (voSlide11Initial != null) return voSlide11Initial;
#endif
            voSlide11Initial = Resources.Load<AudioClip>("Voice_clips/Slide11-initial") ?? Resources.Load<AudioClip>("Voice_clips/Slide11_initial") ?? Resources.Load<AudioClip>("Voice_clips/Slide11");
            return voSlide11Initial;
        }

        private AudioClip GetSlide13InitialClip()
        {
            if (voSlide13Initial != null) return voSlide13Initial;
#if UNITY_EDITOR
            voSlide13Initial = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/VO_FInal/Approach_Procedures_Final_VO/Slide13-initial.mp3");
            if (voSlide13Initial != null) return voSlide13Initial;
#endif
            voSlide13Initial = Resources.Load<AudioClip>("Voice_clips/Slide13-initial") ?? Resources.Load<AudioClip>("Voice_clips/Slide13_initial") ?? Resources.Load<AudioClip>("Voice_clips/Slide13");
            return voSlide13Initial;
        }

        private AudioClip GetSlide05RedGlideslopeClip()
        {
            if (voSlide05RedGlideslope != null) return voSlide05RedGlideslope;
#if UNITY_EDITOR
            voSlide05RedGlideslope = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/VO_FInal/Approach_Procedures_Final_VO/Slide05-red glidescopr.mp3");
            if (voSlide05RedGlideslope != null) return voSlide05RedGlideslope;
#endif
            voSlide05RedGlideslope = Resources.Load<AudioClip>("Voice_clips/Slide05-red glidescopr") ??
                                     Resources.Load<AudioClip>("Voice_clips/Slide05_red_glideslope");
            return voSlide05RedGlideslope;
        }

        private AudioClip GetSlide11SegmentClip(int segIndex)
        {
            AudioClip clip = null;
            switch (segIndex)
            {
                case 0:
                    if (voSlide11IafToIf != null) return voSlide11IafToIf;
#if UNITY_EDITOR
                    clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/VO_FInal/Approach_Procedures_Final_VO/Slide11-IAF → IF.mp3");
#endif
                    if (clip == null) clip = Resources.Load<AudioClip>("Voice_clips/Slide11-IAF → IF") ?? Resources.Load<AudioClip>("Voice_clips/Slide11_IAF_IF");
                    voSlide11IafToIf = clip;
                    return clip;
                case 1:
                    if (voSlide11IfToFaf != null) return voSlide11IfToFaf;
#if UNITY_EDITOR
                    clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/VO_FInal/Approach_Procedures_Final_VO/Slide11-IF → FAF.mp3");
#endif
                    if (clip == null) clip = Resources.Load<AudioClip>("Voice_clips/Slide11-IF → FAF") ?? Resources.Load<AudioClip>("Voice_clips/Slide11_IF_FAF");
                    voSlide11IfToFaf = clip;
                    return clip;
                case 2:
                    if (voSlide11FafToMapt != null) return voSlide11FafToMapt;
#if UNITY_EDITOR
                    clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/VO_FInal/Approach_Procedures_Final_VO/Slide11-FAF → MAPt.mp3");
#endif
                    if (clip == null) clip = Resources.Load<AudioClip>("Voice_clips/Slide11-FAF → MAPt") ?? Resources.Load<AudioClip>("Voice_clips/Slide11_FAF_MAPt");
                    voSlide11FafToMapt = clip;
                    return clip;
                case 3:
                    if (voSlide11DhToHolding != null) return voSlide11DhToHolding;
#if UNITY_EDITOR
                    clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/VO_FInal/Approach_Procedures_Final_VO/Slide11-DH → Holding.mp3");
#endif
                    if (clip == null) clip = Resources.Load<AudioClip>("Voice_clips/Slide11-DH → Holding") ?? Resources.Load<AudioClip>("Voice_clips/Slide11_DH_Holding");
                    voSlide11DhToHolding = clip;
                    return clip;
                default:
                    return null;
            }
        }

        private AudioClip GetSlide13ProcedureClip(int procIndex)
        {
            AudioClip clip = null;
            switch (procIndex)
            {
                case 0:
                    if (voSlide13Turn45 != null) return voSlide13Turn45;
#if UNITY_EDITOR
                    clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/VO_FInal/Approach_Procedures_Final_VO/Slide13-45_turn.mp3");
#endif
                    if (clip == null) clip = Resources.Load<AudioClip>("Voice_clips/Slide13-45_turn") ?? Resources.Load<AudioClip>("Voice_clips/Slide13_45_turn");
                    voSlide13Turn45 = clip;
                    return clip;
                case 1:
                    if (voSlide13Turn80 != null) return voSlide13Turn80;
#if UNITY_EDITOR
                    clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/VO_FInal/Approach_Procedures_Final_VO/Slide13-80_turn.mp3");
#endif
                    if (clip == null) clip = Resources.Load<AudioClip>("Voice_clips/Slide13-80_turn") ?? Resources.Load<AudioClip>("Voice_clips/Slide13_80_turn");
                    voSlide13Turn80 = clip;
                    return clip;
                case 2:
                    if (voSlide13Base != null) return voSlide13Base;
#if UNITY_EDITOR
                    clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/VO_FInal/Approach_Procedures_Final_VO/Slide13-Base.mp3");
#endif
                    if (clip == null) clip = Resources.Load<AudioClip>("Voice_clips/Slide13-Base") ?? Resources.Load<AudioClip>("Voice_clips/Slide13_Base");
                    voSlide13Base = clip;
                    return clip;
                case 3:
                    if (voSlide13Racetrack != null) return voSlide13Racetrack;
#if UNITY_EDITOR
                    clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/VO_FInal/Approach_Procedures_Final_VO/Slide13-Racetrack.mp3");
#endif
                    if (clip == null) clip = Resources.Load<AudioClip>("Voice_clips/Slide13-Racetrack") ?? Resources.Load<AudioClip>("Voice_clips/Slide13_Racetrack");
                    voSlide13Racetrack = clip;
                    return clip;
                default:
                    return null;
            }
        }

        private AudioClip GetSlide14InitialClip()
        {
            if (voSlide14Initial != null) return voSlide14Initial;
#if UNITY_EDITOR
            voSlide14Initial = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/VO_FInal/Approach_Procedures_Final_VO/Slide14.mp3");
            if (voSlide14Initial != null) return voSlide14Initial;
#endif
            voSlide14Initial = Resources.Load<AudioClip>("Voice_clips/Slide14");
            return voSlide14Initial;
        }

        private AudioClip GetSlide14EarlyTurnClip()
        {
            if (voSlide14EarlyTurn != null) return voSlide14EarlyTurn;
#if UNITY_EDITOR
            voSlide14EarlyTurn = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/VO_FInal/Approach_Procedures_Final_VO/Slide14-early_turn.mp3") ??
                                 UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/VO_FInal/Approach_Procedures_Final_VO/Slide04-early_turn.mp3");
            if (voSlide14EarlyTurn != null) return voSlide14EarlyTurn;
#endif
            voSlide14EarlyTurn = Resources.Load<AudioClip>("Voice_clips/Slide14-early_turn") ??
                                 Resources.Load<AudioClip>("Voice_clips/Slide14_early_turn") ??
                                 Resources.Load<AudioClip>("Voice_clips/Slide04-early_turn");
            return voSlide14EarlyTurn;
        }

        public static bool DelayFirstVoiceOverForTour = false;

        public void PlayVoiceOverForSlide(int slideId)
        {
            if (DelayFirstVoiceOverForTour && slideId == 1)
            {
                // Defer Slide 01 voiceover until UI Tour completes
                return;
            }
            EnsureVoiceAudioSource();
            if (voAudioSource == null) return;

            if (voAudioSource.isPlaying)
            {
                voAudioSource.Stop();
            }
            wasAudioPausedByButton = false;

            AudioClip clip = LoadVoiceClipForSlide(slideId);
            if (clip != null)
            {
                voAudioSource.clip = clip;
                voAudioSource.time = 0f;
                voAudioSource.Play();
            }
            else
            {
                Debug.LogWarning($"[ATPL_UIManager] Voice over clip for Slide {slideId:D2} could not be loaded.");
            }
        }

        public void StopVoiceOver()
        {
            if (voAudioSource != null && voAudioSource.isPlaying)
            {
                voAudioSource.Stop();
            }
            wasAudioPausedByButton = false;
        }

        public void ReplayCurrentVoiceOver()
        {
            if (activeSceneData != null)
            {
                if (activeSceneData.id == 14)
                {
                    var s15 = FindFirstObjectByType<Slide15_MissedApproachSegmentsController>();
                    if (s15 != null && s15.ActiveMode == Slide15Mode.TurnEarlyAt2_5NM)
                    {
                        AudioClip earlyClip = GetSlide14EarlyTurnClip();
                        if (earlyClip != null)
                        {
                            PlayCustomVoiceOver(earlyClip);
                            return;
                        }
                    }
                }
                PlayVoiceOverForSlide(activeSceneData.id);
            }
        }

        public void UpdateDisplay(ATPLSceneData scene, int currentIndex, int totalScenes, bool[] completed)
        {
            activeSceneData = scene;
            wasAudioPausedByButton = false;
            AutoBindLeftSideUI();
            AutoBindCameraBar();
            UpdatePlayPauseButtonState(false);
            HighlightCameraViewButton(scene.defaultCam);

            // Apply Inspector text override if available
            string currentSlideText = GetSlideTextContent(scene.id, scene.theory);
            if (scene.id == 5)
            {
                currentSlideText = GetSlide05InitialText();
            }
            else if (scene.id == 6)
            {
                currentSlideText = GetSlide06InitialText();
            }
            else if (scene.id == 11)
            {
                currentSlideText = GetSlide11InitialText();
            }
            else if (scene.id == 13)
            {
                currentSlideText = GetSlide13InitialText();
            }
            else if (scene.id == 14)
            {
                currentSlideText = GetSlide14InitialText();
            }

            if (!string.IsNullOrEmpty(currentSlideText))
            {
                scene.theory = currentSlideText;
                scene.voScript = currentSlideText;
            }

            // Modern UI Left Introduction Panel Updates
            if (txtLeftHeading != null) txtLeftHeading.text = $"{scene.id:00}. {scene.title}";
            if (txtIntroTitle != null) txtIntroTitle.text = $"{scene.id}. {scene.title}";
            if (txtIntroNumber != null) txtIntroNumber.text = $"{scene.id} / {totalScenes}";
            if (txtIntroTheory != null) txtIntroTheory.text = currentSlideText;
            isAboutTabActive = false;
            UpdateVoTabVisuals();
            SyncGuideExplanationVoText(currentSlideText);
            UpdateBottomLearningPanel(scene);
            SetLeftDrawerOpen(isLeftDrawerOpen, false);

            // All slides now use their modern right panel in InteractiveDrawer, so lowerStatusBox is disabled
            if (lowerStatusBox != null)
            {
                lowerStatusBox.SetActive(false);
            }

            // Explicit requirement: HSI_Modal is enabled EXCLUSIVELY for Slide 05 only
            if (hsiModal == null)
            {
                hsiModal = GameObject.Find("HSI_Modal");
                if (hsiModal == null)
                {
                    var allTrans = Resources.FindObjectsOfTypeAll<Transform>();
                    foreach (var t in allTrans)
                    {
                        if (t.name == "HSI_Modal") { hsiModal = t.gameObject; break; }
                    }
                }
            }
            if (hsiModal != null)
            {
                hsiModal.SetActive(scene.id == 5);
            }

            // Option 2 UI Architecture: Dynamically switch and bind the per-slide interactive body (InteractiveBody_SlideXX)
            SwitchInteractiveBodyForSlide(scene.id, scene);

            // Phase string
            int phase = (currentIndex / 4) + 1;
            if (phaseText != null)
            {
                phaseText.text = $"PHASE {phase} OF 4  //  SCENE {currentIndex + 1} OF {totalScenes}";
            }

            // Left Sidebar Card Highlight
            if (spawnedCards.Count != totalScenes)
            {
                PopulateLeftSidebar(ATPL_CurriculumDatabase.GetScenes());
            }
            UpdateLeftSidebar(currentIndex, completed);

            // Lab Tab Info
            if (labTitleText != null) labTitleText.text = $"{scene.id}. {scene.title.ToUpper()}";
            if (labFigRefText != null) labFigRefText.text = scene.figRef;
            if (labSubtitleText != null) labSubtitleText.text = scene.subtitle;

            // Slide 1 Scenario Controls vs Slide 2 Controls vs Slide 3 Controls vs Slide 4 Controls vs Generic Sliders
            bool isSlide1 = (scene.id == 1);
            bool isSlide2 = (scene.id == 2);
            bool isSlide3 = (scene.id == 3);
            bool isSlide4 = (scene.id == 4);
            bool isSlide5 = (scene.id == 5);
            bool isSlide6 = (scene.id == 6);
            bool isSlide7 = (scene.id == 7);
            bool isSlide8 = (scene.id == 8);

            // Camera quick bar: Slide 03, Slide 04, and Slide 07 do not use Cockpit view; Slide 10 does not use Top Radar view
            if (btnCamCockpit != null)
            {
                btnCamCockpit.gameObject.SetActive(!isSlide3 && !isSlide4 && !isSlide7);
            }
            if (btnCamTop != null)
            {
                btnCamTop.gameObject.SetActive(scene.id != 10);
            }
            if (btnCamPlane != null)
            {
                btnCamPlane.gameObject.SetActive(isSlide4);
                if (isSlide4 && btnCamTop != null)
                {
                    btnCamPlane.transform.SetSiblingIndex(btnCamTop.transform.GetSiblingIndex() + 1);
                }
            }
            UpdateCameraBarNumbering();

            if (slide01ScenarioPanel != null)
            {
                slide01ScenarioPanel.SetActive(isSlide1);
                if (isSlide1)
                {
                    var s1 = FindFirstObjectByType<Slide01_ProblemFramingController>();
                    HighlightScenarioButton(s1 != null ? s1.CurrentScenario : Slide01Scenario.ClearView);
                }
            }

            if (slide02ControlsPanel != null)
            {
                slide02ControlsPanel.SetActive(isSlide2);
                if (isSlide2)
                {
                    var s2 = FindFirstObjectByType<Slide02_StraightInAndMinimaController>();
                    float initAngle = s2 != null ? s2.TrackOffsetAngle : 15f;
                    float initP3Z = s2 != null ? s2.Point3ZOffset : 600f;
                    bool isPrec = s2 != null ? s2.ShowPrecisionApproach : true;
                    if (sliderS2Angle != null)
            {
                sliderS2Angle.minValue = -45f;
                sliderS2Angle.maxValue = 45f;
                sliderS2Angle.SetValueWithoutNotify(initAngle);
                if (sliderS2AngleVal != null)
                {
                    bool isStraightIn = Mathf.Abs(initAngle) <= 15f;
                    sliderS2AngleVal.text = $"{initAngle:F0}° ({(isStraightIn ? "Straight-In ±15°" : "Circling >15°")})";
                }
            }
                    if (sliderS2Point3Z != null)
                    {
                        sliderS2Point3Z.value = initP3Z;
                        if (sliderS2Point3ZVal != null) sliderS2Point3ZVal.text = $"+{initP3Z:F0}m";
                    }
                    OnSlide02MinimaModeClicked(isPrec);
                }
            }

            if (isSlide3)
            {
                if (GameObject.Find("InteractiveBody_Slide03") == null)
                {
                    EnsureSlide03UIExists();
                    if (slide03ControlsPanel != null)
                    {
                        slide03ControlsPanel.SetActive(true);
                        var s3 = FindFirstObjectByType<Slide03_SpeedCategoriesController>();
                        OnSlide03CategoryClicked(s3 != null ? s3.ActiveCategoryIndex : 2);
                    }
                }
            }
            else
            {
                if (slide03ControlsPanel != null && GameObject.Find("InteractiveBody_Slide03") == null)
                {
                    slide03ControlsPanel.SetActive(false);
                }
            }

            if (isSlide4)
            {
                EnsureSlide04UIExists();
                if (slide04ControlsPanel != null)
                {
                    slide04ControlsPanel.SetActive(true);
                    OnSlide04SectorClicked(0);
                }
            }
            else
            {
                if (slide04ControlsPanel != null) slide04ControlsPanel.SetActive(false);
            }

            if (isSlide5)
            {
                EnsureSlide05UIExists();
                if (slide05ControlsPanel != null)
                {
                    slide05ControlsPanel.SetActive(true);
                    var s5 = FindFirstObjectByType<Slide05_ILSGlideslopeController>();
                    if (s5 != null)
                    {
                        if (sliderS5Localizer != null) sliderS5Localizer.value = s5.LocalizerOffsetDots;
                        if (sliderS5Glideslope != null) sliderS5Glideslope.value = s5.GlideslopeOffsetDots;
                        UpdateSlide05UI(s5.LocalizerOffsetDots, s5.GlideslopeOffsetDots, s5.IsGlideslopeFailed);
                    }
                    else
                    {
                        if (sliderS5Localizer != null) sliderS5Localizer.value = 0f;
                        if (sliderS5Glideslope != null) sliderS5Glideslope.value = 0f;
                        UpdateSlide05UI(0f, 0f, false);
                    }
                }
            }
            else
            {
                if (slide05ControlsPanel != null) slide05ControlsPanel.SetActive(false);
            }

            if (isSlide6)
            {
                EnsureSlide06UIExists();
                if (slide06ControlsPanel != null)
                {
                    slide06ControlsPanel.SetActive(true);
                    var s6 = FindFirstObjectByType<Slide06_PrecisionCategoriesController>();
                    int activeCat = s6 != null ? s6.ActiveCategoryIndex : 0;
                    UpdateSlide06UI(activeCat);
                }
            }
            else
            {
                if (slide06ControlsPanel != null) slide06ControlsPanel.SetActive(false);
                for (int i = 0; i < 5; i++)
                {
                    if (slide06CategoryImages != null && i < slide06CategoryImages.Length && slide06CategoryImages[i] != null)
                    {
                        slide06CategoryImages[i].SetActive(false);
                    }
                    if (slide06CategoryUIImages != null && i < slide06CategoryUIImages.Length && slide06CategoryUIImages[i] != null)
                    {
                        slide06CategoryUIImages[i].gameObject.SetActive(false);
                    }
                }
                if (slide06TargetCategoryImage != null) slide06TargetCategoryImage.gameObject.SetActive(false);
            }

            if (isSlide7)
            {
                EnsureSlide07UIExists();
                if (slide07ControlsPanel != null)
                {
                    slide07ControlsPanel.SetActive(true);
                    var s7 = FindFirstObjectByType<Slide07_CirclingApproachesController>();
                    Slide07FlightMode mode = s7 != null ? s7.ActiveMode : Slide07FlightMode.CircleSouth27;
                    UpdateSlide07UI(mode);
                }
            }
            else
            {
                if (slide07ControlsPanel != null) slide07ControlsPanel.SetActive(false);
            }

            if (isSlide8)
            {
                EnsureSlide08UIExists();
                if (slide08ControlsPanel != null)
                {
                    slide08ControlsPanel.SetActive(true);
                    EnsureSlide08PlayOutButton(slide08ControlsPanel.transform);
                    var s8 = FindFirstObjectByType<Slide08_ApproachBanController>();
                    SubscribeToSlide08(s8);
                    float a = s8 != null ? s8.AircraftAltAAL : 1000f;
                    float r = s8 != null ? s8.ReportedRVR : 550f;
                    if (sliderS8AircraftAlt != null) sliderS8AircraftAlt.SetValueWithoutNotify(a);
                    if (sliderS8ReportedRVR != null) sliderS8ReportedRVR.SetValueWithoutNotify(r);
                    SyncSlide08LockAndButtonState(s8);
                    UpdateSlide08UI(a, r);
                }
            }
            else
            {
                if (slide08ControlsPanel != null) slide08ControlsPanel.SetActive(false);
            }

            bool isSlide09 = activeSceneData != null && activeSceneData.id == 9;
            if (isSlide09)
            {
                EnsureSlide09UIExists();
                if (slide09ControlsPanel != null)
                {
                    slide09ControlsPanel.SetActive(true);
                    var s09 = FindFirstObjectByType<Slide09_ProcedureDesignCharacteristicsController>();
                    UpdateSlide09UI(s09);
                }
            }
            else
            {
                if (slide09ControlsPanel != null) slide09ControlsPanel.SetActive(false);
            }

            if (slide10ControlsPanel != null) slide10ControlsPanel.SetActive(false);

            bool isSlide10 = activeSceneData != null && activeSceneData.id == 10;
            if (isSlide10)
            {
                EnsureSlide11UIExists();
                if (slide11ControlsPanel != null)
                {
                    slide11ControlsPanel.SetActive(true);
                    var s11 = FindFirstObjectByType<Slide11_StandardTerminalArrivalController>();
                    float p = s11 != null ? s11.StarProgress : 0f;
                    if (sliderS11Progress != null) sliderS11Progress.value = p;
                    UpdateSlide11UI(p);
                }
            }
            else
            {
                if (slide11ControlsPanel != null) slide11ControlsPanel.SetActive(false);
            }

            bool isSlide11 = activeSceneData != null && activeSceneData.id == 11;
            if (isSlide11)
            {
                EnsureSlide12UIExists();
                if (slide12ControlsPanel != null)
                {
                    slide12ControlsPanel.SetActive(true);
                    var s12 = FindFirstObjectByType<Slide12_FiveApproachSegmentsController>();
                    int activeSeg = s12 != null ? s12.ActiveSegmentIndex : 0;
                    UpdateSlide12UI(activeSeg);
                }
            }
            else
            {
                if (slide12ControlsPanel != null) slide12ControlsPanel.SetActive(false);
            }

            bool isSlide12 = activeSceneData != null && activeSceneData.id == 12;
            if (isSlide12)
            {
                EnsureSlide13UIExists();
                if (slide13ControlsPanel != null)
                {
                    slide13ControlsPanel.SetActive(true);
                    var s13 = FindFirstObjectByType<Slide13_MinimaDatumStackerController>();
                    UpdateSlide13UI(s13);
                }
            }
            else
            {
                if (slide13ControlsPanel != null) slide13ControlsPanel.SetActive(false);
            }

            bool isSlide13 = activeSceneData != null && activeSceneData.id == 13;
            if (isSlide13)
            {
                EnsureSlide14UIExists();
                if (slide14ControlsPanel != null)
                {
                    slide14ControlsPanel.SetActive(true);
                    var s14 = FindFirstObjectByType<Slide14_TrackReversalsController>();
                    UpdateSlide14UI(s14);
                }
            }
            else
            {
                if (slide14ControlsPanel != null) slide14ControlsPanel.SetActive(false);
            }

            bool isSlide14 = activeSceneData != null && activeSceneData.id == 14;
            if (isSlide14)
            {
                EnsureSlide15UIExists();
                if (slide15ControlsPanel != null)
                {
                    slide15ControlsPanel.SetActive(true);
                    var s15 = FindFirstObjectByType<Slide15_MissedApproachSegmentsController>();
                    Slide15Mode m = s15 != null ? s15.ActiveMode : Slide15Mode.FlyToMaptFirst;
                    float dist = s15 != null ? s15.GoAroundDistNM : 2.5f;
                    float grad = s15 != null ? s15.ClimbGradientPercent : 3.5f;
                    UpdateSlide15UI(m, dist, grad);
                }
            }
            else
            {
                if (slide15ControlsPanel != null) slide15ControlsPanel.SetActive(false);
            }

            bool isSlide15 = activeSceneData != null && activeSceneData.id == 15;
            if (isSlide15)
            {
                EnsureSlide16UIExists();
                if (slide16ControlsPanel != null)
                {
                    slide16ControlsPanel.SetActive(true);
                    var s16 = FindFirstObjectByType<Slide16_RNAVBasicTController>();
                    BasicTRoute r = s16 != null ? s16.ActiveRoute : BasicTRoute.RightTurnEntry;
                    float spd = s16 != null ? s16.FlightSpeed : 260f;
                    RNAVMinimaMode m = s16 != null ? s16.ActiveMinimaMode : RNAVMinimaMode.LPV;
                    UpdateSlide16UI(r, spd, m);
                }
            }
            else
            {
                if (slide16ControlsPanel != null) slide16ControlsPanel.SetActive(false);
            }

            if (isSlide2 || isSlide3 || isSlide4 || isSlide5 || isSlide6 || isSlide7 || isSlide8 || isSlide09 || isSlide10 || isSlide11 || isSlide12 || isSlide13 || isSlide14 || isSlide15)
            {
                if (sliderGroup1 != null) sliderGroup1.SetActive(false);
                if (sliderGroup2 != null) sliderGroup2.SetActive(false);
            }
            else
            {
                // Sliders Setup for subsequent slides
                SetupSlider(sliderGroup1, sliderLabel1, slider1, sliderVal1, scene.labControlLabel1, scene.labMin1, scene.labMax1, scene.labDefault1, scene.labUnit1);
                SetupSlider(sliderGroup2, sliderLabel2, slider2, sliderVal2, scene.labControlLabel2, scene.labMin2, scene.labMax2, scene.labDefault2, scene.labUnit2);
            }
            EnforceAllPanelsWidth();
            UpdateFormulaText();

            // VO Transcript
            if (voTranscriptText != null) voTranscriptText.text = GetSlideTextContent(scene.id, scene.voScript);

            // Crew Roles
            if (scene.crewRoles != null)
            {
                if (pfRoleText != null) pfRoleText.text = scene.crewRoles.pilotFlying;
                if (pmRoleText != null) pmRoleText.text = scene.crewRoles.pilotMonitoring;
                if (atcRoleText != null) atcRoleText.text = scene.crewRoles.atcRole;
            }


            // Prev/Next Button interactivity
            if (btnPrevScene != null) btnPrevScene.interactable = (currentIndex > 0);
            if (btnNextScene != null) btnNextScene.interactable = true;

            // Automatically play voice-over narration for this slide
            PlayVoiceOverForSlide(scene.id);
        }

        private void SetupSlider(GameObject group, TextMeshProUGUI lbl, Slider sl, TextMeshProUGUI val, string name, float min, float max, float def, string unit)
        {
            if (group == null) return;
            bool hasControl = !string.IsNullOrEmpty(name);
            group.SetActive(hasControl);
            if (hasControl)
            {
                if (lbl != null) lbl.text = name;
                if (sl != null)
                {
                    sl.minValue = min;
                    sl.maxValue = max;
                    sl.value = def;
                }
                if (val != null) val.text = $"{def:F1}{unit}";
            }
        }

        private void OnSlider1Changed(float val)
        {
            NotifyUserInteractedWithSlide();
            if (sliderVal1 != null && activeSceneData != null)
            {
                sliderVal1.text = $"{val:F0}{activeSceneData.labUnit1}";
            }
            UpdateFormulaText();

            // Slide 1 Dynamic RVR Hook
            if (activeSceneData != null && activeSceneData.id == 1)
            {
                var s1 = FindFirstObjectByType<Slide01_ProblemFramingController>();
                if (s1 != null) s1.ApplyRVRVisibility(val);
            }
        }

        private void OnSlider2Changed(float val)
        {
            NotifyUserInteractedWithSlide();
            if (sliderVal2 != null && activeSceneData != null)
            {
                sliderVal2.text = $"{val:F0}{activeSceneData.labUnit2}";
            }
            UpdateFormulaText();

            // Slide 1 Dynamic Lighting Hook
            if (activeSceneData != null && activeSceneData.id == 1)
            {
                var s1 = FindFirstObjectByType<Slide01_ProblemFramingController>();
                if (s1 != null) s1.ApplyLightingIntensity(val);
            }
        }

        private void UpdateFormulaText()
        {
            if (isUpdatingFormulaText) return;
            isUpdatingFormulaText = true;
            try
            {
                if (txtLowerStatus == null && !hasAttemptedLeftUiBind && !isAutoBindingLeftUI)
                {
                    AutoBindLeftSideUI();
                }
                if (txtLowerStatus != null) labFormulaText = txtLowerStatus;
                if (labFormulaText == null || activeSceneData == null) return;
                UpdateFormulaTextBody();
            }
            finally
            {
                isUpdatingFormulaText = false;
            }
        }

        private void UpdateFormulaTextBody()
        {
            float v1 = slider1 != null ? slider1.value : 0f;
            float v2 = slider2 != null ? slider2.value : 0f;

            if (activeSceneData.id == 1)
            {
                string status = v1 >= 800f ? "VMC // VISUAL CONTACT CONFIRMED" :
                                v1 >= 550f ? "CAT I CONDITIONS (DH 200 FT // RVR 550M)" :
                                v1 >= 300f ? "CAT II CONDITIONS (DH 100 FT // RVR 300M)" :
                                             "CAT IIIB CONDITIONS (ZERO VIS // AUTOLAND REQUIRED)";

                labFormulaText.text = $"<b>RVR VISIBILITY:</b> {v1:F0} m\n<b>APPROACH LIGHTING:</b> {v2:F0}%\n<b>OPERATIONAL STATUS:</b>\n{status}";
                return;
            }

            if (activeSceneData.id == 2)
            {
                var s2 = FindFirstObjectByType<Slide02_StraightInAndMinimaController>();
                float ang = s2 != null ? s2.TrackOffsetAngle : (sliderS2Angle != null ? sliderS2Angle.value : 15f);
                bool isPrec = s2 != null ? s2.ShowPrecisionApproach : true;

                bool isStraightIn = Mathf.Abs(ang) <= 15f;
                string classification = isStraightIn ? "STRAIGHT-IN APPROVED (±15°)" : "CIRCLING APPROACH MANDATORY (>15°)";
                string gate = isPrec ? "PRECISION DA/DH (200 FT) — Momentary Dip Allowed"
                                     : "NON-PRECISION MDA/MDH (440 FT) — HARD FLOOR";

                if (labFormulaText != null)
                {
                    labFormulaText.text = $"<b>TRACK OFFSET:</b> {ang:F0}°\n<b>CLASSIFICATION:</b>\n{classification}\n<b>ACTIVE MINIMA GATE:</b>\n{gate}";
                }

                // Realtime update inside InteractiveBody_Slide02/Live_Readings_texts
                if (txtS2LiveAngle != null)
                {
                    ApplyLiveReadingFontSize(txtS2LiveAngle);
                    txtS2LiveAngle.text = $"TRACK OFFSET: {ang:F0}°";
                }
                if (txtS2LiveClassification != null)
                {
                    ApplyLiveReadingFontSize(txtS2LiveClassification);
                    txtS2LiveClassification.text = $"CLASSIFICATION: {(isStraightIn ? "STRAIGHT-IN APPROVED (±15°)" : "CIRCLING REQUIRED (>15°)")}";
                }
                if (txtS2LiveMinimaGate != null)
                {
                    ApplyLiveReadingFontSize(txtS2LiveMinimaGate);
                    txtS2LiveMinimaGate.text = $"ACTIVE MINIMA GATE: {(isPrec ? "PRECISION DA/DH (200 FT)" : "NPA MDA/MDH (440 FT FLOOR)")}";
                }
                return;
            }

            if (activeSceneData.id == 3)
            {
                var s3 = FindFirstObjectByType<Slide03_SpeedCategoriesController>();
                int catIdx = s3 != null ? s3.ActiveCategoryIndex : 2;
                string catName = s3 != null ? s3.GetCategoryName(catIdx) : "CATEGORY C (121 - 140 KT)";
                string acName = s3 != null ? s3.GetAircraftName(catIdx) : "Low-Poly Flight";
                float spd = s3 != null ? s3.GetSpeedForCategory(catIdx) : 140f;
                float r = s3 != null ? s3.GetRadiusForCategory(catIdx) : 1450f;

                labFormulaText.text = $"<b>SELECTED CATEGORY:</b> {catName}\n" +
                                      $"<b>ACTIVE AIRCRAFT:</b> {acName.ToUpper()}\n" +
                                      $"<b>CIRCLING SPEED:</b> {spd:F0} KT  |  <b>TURN RADIUS:</b> {r:F0} m\n" +
                                      $"<b>ICAO RADIUS FORMULA:</b> R = V² / (g · tan 25°)  [Inward Bank: 25°]";
                return;
            }

            if (activeSceneData.id == 4)
            {
                var s4 = FindFirstObjectByType<Slide04_MinimumSectorAltitudeController>();
                if (s4 != null && s4.IsOverviewMode)
                {
                    labFormulaText.text = $"<b>ICAO 25 NM MINIMUM SECTOR ALTITUDES (MSA)</b>\n" +
                                          $"<b>CENTER FACILITY:</b> VOR/DME [VHP1] (384 FT Elev)\n" +
                                          $"<b>BUFFER REQUIREMENT:</b> 1,000 FT (300 m) MOC above highest obstacle\n" +
                                          $"<b>SECTORS:</b> 4 Quadrants (NE, SE, SW, NW) protecting 25 NM radius";
                    return;
                }

                int secIdx = s4 != null ? s4.ActiveSectorIndex : 0;
                string secName = s4 != null ? s4.GetSectorName(secIdx) : "NORTH-EAST SECTOR (000° – 090°)";
                string obsName = s4 != null ? s4.GetSectorObstacleName(secIdx) : "North_east_building";
                float peak = s4 != null ? s4.GetSectorPeakHeight(secIdx) * 3.28084f : 2400f;
                float msa = s4 != null ? s4.GetSectorMSAAltitude(secIdx) * 3.28084f : 3400f;

                labFormulaText.text = $"<b>ACTIVE SECTOR:</b> {secName}\n" +
                                      $"<b>CONTROLLING OBSTACLE:</b> {obsName.ToUpper()} (Peak: {peak:F0} FT)\n" +
                                      $"<b>MINIMUM OBSTACLE CLEARANCE (MOC):</b> +1,000 FT (300 m)\n" +
                                      $"<b>MINIMUM SECTOR ALTITUDE (MSA):</b> {msa:F0} FT (25 NM Protected Radius)";
                return;
            }

            if (activeSceneData.id == 5)
            {
                var s5 = FindFirstObjectByType<Slide05_ILSGlideslopeController>();
                float locDots = s5 != null ? s5.LocalizerOffsetDots : (sliderS5Localizer != null ? sliderS5Localizer.value : 0f);
                float gsDots = s5 != null ? s5.GlideslopeOffsetDots : (sliderS5Glideslope != null ? sliderS5Glideslope.value : 0f);
                bool gsFailed = s5 != null ? s5.IsGlideslopeFailed : false;

                string locStatus = Mathf.Abs(locDots) < 0.05f ? "ON RUNWAY CENTERLINE" :
                                   locDots > 0 ? $"{locDots:+0.1} DOTS FLY-LEFT (RIGHT OF COURSE)" :
                                                 $"{locDots:0.1} DOTS FLY-RIGHT (LEFT OF COURSE)";

                string gsStatus = gsFailed ? "GLIDESLOPE INOPERATIVE // NON-PRECISION MDA ENFORCED" :
                                  Mathf.Abs(gsDots) < 0.05f ? "ON 3.0Â° GLIDEPATH (ON GS)" :
                                  gsDots > 0 ? $"{gsDots:+0.1} DOTS FLY-DOWN (ABOVE PATH)" :
                                               $"{gsDots:0.1} DOTS FLY-UP (BELOW PATH)";

                string minimaRule = gsFailed ? "MINIMA: LOC-ONLY MDA 450 FT AGL (HARD FLOOR // NO MOMENTARY DIP)" :
                                               "MINIMA: CAT I PRECISION DA 200 FT AGL (MOMENTARY DIP ON GO-AROUND)";

                labFormulaText.text = $"<b>LOCALIZER (VHF 108.1â€“111.95 MHz):</b> {locStatus}\n" +
                                      $"<b>GLIDESLOPE (UHF 329.15â€“335.0 MHz):</b> {gsStatus}\n" +
                                      $"<b>OPERATIONAL MINIMA:</b>\n{minimaRule}";
                return;
            }

            if (activeSceneData.id == 6)
            {
                var s6 = FindFirstObjectByType<Slide06_PrecisionCategoriesController>();
                int activeCat = s6 != null ? s6.ActiveCategoryIndex : 0;
                var config = s6 != null ? s6.GetCategoryConfig(activeCat) : null;

                string catName = config != null ? config.name : "CAT I";
                float dhFt = config != null ? config.decisionHeightFeet : 200f;
                float dhM = dhFt * 0.3048f;
                float rvrM = config != null ? config.rvrMeters : 550f;
                string visRef = config != null ? config.visualReferencesRequired : "ALS, threshold, or TDZ visible.";
                string pilotAct = config != null ? config.pilotActionDescription : "Confirm visual contact or Go-Around.";

                string col = (activeCat == 0) ? "#10D980" :
                             (activeCat == 1) ? "#38BDF8" :
                             (activeCat == 2) ? "#F59E0B" :
                             (activeCat == 3) ? "#A855F7" : "#EF4444";

                labFormulaText.text = $"<b>PRECISION CATEGORY:</b> {catName}\n" +
                                      $"<b>DECISION HEIGHT (DH):</b> {dhFt:F0} FT AGL ({dhM:F0}m) | <b>MIN RVR:</b> {rvrM:F0}m\n" +
                                      $"<b>REQUIRED VISUAL REFERENCES:</b>\n{visRef}\n" +
                                      $"<b>PILOT ACTION AT DH:</b>\n{pilotAct}";
                return;
            }

            if (activeSceneData.id == 7)
            {
                var s7 = FindFirstObjectByType<Slide07_CirclingApproachesController>();
                Slide07FlightMode mode = s7 != null ? s7.ActiveMode : Slide07FlightMode.CircleSouth27;

                string modeStr = (mode == Slide07FlightMode.DirectVor09) ? "DIRECT VOR RWY 25R (NON-PRECISION)" :
                                 (mode == Slide07FlightMode.CircleSouth27) ? "VISUAL CIRCLING TO RWY 07L — VM(C)" :
                                 "🚨 LOST VISUAL CONTACT GO-AROUND";

                string windStr = "070° / 22 KT (Tailwind on RWY 25R, Headwind on RWY 07L)";
                string rwyStr = (mode == Slide07FlightMode.DirectVor09) ? "RWY 25R (22 kt Tailwind — Unsafe!)" : "RWY 07L (22 kt Headwind — Recommended)";
                string pansOpsRule = (mode == Slide07FlightMode.LostVisualGoAround)
                    ? "ICAO Doc 8168 MANDATE: Initial climbing turn TOWARD landing runway to intercept published missed approach!"
                    : "Maintain Circling MDA/H and keep runway in sight. Avoid North Prohibited Mountain Sector.";

                labFormulaText.text = $"<b>ACTIVE MANOEUVRE:</b> {modeStr}\n" +
                                      $"<b>SURFACE WIND:</b> {windStr}\n" +
                                      $"<b>TARGET RUNWAY:</b> {rwyStr}\n" +
                                      $"<b>PROCEDURAL RULE:</b>\n{pansOpsRule}";
                return;
            }

            if (activeSceneData.id == 8)
            {
                var s8 = FindFirstObjectByType<Slide08_ApproachBanController>();
                float alt = s8 != null ? s8.AircraftAltAAL : (sliderS8AircraftAlt != null ? sliderS8AircraftAlt.value : 1000f);
                float rvr = s8 != null ? s8.ReportedRVR : (sliderS8ReportedRVR != null ? sliderS8ReportedRVR.value : 550f);
                float reqRvr = s8 != null ? s8.RequiredRVR : 550f;
                Slide08GatePhase phase = s8 != null ? s8.GatePhase : Slide08GatePhase.PausedAtGate;
                bool below1000 = alt < 1000f;
                bool rvrLegal = rvr >= reqRvr;
                bool willLand = s8 != null ? s8.WillLand : (below1000 || rvrLegal);

                string gateStatus = (phase == Slide08GatePhase.PausedAtDaDhGate || phase == Slide08GatePhase.ApproachingDaDhGate)
                    ? "AT 200 FT DA/DH GATE (Visual Reference Check)"
                    : (below1000
                        ? "PASSED BELOW 1,000 FT GATE (Approach Ban Inactive)"
                        : "ABOVE 1,000 FT GATE (Subject to Approach Ban)");

                string rvrStatus = rvrLegal
                    ? $"{rvr:F0} m ≥ {reqRvr:F0} m Minima (LEGAL)"
                    : $"{rvr:F0} m < {reqRvr:F0} m Minima (BELOW MINIMA)";

                string verdictStr;
                bool? seen = s8 != null ? s8.RunwayInSight : null;
                if (phase == Slide08GatePhase.PausedAtDaDhGate || phase == Slide08GatePhase.ApproachingDaDhGate || seen.HasValue)
                {
                    verdictStr = !seen.HasValue
                        ? "AT DA/DH: DO YOU HAVE VISUAL REFERENCE?\n<size=9.5>RVR no longer decides here, only what you see.</size>"
                        : seen.Value
                            ? "VISUAL REFERENCE — LAND ON RWY 25R\n<size=9.5>Required visual reference at DA/DH. Continue to touchdown.</size>"
                            : "NO VISUAL REFERENCE — GO AROUND\n<size=9.5>No visual reference at DA/DH. Missed approach with right-turn climb-out.</size>";
                }
                else
                {
                    verdictStr = willLand
                        ? (rvrLegal
                            ? "CLEARED PAST 1,000 FT GATE TO DA/DH\n<size=9.5>Weather at or above CAT I minima. Aircraft descends to 200 ft DA/DH Gate near tower.</size>"
                            : "CONTINUATION PERMITTED TO DA/H (EASA CAT.OP.MPA.305)\n<size=9.5>Already below 1,000 ft when RVR deteriorated. Pilot may continue down to DA/DH Gate.</size>")
                        : "APPROACH BAN ACTIVE — GO AROUND AT 1,000 FT GATE\n<size=9.5>Aircraft executes missed approach directly from the 1,000 ft Gate without descending further.</size>";
                }

                labFormulaText.text = $"<b>AIRCRAFT ALTITUDE:</b> {alt:F0} ft AAL — {gateStatus}\n" +
                                      $"<b>REPORTED RVR:</b> {rvrStatus}\n" +
                                      $"<b>OPERATIONAL VERDICT:</b>\n{verdictStr}";
                return;
            }

            if (activeSceneData.id == 9)
            {
                var s09 = FindFirstObjectByType<Slide09_ProcedureDesignCharacteristicsController>();
                float latPct = s09 != null ? s09.ObstacleLateralPercent : 42f;
                bool inPrim = s09 != null ? s09.IsInPrimaryArea : true;
                float mocPct = s09 != null ? s09.RequiredMocPercent : 100f;
                float mocFt = s09 != null ? s09.RequiredMocFeet : 1000f;
                float posPct = s09 != null ? s09.AlongTrackSlicerPercent : 55f;

                string zoneStr = inPrim
                    ? "PRIMARY AREA (CENTRAL 50% WIDTH)\n<size=9.5>Full 100% Minimum Obstacle Clearance (1,000 FT / 300 M) applies across the entire primary area width.</size>"
                    : $"SECONDARY AREA (OUTER 25% WIDTH)\n<size=9.5>Linear MOC taper: MOC reduces linearly from 100% at inner edge down to 0% at outer boundary. Current: <b>{mocPct:F0}% ({mocFt:F0} FT)</b>.</size>";

                labFormulaText.text = $"<b>OBSTACLE LATERAL OFFSET:</b> {latPct:F0}% of Corridor Half-Width\n" +
                                      $"<b>CROSS-SECTION POSITION:</b> {posPct:F0}% Along Approach\n" +
                                      $"<b>PROTECTED ZONE & MOC:</b>\n{zoneStr}";
                return;
            }

            if (activeSceneData.id == 10)
            {
                var s11 = FindFirstObjectByType<Slide11_StandardTerminalArrivalController>();
                string legName = "LOREL -> BEXIL (10,000 FT -> 6,000 FT)";
                float altFt = 10000f;
                float spdKt = 250f;
                float distToIAFNM = 12f;
                bool isTerminated = false;

                if (s11 != null)
                {
                    s11.GetActiveTelemetry(out legName, out altFt, out spdKt, out distToIAFNM, out isTerminated);
                }

                string terminationRule = isTerminated
                    ? "STAR OFFICIALLY TERMINATED AT IAF DELTA (2,000 FT)\n<size=9.5>Per ICAO Doc 8168 & Oxford ATPL Figure 8.7: The Standard Terminal Arrival Route ends at the Initial Approach Fix (IAF). An Instrument Approach Procedure (IAP) or holding pattern begins here.</size>"
                    : "STANDARD TERMINAL ARRIVAL IN PROGRESS\n<size=9.5>Cruising descent following step-down altitude gates (10,000 FT -> 6,000 FT -> 3,000 FT -> 2,000 FT) & speed restrictions down to IAF.</size>";

                labFormulaText.text = $"<b>ACTIVE LEG:</b> {legName}\n" +
                                      $"<b>ALTITUDE / SPEED:</b> {altFt:F0} FT MSL | {spdKt:F0} KT IAS\n" +
                                      $"<b>DISTANCE TO IAF:</b> {distToIAFNM:F1} NM\n" +
                                      $"<b>ATPL DOC 8168 MANDATE:</b>\n{terminationRule}";
                return;
            }

            if (activeSceneData.id == 11)
            {
                var s12 = FindFirstObjectByType<Slide12_FiveApproachSegmentsController>();
                string segName = "1. INITIAL APPROACH (IAF -> IF)";
                float altFt = 5000f;
                float spdKt = 210f;
                string mocBuffer = "300 m (984 ft) Obstacle Clearance";
                string configState = "Speed Reduction & Course Alignment";

                if (s12 != null)
                {
                    s12.GetActiveTelemetry(out segName, out altFt, out spdKt, out mocBuffer, out configState);
                }

                labFormulaText.text = $"<b>SEGMENT:</b> {segName}\n" +
                                      $"<b>ALTITUDE / IAS:</b> {altFt:F0} FT | {spdKt:F0} KT\n" +
                                      $"<b>CONFIGURATION:</b> {configState}\n" +
                                      $"<b>ICAO DOC 8168 BUFFER:</b> {mocBuffer}";
                return;
            }

            if (activeSceneData.id == 12)
            {
                var s13 = FindFirstObjectByType<Slide13_MinimaDatumStackerController>();
                string facilityStr = "VOR/DME (SysMin: 250 FT)";
                float obsFt = 180f;
                float mocFt = 246f;
                float ochFt = 426f;
                float sysMinFt = 250f;
                float mdhFt = 430f;
                float mdaFt = 880f;
                float gsKt = 140f;
                float rodFtMin = 728f;
                string datumStr = "AD Elevation (450 FT MSL)";
                bool isPrecision = false;

                if (s13 != null)
                {
                    facilityStr = $"{s13.ActiveFacility} (SysMin: {s13.SystemMinimumFt} FT)";
                    obsFt = s13.ObstacleHeightFt;
                    mocFt = s13.MocFt;
                    ochFt = s13.OchFt;
                    sysMinFt = s13.SystemMinimumFt;
                    mdhFt = s13.GovernedDhOrMdhFt;
                    mdaFt = s13.FinalDaOrMdaFt;
                    gsKt = s13.GroundSpeedKnots;
                    rodFtMin = s13.RateOfDescentFtMin;
                    datumStr = s13.IsThresholdDepressed ? "THR Elev (438 FT, Depressed > 7ft)" : "AD Elev (450 FT)";
                    isPrecision = s13.IsPrecision;
                }

                string typeLabel = isPrecision ? "PRECISION APPROACH (DA/DH)" : "NON-PRECISION APPROACH (MDA/MDH - HARD FLOOR)";
                labFormulaText.text = $"<b>APPROACH TYPE:</b> {typeLabel}\n" +
                                      $"<b>FACILITY:</b> {facilityStr} | <b>MOC:</b> +{mocFt:F0} FT\n" +
                                      $"<b>OCH FORMULA:</b> Obstacle ({obsFt:F0} FT) + MOC ({mocFt:F0} FT) = {ochFt:F0} FT\n" +
                                      $"<b>GOVERNED MINIMA:</b> {mdhFt:F0} FT AGL ({mdaFt:F0} FT MSL) [Datum: {datumStr}]\n" +
                                      $"<b>3° DESCENT RATE:</b> {rodFtMin:F0} FT/MIN (GS {gsKt:F0} KT × 5.2)";
                labFormulaText.text = labFormulaText.text.Replace("(Fig 8.3)", "").Replace("Fig 8.3", "").Replace("(FIG 8.3)", "");
                return;
            }

            if (activeSceneData.id == 13)
            {
                var s14 = FindFirstObjectByType<Slide14_TrackReversalsController>();
                float speedKt = s14 != null ? s14.FlightSpeedKnots : 150f;
                float heading = s14 != null ? s14.CurrentHeading : 0f;
                float bank = s14 != null ? s14.CurrentBankAngle : 0f;
                string phase = s14 != null ? s14.CurrentPhaseDescription : "Overhead VOR";
                string procName = s14 != null ? s14.ActiveType switch
                {
                    Slide14ReversalType.Turn45_180 => "45°/180° Procedure Turn",
                    Slide14ReversalType.Turn80_260 => "80°/260° Procedure Turn",
                    Slide14ReversalType.BaseTurn => "Base Turn / Teardrop",
                    Slide14ReversalType.Racetrack => "Racetrack Pattern",
                    _ => "Procedure Turn"
                } : "45°/180° Procedure Turn";
                float rate1Bank = Mathf.Min(25f, (speedKt / 10f) + 7f);

                labFormulaText.text = $"<b>PROCEDURE:</b> {procName} | <b>NAV FACILITY:</b> VOR 'VHP1 (1)'\n" +
                                      $"<b>RATE 1 BANK FORMULA:</b> TAS/10 + 7 = ({speedKt:F0}/10 + 7) = {rate1Bank:F0}° (Max 25° per Oxford Ch 8)\n" +
                                      $"<b>ACTIVE FLIGHT PHASE:</b> {phase}\n" +
                                      $"<b>CURRENT HEADING:</b> {heading:000}° MAG | <b>BANK ANGLE:</b> {bank:F1}°\n" +
                                      $"<b>PROTECTED AIRSPACE:</b> Continuous procedural track anchored dynamically to VOR threshold alignment.";
                labFormulaText.text = labFormulaText.text.Replace("(Fig 8.3)", "").Replace("Fig 8.3", "").Replace("(FIG 8.3)", "");
                return;
            }

            if (activeSceneData.id == 15)
            {
                var s16 = FindFirstObjectByType<Slide16_RNAVBasicTController>();
                string routeName = s16 != null ? s16.ActiveRoute switch
                {
                    BasicTRoute.RightTurnEntry => "IAF-RIGHT (Moved Ahead)",
                    BasicTRoute.LeftTurnEntry => "IAF-LEFT (Mirrored Basic-T)",
                    BasicTRoute.CenterStraightIn => "IAF-CENTER (Direct Intermediate Track)",
                    _ => "Basic-T Route"
                } : "IAF-RIGHT";
                string minStr = s16 != null ? s16.ActiveMinimaMode switch
                {
                    RNAVMinimaMode.LPV => "LPV (200 FT Cat I DA | SBAS ANGULAR)",
                    RNAVMinimaMode.LNAV_VNAV => "LNAV/VNAV (350 FT DA | BARO-VNAV APV)",
                    RNAVMinimaMode.LNAV => "LNAV (480 FT MDA | 2D NPA HARD FLOOR)",
                    _ => "LPV"
                } : "LPV";
                string phaseStr = s16 != null ? s16.ActivePhaseDescription : "RNAV (GNSS) Approach";
                float hdg = s16 != null ? s16.CurrentHeading : 0f;
                float bnk = s16 != null ? s16.CurrentBankAngle : 0f;

                labFormulaText.text = $"<b>CONSTELLATION:</b> ICAO Basic-T / Y RNAV (Doc 8168) | <b>ENTRY:</b> {routeName}\n" +
                                      $"<b>ACTIVE CAPABILITY:</b> {minStr}\n" +
                                      $"<b>PHASE:</b> {phaseStr}\n" +
                                      $"<b>HEADING:</b> {hdg:000}° MAG | <b>AIRCRAFT BANK:</b> {bnk:F1}°\n" +
                                      $"<b>RNP ACCURACY:</b> 0.3 NM Final Approach Segment Protected Airspace";
                return;
            }

            string raw = activeSceneData.formulaTemplate;
            if (string.IsNullOrEmpty(raw))
            {
                labFormulaText.text = GetSlideTextContent(activeSceneData.id, activeSceneData.theory);
                return;
            }

            string formatted = raw.Replace("{val1}", v1.ToString("F1")).Replace("{val2}", v2.ToString("F1"));
            labFormulaText.text = formatted;
        }


        public void UpdateTelemetry(int xp, int safety, PilotRank rank)
        {
            if (xpFill != null) xpFill.fillAmount = (float)xp / 1600f;
            if (xpText != null) xpText.text = $"XP: {xp} / 1600";

            if (safetyMarginFill != null)
            {
                float ratio = (float)safety / 100f;
                safetyMarginFill.fillAmount = ratio;
                safetyMarginFill.color = Color.Lerp(new Color(1f, 0.2f, 0.2f), new Color(0f, 1f, 0.5f), ratio);
            }
            if (safetyMarginText != null) safetyMarginText.text = $"SAFETY: {safety}%";

            if (rankText != null)
            {
                rankText.text = $"RANK: {ATPL_MasterController.Instance.GetRankTitle(rank)}";
            }
        }

        public void PopulateLeftSidebar(List<ATPLSceneData> scenes)
        {
            if (leftScrollContent == null) return;

            // Clear previous cards (both spawned and any static children)
            for (int i = leftScrollContent.childCount - 1; i >= 0; i--)
            {
                Destroy(leftScrollContent.GetChild(i).gameObject);
            }
            spawnedCards.Clear();

            var font = labTitleText != null ? labTitleText.font : null;

            for (int i = 0; i < scenes.Count; i++)
            {
                int index = i;
                GameObject cardObj = new GameObject($"Card_Scene_{i + 1}");
                cardObj.transform.SetParent(leftScrollContent, false);

                RectTransform rt = cardObj.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(250f, 60f);

                Image bg = cardObj.AddComponent<Image>();
                bg.color = new Color(0.08f, 0.12f, 0.18f, 0.85f);

                Button btn = cardObj.AddComponent<Button>();
                btn.targetGraphic = bg;
                btn.onClick.AddListener(() => ATPL_MasterController.Instance.JumpToSlide(index));

                // Card text
                GameObject textObj = new GameObject("Text");
                textObj.transform.SetParent(cardObj.transform, false);
                RectTransform textRt = textObj.AddComponent<RectTransform>();
                textRt.anchorMin = Vector2.zero;
                textRt.anchorMax = Vector2.one;
                textRt.offsetMin = new Vector2(10f, 4f);
                textRt.offsetMax = new Vector2(-10f, -4f);

                TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
                if (font != null) tmp.font = font;
                tmp.fontSize = 11f;
                tmp.text = $"<color=#00E5FF>SCENE {scenes[i].id:00}</color>\n<b>{scenes[i].title}</b>";
                tmp.overflowMode = TextOverflowModes.Ellipsis;

                spawnedCards.Add(cardObj);
            }
        }

        public void UpdateLeftSidebar(int activeIndex, bool[] completed)
        {
            for (int i = 0; i < spawnedCards.Count; i++)
            {
                if (spawnedCards[i] == null) continue;
                Image bg = spawnedCards[i].GetComponent<Image>();
                TextMeshProUGUI tmp = spawnedCards[i].GetComponentInChildren<TextMeshProUGUI>();

                bool isActive = (i == activeIndex);
                bool isDone = (completed != null && i < completed.Length && completed[i]);

                if (bg != null)
                {
                    bg.color = isActive ? new Color(0.1f, 0.25f, 0.4f, 0.95f) : new Color(0.06f, 0.09f, 0.14f, 0.85f);
                }

                if (tmp != null && activeSceneData != null)
                {
                    string status = isDone ? "<color=#00FF88> [DONE]</color>" : "";
                    string prefix = isActive ? "<color=#FFCC00>> </color>" : "";
                    tmp.text = $"{prefix}<color=#00E5FF>SCENE {i + 1:00}</color>{status}\n<b>{ATPL_CurriculumDatabase.GetScenes()[i].title}</b>";
                }
            }
        }
    }
}

