using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

namespace ATPL.Core.Editor
{
    [InitializeOnLoad]
    public static class ATPL_HierarchyUIElementsSetup
    {
        static ATPL_HierarchyUIElementsSetup()
        {
            EditorApplication.delayCall += () =>
            {
                EnsureHierarchyUI();
            };
        }

        [MenuItem("ATPL Engine/Place Intro UI & Slide04 Callout in Hierarchy", false, 10)]
        public static void EnsureHierarchyUI()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;

            var activeScene = EditorSceneManager.GetActiveScene();
            if (!activeScene.isLoaded || !activeScene.name.Contains("ATPL_Training_Engine"))
            {
                // If not currently on ATPL_Training_Engine, don't interfere
                return;
            }

            Canvas targetCanvas = null;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var c in canvases)
            {
                if (c.name == "ModuleUI Canvas")
                {
                    targetCanvas = c;
                    break;
                }
            }
            if (targetCanvas == null)
            {
                foreach (var c in canvases)
                {
                    if (c.name == "ATPL_Canvas")
                    {
                        targetCanvas = c;
                        break;
                    }
                }
            }
            if (targetCanvas == null && canvases.Length > 0)
            {
                targetCanvas = canvases[0];
            }

            if (targetCanvas == null)
            {
                Debug.LogWarning("[ATPL UI Setup] No Canvas found in scene.");
                return;
            }

            bool sceneModified = false;

            // 1. Ensure Intro_UI_Container exists in hierarchy
            GameObject introObj = FindObjectInScene("Intro_UI_Container");
            if (introObj == null)
            {
                introObj = BuildIntroUIContainer(targetCanvas.transform);
                Undo.RegisterCreatedObjectUndo(introObj, "Create Intro_UI_Container");
                sceneModified = true;
                Debug.Log("[ATPL UI Setup] Created Intro_UI_Container in hierarchy under " + targetCanvas.name);
            }
            else
            {
                // Ensure it is under targetCanvas or accessible
                if (introObj.transform.parent != targetCanvas.transform && introObj.transform.parent == null)
                {
                    introObj.transform.SetParent(targetCanvas.transform, false);
                    sceneModified = true;
                }
            }

            // 2. Ensure Slide04_CalloutCard exists in hierarchy
            GameObject s04Obj = FindObjectInScene("Slide04_CalloutCard");
            if (s04Obj == null)
            {
                s04Obj = BuildSlide04CalloutCard(targetCanvas.transform);
                Undo.RegisterCreatedObjectUndo(s04Obj, "Create Slide04_CalloutCard");
                sceneModified = true;
                Debug.Log("[ATPL UI Setup] Created Slide04_CalloutCard in hierarchy under " + targetCanvas.name);
            }
            else
            {
                if (s04Obj.transform.parent != targetCanvas.transform && s04Obj.transform.parent == null)
                {
                    s04Obj.transform.SetParent(targetCanvas.transform, false);
                    sceneModified = true;
                }
            }

            // Ensure both ignore parent CanvasGroups and are placed at the front of the render stack (Last Sibling)
            if (introObj != null)
            {
                introObj.SetActive(true);
                introObj.transform.SetAsLastSibling();
                var cg = introObj.GetComponent<CanvasGroup>();
                if (cg != null && !cg.ignoreParentGroups)
                {
                    cg.ignoreParentGroups = true;
                    sceneModified = true;
                }
            }
            if (s04Obj != null)
            {
                s04Obj.SetActive(true);
                s04Obj.transform.SetAsLastSibling();
                var cg = s04Obj.GetComponent<CanvasGroup>();
                if (cg != null && !cg.ignoreParentGroups)
                {
                    cg.ignoreParentGroups = true;
                    sceneModified = true;
                }
            }

