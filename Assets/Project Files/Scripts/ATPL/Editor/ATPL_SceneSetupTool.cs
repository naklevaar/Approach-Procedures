using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

namespace ATPL.Core.Editor
{
    public class ATPL_SceneSetupTool : UnityEditor.Editor
    {
        [MenuItem("ATPL Engine/1-Click Build Scene", false, 1)]
        public static void BuildSceneHierarchy()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[ATPL Engine] Cannot build scene hierarchy during Play Mode. Please exit Play Mode first.");
                return;
            }

            // 1. Ensure EventSystem exists
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
            }

            // 2. Find or Create Target Aircraft
            Transform aircraft = null;
            GameObject planeObj = GameObject.Find("Low Poly Filler Flight");
            if (planeObj == null) planeObj = GameObject.Find("Low Poly Filler Flight (5)");
            if (planeObj != null) aircraft = planeObj.transform;

            // 3. Find or Create ATPL_Systems
            GameObject systemsRoot = GameObject.Find("ATPL_Systems");
            if (systemsRoot == null)
            {
                systemsRoot = new GameObject("ATPL_Systems");
                Undo.RegisterCreatedObjectUndo(systemsRoot, "Create ATPL Systems");
            }

            ATPL_MasterController master = GetOrAddComponent<ATPL_MasterController>(systemsRoot);
            ATPL_CameraController camCtrl = GetOrAddComponent<ATPL_CameraController>(systemsRoot);
            ATPL_AvionicsHUD hud = GetOrAddComponent<ATPL_AvionicsHUD>(systemsRoot);
            ATPL_ProceduralDioramaManager diorama = GetOrAddComponent<ATPL_ProceduralDioramaManager>(systemsRoot);
            Slide01_ProblemFramingController s01 = GetOrAddComponent<Slide01_ProblemFramingController>(systemsRoot);
            Slide02_StraightInAndMinimaController s02 = GetOrAddComponent<Slide02_StraightInAndMinimaController>(systemsRoot);
            ATPL_UIManager ui = GetOrAddComponent<ATPL_UIManager>(systemsRoot);

            // 4. Create or Setup Canvas
            Canvas canvas = FindFirstObjectByType<Canvas>();
            GameObject canvasObj;
            if (canvas == null)
            {
                canvasObj = new GameObject("ATPL_Canvas");
                canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                canvasObj.AddComponent<GraphicRaycaster>();
                Undo.RegisterCreatedObjectUndo(canvasObj, "Create Canvas");
            }
            else
            {
                canvasObj = canvas.gameObject;
            }

            // Clean previous generated UI under Canvas if present
            Transform oldUI = canvasObj.transform.Find("ATPL_UI_Root");
            if (oldUI != null) DestroyImmediate(oldUI.gameObject);

            GameObject uiRoot = new GameObject("ATPL_UI_Root", typeof(RectTransform));
            uiRoot.transform.SetParent(canvasObj.transform, false);
            StretchFull(uiRoot.GetComponent<RectTransform>());

            // Parallel Runways UI Overlay Badges
            GameObject parallelOverlay = new GameObject("ParallelRunwaysOverlay", typeof(RectTransform));
            parallelOverlay.transform.SetParent(uiRoot.transform, false);
            StretchFull(parallelOverlay.GetComponent<RectTransform>());

            GameObject tag1 = CreatePanel(parallelOverlay.transform, "Parallel_RWY_09L_Tag", new Color(0.04f, 0.12f, 0.22f, 0.92f));
            RectTransform rt1 = tag1.GetComponent<RectTransform>();
            rt1.anchorMin = new Vector2(0.35f, 0.52f);
            rt1.anchorMax = new Vector2(0.35f, 0.52f);
            rt1.pivot = new Vector2(0.5f, 0.5f);
            rt1.sizeDelta = new Vector2(200f, 55f);
            CreateText(tag1.transform, "Label", "<b>RUNWAY 09L</b>\n<size=10><color=#00E5FF>CAT II / III SYSTEM</color></size>", 12f, FontStyles.Normal, Color.white);

            GameObject tag2 = CreatePanel(parallelOverlay.transform, "Parallel_RWY_09R_Tag", new Color(0.18f, 0.12f, 0.04f, 0.92f));
            RectTransform rt2 = tag2.GetComponent<RectTransform>();
            rt2.anchorMin = new Vector2(0.65f, 0.52f);
            rt2.anchorMax = new Vector2(0.65f, 0.52f);
            rt2.pivot = new Vector2(0.5f, 0.5f);
            rt2.sizeDelta = new Vector2(200f, 55f);
            CreateText(tag2.transform, "Label", "<b>RUNWAY 09R</b>\n<size=10><color=#FFD700>PARALLEL RUNWAY</color></size>", 12f, FontStyles.Normal, Color.white);

            tag1.SetActive(false);
            tag2.SetActive(false);

            // --- A. TOP BAR (Height 58px) ---
            GameObject topBar = CreatePanel(uiRoot.transform, "TopBar", new Color(0.04f, 0.07f, 0.12f, 0.95f));
            RectTransform topRt = topBar.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0f, 1f);
            topRt.anchorMax = new Vector2(1f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.sizeDelta = new Vector2(0f, 58f);

            // Title
            TextMeshProUGUI titleTmp = CreateText(topBar.transform, "Title", "ATPL FLIGHT DECK // APPROACH PROCEDURES 3D", 14f, FontStyles.Bold, new Color(0f, 0.9f, 1f));
            AnchorLeft(titleTmp.rectTransform, 16f, 0f, 380f, 40f);

            // Phase Text
            TextMeshProUGUI phaseTmp = CreateText(topBar.transform, "PhaseText", "PHASE 1 OF 4 // SCENE 1 OF 16", 11f, FontStyles.Normal, Color.gray);
            AnchorLeft(phaseTmp.rectTransform, 410f, 0f, 260f, 40f);

            // Pilot Rank Text
            TextMeshProUGUI rankTmp = CreateText(topBar.transform, "RankText", "RANK: CADET FIRST OFFICER", 12f, FontStyles.Bold, new Color(1f, 0.8f, 0.2f));
            AnchorRight(rankTmp.rectTransform, -580f, 0f, 240f, 40f);

            // XP Bar
            GameObject xpGroup = CreatePanel(topBar.transform, "XPGroup", new Color(0.1f, 0.15f, 0.22f, 0.8f));
            AnchorRight(xpGroup.GetComponent<RectTransform>(), -320f, 0f, 220f, 26f);
            GameObject xpFillObj = CreatePanel(xpGroup.transform, "XPFill", new Color(0f, 0.7f, 1f, 1f));
            Image xpFillImg = xpFillObj.GetComponent<Image>();
            xpFillImg.type = Image.Type.Filled;
            xpFillImg.fillMethod = Image.FillMethod.Horizontal;
            xpFillImg.fillAmount = 0.1f;
            StretchFull(xpFillObj.GetComponent<RectTransform>());
            TextMeshProUGUI xpTmp = CreateText(xpGroup.transform, "XPText", "XP: 100 / 1600", 11f, FontStyles.Bold, Color.white);
            CenterInParent(xpTmp.rectTransform);

            // Safety Margin Bar
            GameObject safetyGroup = CreatePanel(topBar.transform, "SafetyGroup", new Color(0.1f, 0.15f, 0.22f, 0.8f));
            AnchorRight(safetyGroup.GetComponent<RectTransform>(), -70f, 0f, 220f, 26f);
            GameObject safetyFillObj = CreatePanel(safetyGroup.transform, "SafetyFill", new Color(0f, 1f, 0.5f, 1f));
            Image safetyFillImg = safetyFillObj.GetComponent<Image>();
            safetyFillImg.type = Image.Type.Filled;
            safetyFillImg.fillMethod = Image.FillMethod.Horizontal;
            safetyFillImg.fillAmount = 1.0f;
            StretchFull(safetyFillObj.GetComponent<RectTransform>());
            TextMeshProUGUI safetyTmp = CreateText(safetyGroup.transform, "SafetyText", "SAFETY: 100%", 11f, FontStyles.Bold, Color.white);
            CenterInParent(safetyTmp.rectTransform);

            // --- B. CAMERA QUICK BAR (Top-Left under Top Bar) ---
            GameObject camBar = CreatePanel(uiRoot.transform, "CameraQuickBar", new Color(0.04f, 0.07f, 0.12f, 0.85f));
            RectTransform camBarRt = camBar.GetComponent<RectTransform>();
            camBarRt.anchorMin = new Vector2(0f, 1f);
            camBarRt.anchorMax = new Vector2(0f, 1f);
            camBarRt.pivot = new Vector2(0f, 1f);
            camBarRt.anchoredPosition = new Vector2(304f, -68f);
            camBarRt.sizeDelta = new Vector2(580f, 42f);

            HorizontalLayoutGroup camHlg = camBar.AddComponent<HorizontalLayoutGroup>();
            camHlg.padding = new RectOffset(6, 6, 6, 6);
            camHlg.spacing = 8f;
            camHlg.childForceExpandWidth = true;
            camHlg.childForceExpandHeight = true;

            Button btnCockpit = CreateButton(camBar.transform, "BtnCockpit", "1. COCKPIT POV", new Color(0.12f, 0.2f, 0.3f));
            Button btnSide = CreateButton(camBar.transform, "BtnSide", "2. SIDE PROFILE", new Color(0.12f, 0.2f, 0.3f));
            Button btnTop = CreateButton(camBar.transform, "BtnTop", "3. TOP RADAR", new Color(0.12f, 0.2f, 0.3f));
            Button btnPause = CreateButton(camBar.transform, "BtnPlayPause", "PAUSE", new Color(0.25f, 0.15f, 0.35f));

            // --- C. LEFT SIDEBAR (Scrollable 16-Slide List) ---
            GameObject leftSidebar = CreatePanel(uiRoot.transform, "LeftSidebar", new Color(0.04f, 0.07f, 0.12f, 0.92f));
            RectTransform leftRt = leftSidebar.GetComponent<RectTransform>();
            leftRt.anchorMin = new Vector2(0f, 0f);
            leftRt.anchorMax = new Vector2(0f, 1f);
            leftRt.pivot = new Vector2(0f, 0.5f);
            leftRt.anchoredPosition = new Vector2(12f, -34f);
            leftRt.sizeDelta = new Vector2(280f, -80f);

            // Left Header
            TextMeshProUGUI leftHeader = CreateText(leftSidebar.transform, "Header", "CURRICULUM PHASES (1-16)", 13f, FontStyles.Bold, new Color(0f, 0.85f, 1f));
            AnchorTop(leftHeader.rectTransform, 0f, -14f, 250f, 30f);

            // Left ScrollRect
            GameObject scrollObj = new GameObject("ScrollArea", typeof(RectTransform), typeof(ScrollRect));
            scrollObj.transform.SetParent(leftSidebar.transform, false);
            RectTransform scrollRt = scrollObj.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0f, 0f);
            scrollRt.anchorMax = new Vector2(1f, 1f);
            scrollRt.offsetMin = new Vector2(10f, 10f);
            scrollRt.offsetMax = new Vector2(-10f, -50f);

            ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;

            GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
            viewport.transform.SetParent(scrollObj.transform, false);
            StretchFull(viewport.GetComponent<RectTransform>());
            viewport.GetComponent<Image>().color = Color.clear;
            sr.viewport = viewport.GetComponent<RectTransform>();

            GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.sizeDelta = new Vector2(0f, 0f);

            VerticalLayoutGroup contentVlg = content.GetComponent<VerticalLayoutGroup>();
            contentVlg.spacing = 6f;
            contentVlg.padding = new RectOffset(4, 4, 4, 4);
            contentVlg.childForceExpandWidth = true;
            contentVlg.childForceExpandHeight = false;

            ContentSizeFitter csf = content.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = contentRt;

            // --- D. RIGHT DRAWER (Width 430px) ---
            GameObject rightDrawer = CreatePanel(uiRoot.transform, "RightDrawer", new Color(0.04f, 0.07f, 0.12f, 0.94f));
            RectTransform rightRt = rightDrawer.GetComponent<RectTransform>();
            rightRt.anchorMin = new Vector2(1f, 0f);
            rightRt.anchorMax = new Vector2(1f, 1f);
            rightRt.pivot = new Vector2(1f, 0.5f);
            rightRt.anchoredPosition = new Vector2(-12f, -34f);
            rightRt.sizeDelta = new Vector2(430f, -80f);

            // Tab Bar
            GameObject tabBar = CreatePanel(rightDrawer.transform, "TabBar", new Color(0.08f, 0.12f, 0.18f, 1f));
            RectTransform tabRt = tabBar.GetComponent<RectTransform>();
            tabRt.anchorMin = new Vector2(0f, 1f);
            tabRt.anchorMax = new Vector2(1f, 1f);
            tabRt.pivot = new Vector2(0.5f, 1f);
            tabRt.sizeDelta = new Vector2(0f, 40f);

            HorizontalLayoutGroup tabHlg = tabBar.AddComponent<HorizontalLayoutGroup>();
            tabHlg.padding = new RectOffset(4, 4, 4, 4);
            tabHlg.spacing = 6f;
            tabHlg.childForceExpandWidth = true;
            tabHlg.childForceExpandHeight = true;

            Button tabLab = CreateButton(tabBar.transform, "TabLab", "LAB EXPERIMENT", new Color(0.1f, 0.3f, 0.5f));
            Button tabVO = CreateButton(tabBar.transform, "TabVO", "CAPT VANCE VO", new Color(0.12f, 0.18f, 0.28f));
            Button tabCrew = CreateButton(tabBar.transform, "TabCrew", "CREW ROLES", new Color(0.12f, 0.18f, 0.28f));

            // Right Scroll Body
            GameObject rightScrollObj = new GameObject("RightScrollArea", typeof(RectTransform), typeof(ScrollRect));
            rightScrollObj.transform.SetParent(rightDrawer.transform, false);
            RectTransform rightScrollRt = rightScrollObj.GetComponent<RectTransform>();
            rightScrollRt.anchorMin = new Vector2(0f, 0f);
            rightScrollRt.anchorMax = new Vector2(1f, 1f);
            rightScrollRt.offsetMin = new Vector2(10f, 54f); // Leave room for sticky bottom nav
            rightScrollRt.offsetMax = new Vector2(-10f, -48f);

            ScrollRect rightSr = rightScrollObj.GetComponent<ScrollRect>();
            rightSr.horizontal = false;
            rightSr.vertical = true;

            GameObject rightViewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
            rightViewport.transform.SetParent(rightScrollObj.transform, false);
            StretchFull(rightViewport.GetComponent<RectTransform>());
            rightViewport.GetComponent<Image>().color = Color.clear;
            rightSr.viewport = rightViewport.GetComponent<RectTransform>();

            GameObject rightContent = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            rightContent.transform.SetParent(rightViewport.transform, false);
            RectTransform rightContentRt = rightContent.GetComponent<RectTransform>();
            rightContentRt.anchorMin = new Vector2(0f, 1f);
            rightContentRt.anchorMax = new Vector2(1f, 1f);
            rightContentRt.pivot = new Vector2(0.5f, 1f);
            rightContentRt.sizeDelta = new Vector2(0f, 0f);

            VerticalLayoutGroup rightVlg = rightContent.GetComponent<VerticalLayoutGroup>();
            rightVlg.spacing = 12f;
            rightVlg.padding = new RectOffset(6, 6, 6, 6);
            rightVlg.childForceExpandWidth = true;
            rightVlg.childForceExpandHeight = false;

            ContentSizeFitter rightCsf = rightContent.GetComponent<ContentSizeFitter>();
            rightCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            rightSr.content = rightContentRt;

            // Panel 1: Lab Content
            GameObject pnlLab = CreatePanel(rightContent.transform, "LabContent", Color.clear);
            VerticalLayoutGroup labVlg = pnlLab.AddComponent<VerticalLayoutGroup>();
            labVlg.spacing = 8f;
            pnlLab.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TextMeshProUGUI labTitle = CreateText(pnlLab.transform, "LabTitle", "SCENE TITLE", 16f, FontStyles.Bold, Color.white);
            TextMeshProUGUI labFigRef = CreateText(pnlLab.transform, "LabFigRef", "Figure Reference", 11f, FontStyles.Italic, new Color(0f, 0.9f, 1f));
            TextMeshProUGUI labSub = CreateText(pnlLab.transform, "LabSub", "Subtitle", 12f, FontStyles.Normal, Color.gray);

            // --- Slide 01 Scenario Controls Panel (4 Discrete Buttons) ---
            GameObject s1ScenarioPnl = CreatePanel(pnlLab.transform, "Slide01ScenarioPanel", new Color(0.06f, 0.1f, 0.16f, 0.9f));
            VerticalLayoutGroup s1Vlg = s1ScenarioPnl.AddComponent<VerticalLayoutGroup>();
            s1Vlg.padding = new RectOffset(8, 8, 8, 8);
            s1Vlg.spacing = 6f;
            s1ScenarioPnl.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            CreateText(s1ScenarioPnl.transform, "Header", "VISUAL CONDITIONS // 4-STAGE SELECTOR", 11f, FontStyles.Bold, new Color(0f, 0.9f, 1f));

            Button btnClear = CreateButton(s1ScenarioPnl.transform, "BtnClearView", "CLEAR VIEW (DAY VMC)", new Color(0f, 0.85f, 1f));
            Button btnFog = CreateButton(s1ScenarioPnl.transform, "BtnFogView", "FOG VIEW (0.001 DENSITY)", new Color(0.12f, 0.18f, 0.28f));
            Button btnNight = CreateButton(s1ScenarioPnl.transform, "BtnNightView", "NIGHT VIEW (COSMIC HDR)", new Color(0.12f, 0.18f, 0.28f));
            Button btnParallel = CreateButton(s1ScenarioPnl.transform, "BtnParallelRwys", "PARALLEL RWYS (OVERVIEW)", new Color(0.12f, 0.18f, 0.28f));

            // --- Slide 02 Alignment & Minima Controls Panel ---
            GameObject s2Panel = CreatePanel(pnlLab.transform, "Slide02ControlsPanel", new Color(0.06f, 0.1f, 0.16f, 0.9f));
            VerticalLayoutGroup s2Vlg = s2Panel.AddComponent<VerticalLayoutGroup>();
            s2Vlg.padding = new RectOffset(8, 8, 8, 8);
            s2Vlg.spacing = 6f;
            s2Panel.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            CreateText(s2Panel.transform, "Header", "ALIGNMENT & MINIMA GATES // SCENE 2", 11f, FontStyles.Bold, new Color(0f, 0.9f, 1f));

            // Slider for Track Angle
            GameObject slGroupS2 = CreateSliderGroup(s2Panel.transform, "SliderGroupS2Angle", "Final Approach Track Offset Angle", out Slider slS2Angle, out TextMeshProUGUI slS2Lbl, out TextMeshProUGUI slS2Val);
            slS2Angle.minValue = 0f;
            slS2Angle.maxValue = 45f;
            slS2Angle.value = 15f;
            slS2Val.text = "15° (Straight-In ≤30°)";

            // Slider for Point 3 Z Offset (Pilot fine-tuning live)
            GameObject slGroupS2P3Z = CreateSliderGroup(s2Panel.transform, "SliderGroupS2Point3Z", "3rd Point Z Offset", out Slider slS2Point3Z, out TextMeshProUGUI slS2P3ZLbl, out TextMeshProUGUI slS2Point3ZVal);
            slS2Point3Z.minValue = 0f;
            slS2Point3Z.maxValue = 2000f;
            slS2Point3Z.value = 600f;
            slS2Point3ZVal.text = "+600m";

            // 2 Buttons for Minima Mode
            GameObject btnGridS2 = new GameObject("MinimaButtonsGrid", typeof(RectTransform));
            btnGridS2.transform.SetParent(s2Panel.transform, false);
            HorizontalLayoutGroup hlgS2 = btnGridS2.AddComponent<HorizontalLayoutGroup>();
            hlgS2.spacing = 6f;
            hlgS2.childControlWidth = true;
            hlgS2.childControlHeight = true;
            hlgS2.childForceExpandWidth = true;
            btnGridS2.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 38f);

            Button btnDA = CreateButton(btnGridS2.transform, "BtnHighlightDA", "HIGHLIGHT DA/DH (PA)", new Color(0f, 0.85f, 1f));
            Button btnMDA = CreateButton(btnGridS2.transform, "BtnHighlightMDA", "HIGHLIGHT MDA/MDH (NPA)", new Color(0.12f, 0.18f, 0.28f));

            s2Panel.SetActive(false); // Initially hidden until Scene 2 is active

            // Sliders
            GameObject slGroup1 = CreateSliderGroup(pnlLab.transform, "SliderGroup1", "Parameter 1", out Slider sl1, out TextMeshProUGUI slLbl1, out TextMeshProUGUI slVal1);
            GameObject slGroup2 = CreateSliderGroup(pnlLab.transform, "SliderGroup2", "Parameter 2", out Slider sl2, out TextMeshProUGUI slLbl2, out TextMeshProUGUI slVal2);

            // Formula Text Box
            GameObject formulaBox = CreatePanel(pnlLab.transform, "FormulaBox", new Color(0.08f, 0.12f, 0.2f, 0.8f));
            formulaBox.AddComponent<VerticalLayoutGroup>().padding = new RectOffset(10, 10, 8, 8);
            formulaBox.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            TextMeshProUGUI formulaTmp = CreateText(formulaBox.transform, "FormulaText", "Active Formula & Dynamic Output", 12f, FontStyles.Normal, new Color(0.9f, 0.9f, 0.9f));

            // Panel 2: VO Content
            GameObject pnlVO = CreatePanel(rightContent.transform, "VOContent", Color.clear);
            pnlVO.AddComponent<VerticalLayoutGroup>().spacing = 8f;
            pnlVO.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            pnlVO.SetActive(false);

            TextMeshProUGUI voTmp = CreateText(pnlVO.transform, "VONarration", "Captain Vance Briefing...", 12f, FontStyles.Normal, new Color(0.9f, 0.9f, 0.9f));
            Button btnReplay = CreateButton(pnlVO.transform, "BtnReplay", "REPLAY CAPT. VANCE VO", new Color(0.12f, 0.2f, 0.35f));

            // Panel 3: Crew Roles Content
            GameObject pnlCrew = CreatePanel(rightContent.transform, "CrewContent", Color.clear);
            pnlCrew.AddComponent<VerticalLayoutGroup>().spacing = 8f;
            pnlCrew.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            pnlCrew.SetActive(false);

            TextMeshProUGUI pfTmp = CreateText(pnlCrew.transform, "PFRole", "<b>PF (Pilot Flying):</b> Flying aircraft...", 12f, FontStyles.Normal, Color.white);
            TextMeshProUGUI pmTmp = CreateText(pnlCrew.transform, "PMRole", "<b>PM (Pilot Monitoring):</b> Altitude checks...", 12f, FontStyles.Normal, Color.white);
            TextMeshProUGUI atcTmp = CreateText(pnlCrew.transform, "ATCRole", "<b>ATC:</b> Approach clearance...", 12f, FontStyles.Normal, Color.white);

            // ATPL Quiz Card
            GameObject quizCard = CreatePanel(rightContent.transform, "QuizCard", new Color(0.08f, 0.12f, 0.18f, 1f));
            VerticalLayoutGroup quizVlg = quizCard.AddComponent<VerticalLayoutGroup>();
            quizVlg.padding = new RectOffset(10, 10, 10, 10);
            quizVlg.spacing = 8f;
            quizCard.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TextMeshProUGUI quizHeader = CreateText(quizCard.transform, "QuizHeader", "ATPL KNOWLEDGE CHECK", 13f, FontStyles.Bold, new Color(1f, 0.8f, 0.2f));
            TextMeshProUGUI quizQ = CreateText(quizCard.transform, "QuizQuestion", "Question text...", 12f, FontStyles.Normal, Color.white);

            Button optA = CreateButton(quizCard.transform, "OptA", "Option A", new Color(0.12f, 0.18f, 0.28f));
            Button optB = CreateButton(quizCard.transform, "OptB", "Option B", new Color(0.12f, 0.18f, 0.28f));
            Button optC = CreateButton(quizCard.transform, "OptC", "Option C", new Color(0.12f, 0.18f, 0.28f));

            GameObject fbPanel = CreatePanel(quizCard.transform, "FeedbackPanel", new Color(0.04f, 0.08f, 0.14f, 0.95f));
            fbPanel.AddComponent<VerticalLayoutGroup>().padding = new RectOffset(8, 8, 8, 8);
            fbPanel.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            TextMeshProUGUI fbTmp = CreateText(fbPanel.transform, "FeedbackText", "Feedback explanation...", 11f, FontStyles.Normal, Color.white);
            fbPanel.SetActive(false);

            // Sticky Bottom Navigation Bar
            GameObject stickyNav = CreatePanel(rightDrawer.transform, "StickyNav", new Color(0.06f, 0.09f, 0.14f, 1f));
            RectTransform stickyRt = stickyNav.GetComponent<RectTransform>();
            stickyRt.anchorMin = new Vector2(0f, 0f);
            stickyRt.anchorMax = new Vector2(1f, 0f);
            stickyRt.pivot = new Vector2(0.5f, 0f);
            stickyRt.sizeDelta = new Vector2(0f, 48f);

            HorizontalLayoutGroup navHlg = stickyNav.AddComponent<HorizontalLayoutGroup>();
            navHlg.padding = new RectOffset(6, 6, 6, 6);
            navHlg.spacing = 8f;
            navHlg.childForceExpandWidth = true;
            navHlg.childForceExpandHeight = true;

            Button btnPrev = CreateButton(stickyNav.transform, "BtnPrev", "< PREVIOUS SCENE", new Color(0.15f, 0.2f, 0.3f));
            Button btnNext = CreateButton(stickyNav.transform, "BtnNext", "NEXT SCENE >", new Color(0f, 0.5f, 0.8f));

            // --- E. HSI INSTRUMENT MODAL (Bottom-Left) ---
            GameObject hsiModal = CreatePanel(uiRoot.transform, "HSI_Modal", new Color(0.04f, 0.07f, 0.12f, 0.94f));
            RectTransform hsiRt = hsiModal.GetComponent<RectTransform>();
            hsiRt.anchorMin = new Vector2(0f, 0f);
            hsiRt.anchorMax = new Vector2(0f, 0f);
            hsiRt.pivot = new Vector2(0f, 0f);
            hsiRt.anchoredPosition = new Vector2(304f, 16f);
            hsiRt.sizeDelta = new Vector2(245f, 245f);

            // Dial Circle
            GameObject dial = CreatePanel(hsiModal.transform, "CompassDial", new Color(0.08f, 0.12f, 0.18f, 1f));
            RectTransform dialRt = dial.GetComponent<RectTransform>();
            CenterInParent(dialRt);
            dialRt.sizeDelta = new Vector2(170f, 170f);

            // Compass Rose
            GameObject rose = CreatePanel(dial.transform, "CompassRose", new Color(0.15f, 0.22f, 0.32f, 0.5f));
            RectTransform roseRt = rose.GetComponent<RectTransform>();
            StretchFull(roseRt);

            // Needle Crossbars
            GameObject locNeedle = CreatePanel(dial.transform, "LOCNeedle", Color.cyan);
            RectTransform locRt = locNeedle.GetComponent<RectTransform>();
            CenterInParent(locRt);
            locRt.sizeDelta = new Vector2(3f, 140f);

            GameObject gsNeedle = CreatePanel(dial.transform, "GSNeedle", new Color(1f, 0f, 0.8f));
            RectTransform gsRt = gsNeedle.GetComponent<RectTransform>();
            CenterInParent(gsRt);
            gsRt.sizeDelta = new Vector2(140f, 3f);

            // GS OUT Flag
            GameObject gsFlag = CreatePanel(dial.transform, "GS_OUT_Flag", new Color(0.8f, 0.1f, 0.1f, 0.9f));
            RectTransform gsFlagRt = gsFlag.GetComponent<RectTransform>();
            CenterInParent(gsFlagRt);
            gsFlagRt.sizeDelta = new Vector2(70f, 20f);
            TextMeshProUGUI flagTmp = CreateText(gsFlag.transform, "Text", "GS OUT", 10f, FontStyles.Bold, Color.white);
            CenterInParent(flagTmp.rectTransform);
            gsFlag.SetActive(false);

            // Digital Readouts
            TextMeshProUGUI hdgTmp = CreateText(hsiModal.transform, "HdgText", "090°", 12f, FontStyles.Bold, Color.white);
            AnchorTop(hdgTmp.rectTransform, 0f, -8f, 70f, 20f);

            TextMeshProUGUI dmeTmp = CreateText(hsiModal.transform, "DMEText", "DME: 4.2 NM", 11f, FontStyles.Bold, Color.cyan);
            AnchorBottom(dmeTmp.rectTransform, 10f, 8f, 105f, 20f);

            TextMeshProUGUI radAltTmp = CreateText(hsiModal.transform, "RadAltText", "RAD ALT: 1,240 FT", 11f, FontStyles.Bold, Color.green);
            AnchorBottom(radAltTmp.rectTransform, 130f, 8f, 105f, 20f);

            TextMeshProUGUI minTmp = CreateText(hsiModal.transform, "MinimaText", "MINIMA: 200 FT", 10f, FontStyles.Normal, Color.yellow);
            AnchorTop(minTmp.rectTransform, 0f, -220f, 200f, 20f);

            // --- 5. WIRE ALL REFERENCES VIA SERIALIZEDOBJECT ---
            SerializedObject soUI = new SerializedObject(ui);
            soUI.FindProperty("rankText").objectReferenceValue = rankTmp;
            soUI.FindProperty("xpFill").objectReferenceValue = xpFillImg;
            soUI.FindProperty("xpText").objectReferenceValue = xpTmp;
            soUI.FindProperty("safetyMarginFill").objectReferenceValue = safetyFillImg;
            soUI.FindProperty("safetyMarginText").objectReferenceValue = safetyTmp;
            soUI.FindProperty("phaseText").objectReferenceValue = phaseTmp;

            soUI.FindProperty("btnCamCockpit").objectReferenceValue = btnCockpit;
            soUI.FindProperty("btnCamSide").objectReferenceValue = btnSide;
            soUI.FindProperty("btnCamTop").objectReferenceValue = btnTop;
            soUI.FindProperty("btnPlayPause").objectReferenceValue = btnPause;
            soUI.FindProperty("btnPlayPauseText").objectReferenceValue = btnPause.GetComponentInChildren<TextMeshProUGUI>();

            soUI.FindProperty("leftScrollContent").objectReferenceValue = content.transform;

            soUI.FindProperty("tabBtnLab").objectReferenceValue = tabLab;
            soUI.FindProperty("tabBtnVO").objectReferenceValue = tabVO;
            soUI.FindProperty("tabBtnCrew").objectReferenceValue = tabCrew;
            soUI.FindProperty("tabContentLab").objectReferenceValue = pnlLab;
            soUI.FindProperty("tabContentVO").objectReferenceValue = pnlVO;
            soUI.FindProperty("tabContentCrew").objectReferenceValue = pnlCrew;

            soUI.FindProperty("labTitleText").objectReferenceValue = labTitle;
            soUI.FindProperty("labFigRefText").objectReferenceValue = labFigRef;
            soUI.FindProperty("labSubtitleText").objectReferenceValue = labSub;
            soUI.FindProperty("slide01ScenarioPanel").objectReferenceValue = s1ScenarioPnl;
            soUI.FindProperty("btnS1Clear").objectReferenceValue = btnClear;
            soUI.FindProperty("btnS1Fog").objectReferenceValue = btnFog;
            soUI.FindProperty("btnS1Night").objectReferenceValue = btnNight;
            soUI.FindProperty("btnS1Parallel").objectReferenceValue = btnParallel;
            soUI.FindProperty("slide02ControlsPanel").objectReferenceValue = s2Panel;
            soUI.FindProperty("sliderS2Angle").objectReferenceValue = slS2Angle;
            soUI.FindProperty("sliderS2AngleVal").objectReferenceValue = slS2Val;
            soUI.FindProperty("sliderS2Point3Z").objectReferenceValue = slS2Point3Z;
            soUI.FindProperty("sliderS2Point3ZVal").objectReferenceValue = slS2Point3ZVal;
            soUI.FindProperty("btnS2HighlightDA").objectReferenceValue = btnDA;
            soUI.FindProperty("btnS2HighlightMDA").objectReferenceValue = btnMDA;
            soUI.FindProperty("sliderGroup1").objectReferenceValue = slGroup1;
            soUI.FindProperty("sliderLabel1").objectReferenceValue = slLbl1;
            soUI.FindProperty("slider1").objectReferenceValue = sl1;
            soUI.FindProperty("sliderVal1").objectReferenceValue = slVal1;
            soUI.FindProperty("sliderGroup2").objectReferenceValue = slGroup2;
            soUI.FindProperty("sliderLabel2").objectReferenceValue = slLbl2;
            soUI.FindProperty("slider2").objectReferenceValue = sl2;
            soUI.FindProperty("sliderVal2").objectReferenceValue = slVal2;
            soUI.FindProperty("labFormulaText").objectReferenceValue = formulaTmp;

            soUI.FindProperty("voTranscriptText").objectReferenceValue = voTmp;
            soUI.FindProperty("btnReplayVO").objectReferenceValue = btnReplay;

            soUI.FindProperty("pfRoleText").objectReferenceValue = pfTmp;
            soUI.FindProperty("pmRoleText").objectReferenceValue = pmTmp;
            soUI.FindProperty("atcRoleText").objectReferenceValue = atcTmp;

            soUI.FindProperty("quizQuestionText").objectReferenceValue = quizQ;

            SerializedProperty qBtns = soUI.FindProperty("quizOptionButtons");
            qBtns.arraySize = 3;
            qBtns.GetArrayElementAtIndex(0).objectReferenceValue = optA;
            qBtns.GetArrayElementAtIndex(1).objectReferenceValue = optB;
            qBtns.GetArrayElementAtIndex(2).objectReferenceValue = optC;

            SerializedProperty qTxts = soUI.FindProperty("quizOptionTexts");
            qTxts.arraySize = 3;
            qTxts.GetArrayElementAtIndex(0).objectReferenceValue = optA.GetComponentInChildren<TextMeshProUGUI>();
            qTxts.GetArrayElementAtIndex(1).objectReferenceValue = optB.GetComponentInChildren<TextMeshProUGUI>();
            qTxts.GetArrayElementAtIndex(2).objectReferenceValue = optC.GetComponentInChildren<TextMeshProUGUI>();

            soUI.FindProperty("quizFeedbackPanel").objectReferenceValue = fbPanel;
            soUI.FindProperty("quizFeedbackText").objectReferenceValue = fbTmp;

            soUI.FindProperty("btnPrevScene").objectReferenceValue = btnPrev;
            soUI.FindProperty("btnNextScene").objectReferenceValue = btnNext;
            soUI.ApplyModifiedProperties();

            // Wire HUD
            SerializedObject soHUD = new SerializedObject(hud);
            if (aircraft != null) soHUD.FindProperty("aircraftTransform").objectReferenceValue = aircraft;
            soHUD.FindProperty("compassRose").objectReferenceValue = roseRt;
            soHUD.FindProperty("localizerNeedle").objectReferenceValue = locRt;
            soHUD.FindProperty("glideslopeNeedle").objectReferenceValue = gsRt;
            soHUD.FindProperty("glideslopeOutFlag").objectReferenceValue = gsFlag;
            soHUD.FindProperty("dmeText").objectReferenceValue = dmeTmp;
            soHUD.FindProperty("radAltText").objectReferenceValue = radAltTmp;
            soHUD.FindProperty("minimaText").objectReferenceValue = minTmp;
            soHUD.FindProperty("headingText").objectReferenceValue = hdgTmp;
            soHUD.ApplyModifiedProperties();

            // Wire Camera with 3 dedicated rigs
            GameObject rigsRoot = GameObject.Find("ATPL_CameraRigs");
            if (rigsRoot == null)
            {
                rigsRoot = new GameObject("ATPL_CameraRigs");
                Undo.RegisterCreatedObjectUndo(rigsRoot, "Create Camera Rigs");
            }

            Camera cCockpit = GetOrCreateSubCamera(rigsRoot.transform, "Cockpit_POV_Camera", 58f, 0.05f, 5000f);
            Camera cSide = GetOrCreateSubCamera(rigsRoot.transform, "Side_Profile_Camera", 45f, 1.0f, 10000f);
            Camera cTop = GetOrCreateSubCamera(rigsRoot.transform, "Top_Radar_Camera", 45f, 10.0f, 30000f);

            SerializedObject soCam = new SerializedObject(camCtrl);
            if (aircraft != null) soCam.FindProperty("aircraftTarget").objectReferenceValue = aircraft;
            soCam.FindProperty("targetCamera").objectReferenceValue = Camera.main;
            soCam.FindProperty("cockpitCamera").objectReferenceValue = cCockpit;
            soCam.FindProperty("sideCamera").objectReferenceValue = cSide;
            soCam.FindProperty("topCamera").objectReferenceValue = cTop;
            soCam.ApplyModifiedProperties();

            // Wire Diorama
            SerializedObject soDio = new SerializedObject(diorama);
            if (aircraft != null) soDio.FindProperty("aircraft").objectReferenceValue = aircraft;
            soDio.FindProperty("slide01Controller").objectReferenceValue = s01;
            soDio.FindProperty("slide02Controller").objectReferenceValue = s02;
            soDio.ApplyModifiedProperties();

            // Wire Slide 01 Controller
            SerializedObject soS01 = new SerializedObject(s01);
            if (aircraft != null) soS01.FindProperty("aircraft").objectReferenceValue = aircraft;
            GameObject tdObj = GameObject.Find("Touchdown_point");
            if (tdObj != null) soS01.FindProperty("touchdownPointTransform").objectReferenceValue = tdObj.transform;
            GameObject dlObj = GameObject.Find("Directional Light");
            if (dlObj != null) soS01.FindProperty("directionalLight").objectReferenceValue = dlObj.GetComponent<Light>();
            GameObject rwyLights = GameObject.Find("CAT 2 Runway-3");
            if (rwyLights == null) rwyLights = GameObject.Find("CAT2 Runway-2");
            if (rwyLights == null) rwyLights = GameObject.Find("CAT2 Runway-3");
            if (rwyLights != null) soS01.FindProperty("runwayLightsRoot").objectReferenceValue = rwyLights;

            string[] nightGuids = AssetDatabase.FindAssets("CosmicCoolCloudEQ_hdr t:Material");
            if (nightGuids.Length > 0)
            {
                Material nightMat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(nightGuids[0]));
                soS01.FindProperty("nightSkyboxMaterial").objectReferenceValue = nightMat;
            }
            if (RenderSettings.skybox != null)
            {
                soS01.FindProperty("defaultSkyboxMaterial").objectReferenceValue = RenderSettings.skybox;
            }

            soS01.FindProperty("parallelRwysImage1").objectReferenceValue = tag1;
            soS01.FindProperty("parallelRwysImage2").objectReferenceValue = tag2;
            soS01.ApplyModifiedProperties();

            // Wire Slide 02 Controller
            SerializedObject soS02 = new SerializedObject(s02);
            if (aircraft != null) soS02.FindProperty("aircraft").objectReferenceValue = aircraft;
            if (tdObj != null) soS02.FindProperty("touchdownPointTransform").objectReferenceValue = tdObj.transform;
            GameObject towerObj = GameObject.Find("tower -2 (1)");
            if (towerObj == null) towerObj = GameObject.Find("tower -2");
            if (towerObj != null) soS02.FindProperty("towerObstacle").objectReferenceValue = towerObj.transform;
            soS02.ApplyModifiedProperties();

            // Wire Master
            SerializedObject soMaster = new SerializedObject(master);
            soMaster.FindProperty("uiManager").objectReferenceValue = ui;
            soMaster.FindProperty("cameraController").objectReferenceValue = camCtrl;
            soMaster.FindProperty("avionicsHUD").objectReferenceValue = hud;
            soMaster.FindProperty("dioramaManager").objectReferenceValue = diorama;
            soMaster.ApplyModifiedProperties();

            // Pre-populate left list
            ui.PopulateLeftSidebar(ATPL_CurriculumDatabase.GetScenes());

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("<color=#00FF88><b>[ATPL Engine]</b> 1-Click Scene Build Complete! Aircraft linked: " + (aircraft != null ? aircraft.name : "None") + "</color>");
        }

        #region Helper Creators

        private static Camera GetOrCreateSubCamera(Transform parent, string name, float fov, float nearClip, float farClip)
        {
            Transform child = parent.Find(name);
            GameObject go;
            if (child == null)
            {
                go = new GameObject(name);
                go.transform.SetParent(parent, false);
            }
            else
            {
                go = child.gameObject;
            }
            Camera cam = go.GetComponent<Camera>();
            if (cam == null) cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = nearClip;
            cam.farClipPlane = farClip;

            // Remove extra AudioListeners to prevent Unity log warnings
            AudioListener al = go.GetComponent<AudioListener>();
            if (al != null) DestroyImmediate(al);

            return cam;
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            if (comp == null) comp = go.AddComponent<T>();
            return comp;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            return go;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string content, float size, FontStyles style, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            return tmp;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color color)
        {
            GameObject go = CreatePanel(parent, name, color);
            Button btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = color * 1.3f;
            cb.pressedColor = color * 0.8f;
            btn.colors = cb;

            TextMeshProUGUI tmp = CreateText(go.transform, "Label", label, 11f, FontStyles.Bold, Color.white);
            CenterInParent(tmp.rectTransform);
            tmp.alignment = TextAlignmentOptions.Center;
            return btn;
        }

        private static GameObject CreateSliderGroup(Transform parent, string name, string labelText, out Slider outSlider, out TextMeshProUGUI outLbl, out TextMeshProUGUI outVal)
        {
            GameObject group = CreatePanel(parent, name, new Color(0.06f, 0.1f, 0.18f, 0.85f));
            VerticalLayoutGroup vlg = group.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 10, 10);
            vlg.spacing = 8f;
            group.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject topRow = new GameObject("TopRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            topRow.transform.SetParent(group.transform, false);
            HorizontalLayoutGroup hlg = topRow.GetComponent<HorizontalLayoutGroup>();
            hlg.childForceExpandWidth = true;
            topRow.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 26f);

            outLbl = CreateText(topRow.transform, "Label", labelText, 13f, FontStyles.Bold, Color.white);
            outVal = CreateText(topRow.transform, "Value", "50.0", 14f, FontStyles.Bold, new Color(0f, 0.9f, 1f));
            outVal.alignment = TextAlignmentOptions.MidlineRight;

            // Large, easy-to-interact Slider (Height 44px)
            GameObject slObj = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            slObj.transform.SetParent(group.transform, false);
            slObj.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 44f);
            outSlider = slObj.GetComponent<Slider>();

            // 1. Background Track
            GameObject bg = CreatePanel(slObj.transform, "Background", new Color(0.12f, 0.18f, 0.28f, 1f));
            RectTransform bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.38f);
            bgRt.anchorMax = new Vector2(1f, 0.62f);
            bgRt.offsetMin = new Vector2(10f, 0f);
            bgRt.offsetMax = new Vector2(-10f, 0f);

            // 2. Fill Area & Fill Track
            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(slObj.transform, false);
            RectTransform fillAreaRt = fillArea.GetComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0f, 0.38f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.62f);
            fillAreaRt.offsetMin = new Vector2(10f, 0f);
            fillAreaRt.offsetMax = new Vector2(-10f, 0f);

            GameObject fill = CreatePanel(fillArea.transform, "Fill", new Color(0f, 0.75f, 1f, 1f));
            RectTransform fillRt = fill.GetComponent<RectTransform>();
            fillRt.sizeDelta = Vector2.zero;

            // 3. Handle Slide Area & Prominent Draggable Thumb
            GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(slObj.transform, false);
            RectTransform handleAreaRt = handleArea.GetComponent<RectTransform>();
            handleAreaRt.anchorMin = Vector2.zero;
            handleAreaRt.anchorMax = Vector2.one;
            handleAreaRt.offsetMin = new Vector2(15f, 0f);
            handleAreaRt.offsetMax = new Vector2(-15f, 0f);

            GameObject handle = CreatePanel(handleArea.transform, "Handle", Color.white);
            RectTransform handleRt = handle.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(30f, 38f); // Big, highly visible draggable handle

            // Configure Slider Properties
            outSlider.targetGraphic = handle.GetComponent<Image>();
            outSlider.fillRect = fillRt;
            outSlider.handleRect = handleRt;
            outSlider.direction = Slider.Direction.LeftToRight;

            ColorBlock cb = outSlider.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.6f, 0.95f, 1f, 1f);
            cb.pressedColor = new Color(0f, 0.8f, 1f, 1f);
            outSlider.colors = cb;

            return group;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void CenterInParent(RectTransform rt)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
        }

        private static void AnchorLeft(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
        }

        private static void AnchorRight(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = new Vector2(1f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
        }

        private static void AnchorTop(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
        }

        private static void AnchorBottom(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
        }

        #endregion
    }
}