            if (sceneModified)
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
                Debug.Log("[ATPL UI Setup] Successfully saved scene with Intro_UI_Container and Slide04_CalloutCard out in hierarchy.");
            }
        }

        [MenuItem("ATPL Engine/Focus Intro UI in Scene View", false, 20)]
        public static void FocusIntroUI()
        {
            EnsureHierarchyUI();
            var obj = FindObjectInScene("Intro_UI_Container");
            if (obj != null)
            {
                obj.SetActive(true);
                Selection.activeGameObject = obj;
                if (SceneView.lastActiveSceneView != null)
                {
                    SceneView.lastActiveSceneView.in2DMode = true;
                    SceneView.lastActiveSceneView.FrameSelected();
                }
            }
        }

        [MenuItem("ATPL Engine/Focus Slide04 Callout in Scene View", false, 21)]
        public static void FocusSlide04Callout()
        {
            EnsureHierarchyUI();
            var obj = FindObjectInScene("Slide04_CalloutCard");
            if (obj != null)
            {
                obj.SetActive(true);
                Selection.activeGameObject = obj;
                if (SceneView.lastActiveSceneView != null)
                {
                    SceneView.lastActiveSceneView.in2DMode = true;
                    SceneView.lastActiveSceneView.FrameSelected();
                }
            }
        }

        private static GameObject FindObjectInScene(string name)
        {
            var transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in transforms)
            {
                if (t != null && t.gameObject.name == name)
                {
                    return t.gameObject;
                }
            }
            return null;
        }

        private static GameObject BuildIntroUIContainer(Transform parentCanvas)
        {
            var container = new GameObject("Intro_UI_Container");
            container.transform.SetParent(parentCanvas, false);
            var rect = container.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);

            var cg = container.AddComponent<CanvasGroup>();
            cg.alpha = 1f;
            cg.interactable = true;
            cg.blocksRaycasts = true;

            // Sprites
            Sprite pillSprite = CreateRoundedRectSprite(64, 32, 15, new Vector4(16, 16, 16, 16));
            Sprite boxSprite = CreateRoundedRectSprite(64, 64, 16, new Vector4(16, 16, 16, 16));
            Sprite level1Sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/New_UI/LEVEL 1 panel.png");
            if (level1Sprite == null) level1Sprite = boxSprite;

            // 1. TopBar_Controls
            var topBar = new GameObject("TopBar_Controls");
            topBar.transform.SetParent(container.transform, false);
            var tbRt = topBar.AddComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(1f, 1f);
            tbRt.anchorMax = new Vector2(1f, 1f);
            tbRt.pivot = new Vector2(1f, 1f);
            tbRt.anchoredPosition = new Vector2(-40f, -40f);
            tbRt.sizeDelta = new Vector2(165f, 44f);
            topBar.AddComponent<CanvasGroup>();

            var skipBtnObj = new GameObject("SkipIntro_Button");
            skipBtnObj.transform.SetParent(topBar.transform, false);
            var sbRt = skipBtnObj.AddComponent<RectTransform>();
            sbRt.anchorMin = Vector2.zero;
            sbRt.anchorMax = Vector2.one;
            sbRt.offsetMin = Vector2.zero;
            sbRt.offsetMax = Vector2.zero;

            var sbImg = skipBtnObj.AddComponent<Image>();
            sbImg.sprite = pillSprite;
            sbImg.type = Image.Type.Sliced;
            sbImg.color = new Color(0.04f, 0.08f, 0.16f, 0.88f);

            var sbBtn = skipBtnObj.AddComponent<Button>();
            var sColors = sbBtn.colors;
            sColors.normalColor = Color.white;
            sColors.highlightedColor = new Color(0.2f, 0.8f, 1f, 1f);
            sColors.pressedColor = new Color(0.1f, 0.5f, 0.9f, 1f);
            sbBtn.colors = sColors;

            var borderObj = new GameObject("Border");
            borderObj.transform.SetParent(skipBtnObj.transform, false);
            var brt = borderObj.AddComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(-1, -1);
            brt.offsetMax = new Vector2(1, 1);
            var bImg = borderObj.AddComponent<Image>();
            bImg.sprite = pillSprite;
            bImg.type = Image.Type.Sliced;
            bImg.color = new Color(0.0f, 0.8f, 1.0f, 0.35f);
            bImg.raycastTarget = false;
            borderObj.transform.SetAsFirstSibling();

            var labelObj = new GameObject("Label");
            labelObj.transform.SetParent(skipBtnObj.transform, false);
            var lRt = labelObj.AddComponent<RectTransform>();
            lRt.anchorMin = Vector2.zero;
            lRt.anchorMax = Vector2.one;
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;
            var lTmp = labelObj.AddComponent<TextMeshProUGUI>();
            lTmp.text = "SKIP INTRO  \u23ED";
            lTmp.fontSize = 13f;
            lTmp.fontStyle = FontStyles.Bold;
            lTmp.alignment = TextAlignmentOptions.Center;
            lTmp.color = Color.white;
            lTmp.characterSpacing = 1.2f;
            lTmp.raycastTarget = false;

            // 2. TelemetryWatermark
            var wmObj = new GameObject("TelemetryWatermark");
            wmObj.transform.SetParent(container.transform, false);
            var wmRt = wmObj.AddComponent<RectTransform>();
            wmRt.anchorMin = new Vector2(0f, 0f);
            wmRt.anchorMax = new Vector2(0f, 0f);
            wmRt.pivot = new Vector2(0f, 0f);
            wmRt.anchoredPosition = new Vector2(48f, 48f);
            wmRt.sizeDelta = new Vector2(650f, 70f);
            wmObj.AddComponent<CanvasGroup>();

            var wmTmp = wmObj.AddComponent<TextMeshProUGUI>();
            wmTmp.text = "<color=#00F0FF><b>\u25CF RUNWAY 18 INSTRUMENT APPROACH (180\u00B0 INBOUND)</b></color>\n<size=12><color=#A0B2C6>ICAO DOC 8168 PANS-OPS FLIGHT PROCEDURES \u2022 MISSED APPROACH & GO-AROUND</color></size>";
            wmTmp.fontSize = 14f;
            wmTmp.lineSpacing = 12f;
            wmTmp.alignment = TextAlignmentOptions.BottomLeft;
            wmTmp.raycastTarget = false;

            // 3. Briefing_Title_Panel
            var panelObj = new GameObject("Briefing_Title_Panel");
            panelObj.transform.SetParent(container.transform, false);
            var pRt = panelObj.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.5f, 0.5f);
            pRt.anchorMax = new Vector2(0.5f, 0.5f);
            pRt.pivot = new Vector2(0.5f, 0.5f);
            pRt.anchoredPosition = Vector2.zero;
            pRt.sizeDelta = new Vector2(1040f, 480f);
            panelObj.AddComponent<CanvasGroup>();

            var pImg = panelObj.AddComponent<Image>();
            pImg.sprite = level1Sprite;
            pImg.type = (level1Sprite != null && level1Sprite.border != Vector4.zero) ? Image.Type.Sliced : Image.Type.Simple;
            pImg.preserveAspect = true;
            pImg.color = Color.white;

            // Content
            var contentObj = new GameObject("Content");
            contentObj.transform.SetParent(panelObj.transform, false);
            var crt = contentObj.AddComponent<RectTransform>();
            crt.anchorMin = Vector2.zero;
            crt.anchorMax = Vector2.one;
            crt.offsetMin = new Vector2(56f, 24f);
            crt.offsetMax = new Vector2(-56f, -32f);

            var vlg = contentObj.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.spacing = 11f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            // Main Title
            var titleObj = new GameObject("MainTitle");
            titleObj.transform.SetParent(contentObj.transform, false);
            var tTmp = titleObj.AddComponent<TextMeshProUGUI>();
            tTmp.text = "INSTRUMENT APPROACH PROCEDURES";
            tTmp.fontSize = 28f;
            tTmp.fontStyle = FontStyles.Bold;
            tTmp.alignment = TextAlignmentOptions.Center;
            tTmp.color = Color.white;
            tTmp.characterSpacing = 1.2f;
            titleObj.GetComponent<RectTransform>().sizeDelta = new Vector2(900f, 36f);

            // Subtitle
            var subObj = new GameObject("Subtitle");
            subObj.transform.SetParent(contentObj.transform, false);
            var sTmp = subObj.AddComponent<TextMeshProUGUI>();
            sTmp.text = "Interactive 3D Flight Deck Training Engine for Commercial & ATPL Flight Crews";
            sTmp.fontSize = 13.5f;
            sTmp.alignment = TextAlignmentOptions.Center;
            sTmp.color = new Color(0.65f, 0.78f, 0.92f, 1f);
            subObj.GetComponent<RectTransform>().sizeDelta = new Vector2(900f, 20f);

            // Pillars Row
            var rowObj = new GameObject("PillarsRow");
            rowObj.transform.SetParent(contentObj.transform, false);
            var rrt = rowObj.AddComponent<RectTransform>();
            rrt.sizeDelta = new Vector2(880f, 155f);
            var hlg = rowObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            BuildPillarCard(rowObj.transform, boxSprite, "01 \u2014 06", "PRECISION (PA)",
                "<b>\u2022 ILS CAT I, II & IIIA/B</b>\n<b>\u2022 Decision Altitude (DA / DH)</b>\n<b>\u2022 3.0\u00B0 Precision Glidepath</b>\n<b>\u2022 Obstacle Clearance (OCH)</b>",
                new Color(0.0f, 0.8f, 0.45f, 1f));

            BuildPillarCard(rowObj.transform, boxSprite, "07 \u2014 10", "NON-PRECISION (NPA)",
                "<b>\u2022 VOR / NDB / LOC Tracking</b>\n<b>\u2022 Minimum Descent Alt (MDA)</b>\n<b>\u2022 Step-Down Fixes & CDFA</b>\n<b>\u2022 Visual Circling Maneuvering</b>",
                new Color(0.2f, 0.75f, 1.0f, 1f));

            BuildPillarCard(rowObj.transform, boxSprite, "11 \u2014 15", "PROCEDURES & PBN",
                "<b>\u2022 5 Flight Approach Segments</b>\n<b>\u2022 System Minima & OCA/H</b>\n<b>\u2022 Reversals & Missed Approach</b>\n<b>\u2022 Basic-T RNAV & LPV Guidance</b>",
                new Color(0.7f, 0.4f, 1.0f, 1f));

            // Buttons Container
            var btnContainer = new GameObject("BtnContainer");
            btnContainer.transform.SetParent(contentObj.transform, false);
            var bcRt = btnContainer.AddComponent<RectTransform>();
            bcRt.sizeDelta = new Vector2(880f, 44f);
            var bhlg = btnContainer.AddComponent<HorizontalLayoutGroup>();
            bhlg.spacing = 16f;
            bhlg.childAlignment = TextAnchor.MiddleCenter;
            bhlg.childControlWidth = false;
            bhlg.childControlHeight = false;

            // Enter Flight Deck Button
            var enterBtnObj = new GameObject("EnterFlightDeck_Button");
            enterBtnObj.transform.SetParent(btnContainer.transform, false);
            var ebRt = enterBtnObj.AddComponent<RectTransform>();
            ebRt.sizeDelta = new Vector2(320f, 42f);
            var ebImg = enterBtnObj.AddComponent<Image>();
            ebImg.sprite = pillSprite;
            ebImg.type = Image.Type.Sliced;
            ebImg.color = new Color(0.0f, 0.45f, 0.95f, 1f);
            enterBtnObj.AddComponent<Button>();

            var glowObj = new GameObject("GlowBorder");
            glowObj.transform.SetParent(enterBtnObj.transform, false);
            var grt = glowObj.AddComponent<RectTransform>();
            grt.anchorMin = Vector2.zero;
            grt.anchorMax = Vector2.one;
            grt.offsetMin = new Vector2(-2, -2);
            grt.offsetMax = new Vector2(2, 2);
            var gImg = glowObj.AddComponent<Image>();
            gImg.sprite = pillSprite;
            gImg.type = Image.Type.Sliced;
            gImg.color = new Color(0.0f, 0.95f, 1.0f, 0.7f);
            gImg.raycastTarget = false;
            glowObj.transform.SetAsFirstSibling();

            var ebLabel = new GameObject("Label");
            ebLabel.transform.SetParent(enterBtnObj.transform, false);
            var eblRt = ebLabel.AddComponent<RectTransform>();
            eblRt.anchorMin = Vector2.zero;
            eblRt.anchorMax = Vector2.one;
            eblRt.offsetMin = Vector2.zero;
            eblRt.offsetMax = Vector2.zero;
            var eblTmp = ebLabel.AddComponent<TextMeshProUGUI>();
            eblTmp.text = "ENTER FLIGHT DECK  \u2794";
            eblTmp.fontSize = 14f;
            eblTmp.fontStyle = FontStyles.Bold;
            eblTmp.alignment = TextAlignmentOptions.Center;
            eblTmp.color = Color.white;
            eblTmp.characterSpacing = 1.5f;
            eblTmp.raycastTarget = false;

            // Replay Intro Button
            var replayBtnObj = new GameObject("ReplayIntro_Button");
            replayBtnObj.transform.SetParent(btnContainer.transform, false);
            var rbRt = replayBtnObj.AddComponent<RectTransform>();
            rbRt.sizeDelta = new Vector2(180f, 42f);
            var rbImg = replayBtnObj.AddComponent<Image>();
            rbImg.sprite = pillSprite;
            rbImg.type = Image.Type.Sliced;
            rbImg.color = new Color(0.08f, 0.16f, 0.30f, 0.85f);
            replayBtnObj.AddComponent<Button>();

            var rbLabel = new GameObject("Label");
            rbLabel.transform.SetParent(replayBtnObj.transform, false);
            var rblRt = rbLabel.AddComponent<RectTransform>();
            rblRt.anchorMin = Vector2.zero;
            rblRt.anchorMax = Vector2.one;
            rblRt.offsetMin = Vector2.zero;
            rblRt.offsetMax = Vector2.zero;
            var rblTmp = rbLabel.AddComponent<TextMeshProUGUI>();
            rblTmp.text = "REPLAY INTRO  \u21BA";
            rblTmp.fontSize = 12f;
            rblTmp.fontStyle = FontStyles.Bold;
            rblTmp.alignment = TextAlignmentOptions.Center;
            rblTmp.color = new Color(0.6f, 0.88f, 1.0f, 1f);
            rblTmp.raycastTarget = false;

            // Footer subtext
            var footObj = new GameObject("FooterText");
            footObj.transform.SetParent(contentObj.transform, false);
            var fTmp = footObj.AddComponent<TextMeshProUGUI>();
            fTmp.text = "15 Comprehensive ICAO Modules \u2022 Real-Time Primary Flight Display & 3D Terminal Dioramas";
            fTmp.fontSize = 11f;
            fTmp.alignment = TextAlignmentOptions.Center;
            fTmp.color = new Color(0.45f, 0.58f, 0.72f, 0.85f);
            footObj.GetComponent<RectTransform>().sizeDelta = new Vector2(900f, 16f);

            return container;
        }

        private static void BuildPillarCard(Transform parent, Sprite boxSprite, string tag, string title, string bullets, Color accent)
        {
            var cardObj = new GameObject("Pillar_" + tag);
            cardObj.transform.SetParent(parent, false);

            var img = cardObj.AddComponent<Image>();
            img.sprite = boxSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.07f, 0.12f, 0.24f, 0.85f);

            var borderObj = new GameObject("Border");
            borderObj.transform.SetParent(cardObj.transform, false);
            var brt = borderObj.AddComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(-1, -1);
            brt.offsetMax = new Vector2(1, 1);
            var bImg = borderObj.AddComponent<Image>();
            bImg.sprite = boxSprite;
            bImg.type = Image.Type.Sliced;
            bImg.color = new Color(accent.r, accent.g, accent.b, 0.4f);
            bImg.raycastTarget = false;
            borderObj.transform.SetAsFirstSibling();

            var textObj = new GameObject("CardContent");
            textObj.transform.SetParent(cardObj.transform, false);
            var trt = textObj.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(14, 10);
            trt.offsetMax = new Vector2(-14, -10);

            var vlg = textObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 5f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            var headerObj = new GameObject("Header");
            headerObj.transform.SetParent(textObj.transform, false);
            var hTmp = headerObj.AddComponent<TextMeshProUGUI>();
            string hex = ColorUtility.ToHtmlStringRGB(accent);
            hTmp.text = $"<color=#{hex}><size=10.5><b>MODULES {tag}</b></size></color>\n<size=13.5><b>{title}</b></size>";
            hTmp.lineSpacing = 3f;
            hTmp.alignment = TextAlignmentOptions.TopLeft;
            headerObj.GetComponent<RectTransform>().sizeDelta = new Vector2(240f, 36f);

            var divObj = new GameObject("Line");
            divObj.transform.SetParent(textObj.transform, false);
            divObj.AddComponent<RectTransform>().sizeDelta = new Vector2(240f, 1f);
            var divImg = divObj.AddComponent<Image>();
            divImg.color = new Color(accent.r, accent.g, accent.b, 0.3f);

            var bodyObj = new GameObject("Bullets");
            bodyObj.transform.SetParent(textObj.transform, false);
            var bTmp = bodyObj.AddComponent<TextMeshProUGUI>();
            bTmp.text = bullets;
            bTmp.fontSize = 11f;
            bTmp.lineSpacing = 12f;
            bTmp.alignment = TextAlignmentOptions.TopLeft;
            bTmp.color = new Color(0.85f, 0.92f, 0.98f, 0.95f);
            bodyObj.GetComponent<RectTransform>().sizeDelta = new Vector2(240f, 80f);
        }

        private static GameObject BuildSlide04CalloutCard(Transform parentCanvas)
        {
            var card = new GameObject("Slide04_CalloutCard");
            card.transform.SetParent(parentCanvas, false);

            var rt = card.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -80f);
            rt.sizeDelta = new Vector2(620f, 115f);

            var bg = card.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.08f, 0.15f, 0.92f);
            bg.raycastTarget = false;

            var cg = card.AddComponent<CanvasGroup>();
            cg.alpha = 1f;
            cg.interactable = false;
            cg.blocksRaycasts = false;

            // Accent Bar
            var barObj = new GameObject("AccentBar");
            barObj.transform.SetParent(card.transform, false);
            var barRt = barObj.AddComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 0f);
            barRt.anchorMax = new Vector2(0f, 1f);
            barRt.pivot = new Vector2(0f, 0.5f);
            barRt.anchoredPosition = Vector2.zero;
            barRt.sizeDelta = new Vector2(6f, 0f);
            var barImg = barObj.AddComponent<Image>();
            barImg.color = new Color(0f, 0.9f, 1f, 1f);
            barImg.raycastTarget = false;

            // Badge Text
            var badgeObj = new GameObject("BadgeText");
            badgeObj.transform.SetParent(card.transform, false);
            var bRt = badgeObj.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 1f);
            bRt.anchorMax = new Vector2(1f, 1f);
            bRt.pivot = new Vector2(0f, 1f);
            bRt.anchoredPosition = new Vector2(24f, -14f);
            bRt.sizeDelta = new Vector2(-40f, 22f);
            var bTmp = badgeObj.AddComponent<TextMeshProUGUI>();
            bTmp.fontSize = 12f;
            bTmp.fontStyle = FontStyles.Bold;
            bTmp.color = new Color(0f, 0.9f, 1f, 1f);
            bTmp.alignment = TextAlignmentOptions.Left;
            bTmp.text = "SECTOR MSA // MINIMUM SECTOR ALTITUDE";
            bTmp.raycastTarget = false;

            // Header Text
            var headerObj = new GameObject("HeaderText");
            headerObj.transform.SetParent(card.transform, false);
            var hRt = headerObj.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0f, 1f);
            hRt.anchoredPosition = new Vector2(24f, -38f);
            hRt.sizeDelta = new Vector2(-40f, 32f);
            var hTmp = headerObj.AddComponent<TextMeshProUGUI>();
            hTmp.fontSize = 19f;
            hTmp.fontStyle = FontStyles.Bold;
            hTmp.color = Color.white;
            hTmp.alignment = TextAlignmentOptions.Left;
            hTmp.text = "SOUTH-WEST SECTOR // 2,400 FT";
            hTmp.raycastTarget = false;

            // Detail Text
            var detailObj = new GameObject("DetailText");
            detailObj.transform.SetParent(card.transform, false);
            var dRt = detailObj.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0f, 1f);
            dRt.anchorMax = new Vector2(1f, 1f);
            dRt.pivot = new Vector2(0f, 1f);
            dRt.anchoredPosition = new Vector2(24f, -72f);
            dRt.sizeDelta = new Vector2(-40f, 36f);
            var dTmp = detailObj.AddComponent<TextMeshProUGUI>();
            dTmp.fontSize = 12f;
            dTmp.color = new Color(0.65f, 0.78f, 0.92f, 1f);
            dTmp.alignment = TextAlignmentOptions.Left;
            dTmp.text = "Obstacle Clearance: 1,000 FT above highest obstacle within 25 NM\nSector Bearing: 180\u00B0 \u2013 270\u00B0 MAG | Controlling Obstacle: 1,400 FT";
            dTmp.raycastTarget = false;

            return card;
        }

        private static Sprite CreateRoundedRectSprite(int width, int height, int radius, Vector4 border)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color[] colors = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int dx = Mathf.Max(0, Mathf.Max(radius - x, x - (width - 1 - radius)));
                    int dy = Mathf.Max(0, Mathf.Max(radius - y, y - (height - 1 - radius)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > radius)
                    {
                        colors[y * width + x] = Color.clear;
                    }
                    else if (dist > radius - 1.5f)
                    {
                        float alpha = Mathf.Clamp01(radius - dist);
                        colors[y * width + x] = new Color(1f, 1f, 1f, alpha);
                    }
                    else
                    {
                        colors[y * width + x] = Color.white;
                    }
                }
            }
            tex.SetPixels(colors);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        [MenuItem("Tools/ATPL/Create Btn_S8_PlayOut In Hierarchy")]
        public static void CreateSlide08PlayOutButtonInHierarchy()
        {
            Transform targetParent = null;
            var allTransforms = Resources.FindObjectsOfTypeAll<Transform>();
            foreach (var t in allTransforms)
            {
                if (!t.gameObject.scene.isLoaded) continue;
                if (t.name == "Slide08_Controls" || t.name == "Slide08ControlsPanel")
                {
                    targetParent = t;
                    break;
                }
            }
            if (targetParent == null)
            {
                foreach (var t in allTransforms)
                {
                    if (!t.gameObject.scene.isLoaded) continue;
                    if (t.name == "InteractiveBody_Slide08")
                    {
                        targetParent = t;
                        break;
                    }
                }
            }

            if (targetParent == null)
            {
                EditorUtility.DisplayDialog("Slide 08 Not Found",
                    "Could not find 'Slide08_Controls', 'Slide08ControlsPanel', or 'InteractiveBody_Slide08' in the open scene.",
                    "OK");
                return;
            }

            Transform existing = null;
            foreach (var t in targetParent.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Btn_S8_PlayOut")
                {
                    existing = t;
                    break;
                }
            }
            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;
                EditorGUIUtility.PingObject(existing.gameObject);
                Debug.Log("[ATPL] Btn_S8_PlayOut already exists in the Hierarchy.", existing.gameObject);
                return;
            }

            GameObject btnObj = new GameObject("Btn_S8_PlayOut");
            Undo.RegisterCreatedObjectUndo(btnObj, "Create Btn_S8_PlayOut");
            btnObj.transform.SetParent(targetParent, false);

            RectTransform rt = btnObj.AddComponent<RectTransform>();
            bool hasLayoutGroup = targetParent.GetComponent<VerticalLayoutGroup>() != null ||
                                  targetParent.GetComponent<HorizontalLayoutGroup>() != null;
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

            Image img = btnObj.AddComponent<Image>();
            img.color = new Color(0.18f, 0.24f, 0.34f, 1f);
            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform tRt = txtObj.AddComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(6f, 2f);
            tRt.offsetMax = new Vector2(-6f, -2f);

            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.text = "PLAY OUT APPROACH (DESCEND TO 200 FT DA/DH)";
            tmp.fontSize = 11.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;

            var uiMgr = Object.FindFirstObjectByType<ATPL_UIManager>();
            if (uiMgr != null)
            {
                var so = new SerializedObject(uiMgr);
                var prop = so.FindProperty("btnS8PlayOut");
                if (prop != null)
                {
                    prop.objectReferenceValue = btn;
                    so.ApplyModifiedProperties();
                }
            }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(targetParent.gameObject.scene);
            Selection.activeGameObject = btnObj;
            EditorGUIUtility.PingObject(btnObj);
            Debug.Log($"[ATPL] Created 'Btn_S8_PlayOut' under '{targetParent.name}'.", btnObj);
        }
    }
}
