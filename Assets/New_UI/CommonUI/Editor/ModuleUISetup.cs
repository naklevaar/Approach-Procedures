using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MHCockpit.ModuleUI.Editor
{
    /// <summary>
    /// Builds the shared module UI into the open scene: navigation capsule (menu, Previous, Step N of M, Next, Pause),
    /// module title, menu drawer and controls guide, all from the package's PNGs, every object created up front
    /// (scripts only show / hide and swap sprites). Tools > MH Cockpit > Set Up Module UI.
    /// Uses the scene's screen-space canvas (its "SafeArea" child if it has one) or creates a canvas and EventSystem,
    /// links a ModuleUISettings asset (created if missing) and the module's IModuleNavigation adapter (a starter
    /// script is offered when the project has none). Running it again replaces the previous ModuleUI (undoable).
    /// Layout is made for a canvas with reference resolution 2000 x 1277.
    /// </summary>
    public static class ModuleUISetup
    {
        public const string ObjectName = "ModuleUI";
        /// <summary>The canvas the menu command creates for the Module UI in each scene.</summary>
        public const string CanvasName = "ModuleUI Canvas";
        /// <summary>Draws the Module UI above the scene's own canvases (screen-space overlay).</summary>
        public const int CanvasSortingOrder = 100;
        const string DefaultLogoPath = "Branding/Company_Logo";
        /// <summary>GUID of Runtime/Sprites (its .meta travels with the package, so it is found whether the package
        /// sits in Packages/ or was copied into Assets/).</summary>
        const string SpritesFolderGuid = "b29dcecf2ea511146b8dc7312fce572a";
        const string DefaultSprites = "Packages/com.mhcockpit.module-ui/Runtime/Sprites";
        static string spritesRoot;
        const string StarterPath = "Assets/Scripts/ModuleNavigationAdapter.cs";
        const string PendingAdapterKey = "MHCockpit.ModuleUI.PendingAdapter";
        /// <summary>Slots built for steps and list entries; unused ones hide themselves at runtime.</summary>
        public const int MaxSteps = 16, MaxEntries = 16;

        // Palette (the PNGs carry their own colours; these are for text and the state keys scripts use)
        static readonly Color White = Color.white;
        static readonly Color TextPrimary = new Color(0.96f, 0.97f, 1f);
        static readonly Color TextMuted = new Color(0.66f, 0.77f, 0.93f);
        static readonly Color IconBlue = new Color(0.56f, 0.83f, 1f);
        static readonly Color Cyan = new Color(0.12f, 0.78f, 0.90f);
        static readonly Color Green = new Color(0.18f, 0.88f, 0.48f);
        static readonly Color CurrentBlue = new Color(0.11f, 0.35f, 0.72f);
        static readonly Color Rest = new Color(1f, 1f, 1f, 0.22f);
        static readonly Color ExitRed = new Color(1f, 0.35f, 0.35f);
        static readonly Color DarkText = new Color(0.016f, 0.1f, 0.18f);
        static readonly Color Hidden = new Color(1f, 1f, 1f, 0f);
        static readonly Color ThemeHover = new Color(1f, 0.77f, 0.20f, 0.9f);
        const float HoverScale = 1.03f, PressScale = 0.96f, TweenTime = 0.12f, Res = 2f;
        /// <summary>Corner radius (canvas px) of the navigation capsule. 38 = full pill (the PNG's own shape).</summary>
        const float CapsuleRadius = 18f;

        static TMP_FontAsset font;

        // ---------- Menu ----------

        [MenuItem("Tools/MH Cockpit/Set Up Module UI", false, 1)]
        static void SetUpMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Set Up Module UI", "Exit play mode first.", "OK");
                return;
            }
            // A fresh project has no TMP Essential Resources yet: import them first, then build
            if (!EnsureTextMeshProResources(SetUpMenu)) return;
            var ui = SetUp(null, null, null, 16, 16, true);
            if (ui != null) Selection.activeGameObject = ui;
        }

        [MenuItem("Tools/MH Cockpit/Remove Module UI", false, 2)]
        static void RemoveMenu()
        {
            int group = Undo.GetCurrentGroup();
            int removed = RemoveFromActiveScene();
            Undo.CollapseUndoOperations(group);
            Debug.Log("[ModuleUI] Removed " + removed + " Module UI object(s) from the scene.");
        }

        /// <summary>
        /// Builds the Module UI and links the settings and adapter (null = found / created). With parent null (the menu
        /// command) it gets its own screen-space canvas, "ModuleUI Canvas", in the active scene, replacing any Module UI
        /// already in that scene; with a parent (a project's own scene builder) it is built under that RectTransform.
        /// stepCount and entryCount only set the edit-time layout; at runtime the adapter decides. Returns the ModuleUI
        /// object, or null if TMP Essential Resources are missing (they are imported; call again once that finishes).
        /// </summary>
        public static GameObject SetUp(RectTransform parent, ModuleUISettings settings, MonoBehaviour adapter,
            int stepCount, int entryCount, bool interactive)
        {
            if (!HasTextMeshProResources())
            {
                EnsureTextMeshProResources(null);
                Debug.LogWarning("[ModuleUI] TMP Essential Resources were missing and are being imported; run Set Up Module UI again when it finishes.");
                return null;
            }
            stepCount = Mathf.Clamp(stepCount, 1, MaxSteps);
            entryCount = Mathf.Clamp(entryCount, 1, MaxEntries);
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Set Up Module UI");
            bool ownCanvas = parent == null;
            if (ownCanvas) parent = CreateModuleCanvas();
            if (settings == null) settings = FindOrCreateSettings();
            font = settings != null && settings.font != null ? settings.font : TMP_Settings.defaultFontAsset;

            var old = parent.Find(ObjectName);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            var ui = Rect(ObjectName, parent, Fill());
            Undo.RegisterCreatedObjectUndo(ui.gameObject, "Set Up Module UI");
            var root = ui.gameObject.AddComponent<ModuleUIRoot>();
            root.settings = settings; // before building: the drawer reads the logo from it
            BuildCapsule(ui, root, stepCount, out var capsule, out var menuButton, out var pauseButton);
            BuildDrawer(ui, root, capsule, menuButton, pauseButton, entryCount);
            BuildGuide(ui);
            ui.gameObject.AddComponent<KeyboardShortcuts>();
            ui.SetAsLastSibling();

            root.settings = settings;
            if (adapter == null) adapter = FindAdapter();
            if (adapter == null && interactive) OfferStarterAdapter(root);
            root.navigationSource = adapter;
            root.ApplySettings();
            if (ownCanvas) EnsureEventSystem();
            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
            Debug.Log("[ModuleUI] Module UI set up under " + parent.name + (adapter != null ? ", linked to " + adapter.GetType().Name : ", no adapter yet") + ".", ui);
            return ui.gameObject;
        }

        // ---------- Scene plumbing ----------

        /// <summary>
        /// Creates the Module UI's own canvas in the active scene (screen-space overlay, reference 2000 x 1277, Expand,
        /// drawn above the scene's other canvases). Any Module UI already in the scene is removed first, so running the
        /// command again leaves exactly one.
        /// </summary>
        static RectTransform CreateModuleCanvas()
        {
            RemoveFromActiveScene();
            var go = new GameObject(CanvasName, typeof(RectTransform));
            go.layer = 5;
            SceneManager.MoveGameObjectToScene(go, SceneManager.GetActiveScene());
            Undo.RegisterCreatedObjectUndo(go, "Create Module UI Canvas");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasSortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2000f, 1277f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            return (RectTransform)go.transform;
        }

        /// <summary>Removes every Module UI in the active scene, with its own canvas when it has one.</summary>
        static int RemoveFromActiveScene()
        {
            var scene = SceneManager.GetActiveScene();
            int removed = 0;
            foreach (var root in Object.FindObjectsByType<ModuleUIRoot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (root == null || root.gameObject.scene != scene) continue;
                var canvas = root.GetComponentInParent<Canvas>(true);
                var top = canvas != null ? canvas.rootCanvas : null;
                Undo.DestroyObjectImmediate(top != null && top.name == CanvasName ? top.gameObject : root.gameObject);
                removed++;
            }
            // Leftover empty Module UI canvases
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c != null && c.isRootCanvas && c.name == CanvasName && c.gameObject.scene == scene)
                    Undo.DestroyObjectImmediate(c.gameObject);
            return removed;
        }

        // ---------- TextMesh Pro resources ----------

        static bool importingTmp;

        static bool HasTextMeshProResources() => Resources.Load<TMP_Settings>("TMP Settings") != null;

        /// <summary>
        /// True when TMP Essential Resources (fonts, SDF shaders, TMP Settings) are in the project. Otherwise imports
        /// them from the uGUI package without a dialog, runs 'then' once the import finishes and returns false.
        /// </summary>
        static bool EnsureTextMeshProResources(System.Action then)
        {
            if (HasTextMeshProResources()) return true;
            if (importingTmp) return false;
            var info = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TextMeshProUGUI).Assembly);
            var pkg = info != null ? info.resolvedPath.Replace('\\', '/') + "/Package Resources/TMP Essential Resources.unitypackage" : null;
            if (pkg == null || !File.Exists(pkg))
            {
                Debug.LogError("[ModuleUI] TMP Essential Resources are missing. Import them (Window > TextMeshPro > Import TMP Essential Resources), then run Set Up Module UI again.");
                return false;
            }
            importingTmp = true;
            void Unhook()
            {
                importingTmp = false;
                AssetDatabase.importPackageCompleted -= Completed;
                AssetDatabase.importPackageFailed -= Failed;
                AssetDatabase.importPackageCancelled -= Cancelled;
            }
            void Completed(string name)
            {
                Unhook();
                Debug.Log("[ModuleUI] TMP Essential Resources imported.");
                if (then != null) EditorApplication.delayCall += () => then();
            }
            void Failed(string name, string error) { Unhook(); Debug.LogError("[ModuleUI] Importing TMP Essential Resources failed: " + error); }
            void Cancelled(string name) { Unhook(); Debug.LogWarning("[ModuleUI] Importing TMP Essential Resources was cancelled."); }
            AssetDatabase.importPackageCompleted += Completed;
            AssetDatabase.importPackageFailed += Failed;
            AssetDatabase.importPackageCancelled += Cancelled;
            Debug.Log("[ModuleUI] This project has no TMP Essential Resources yet; importing them first" + (then != null ? ", then building the Module UI." : "."));
            AssetDatabase.ImportPackage(pkg, false);
            return false;
        }

        /// <summary>The logo shipped with the package (Sprites/Branding/Company_Logo.png).</summary>
        static Sprite DefaultLogo() => AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot() + "/" + DefaultLogoPath + ".png");

        static ModuleUISettings FindOrCreateSettings()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:ModuleUISettings"))
            {
                var s = AssetDatabase.LoadAssetAtPath<ModuleUISettings>(AssetDatabase.GUIDToAssetPath(guid));
                if (s != null) return s;
            }
            var created = ScriptableObject.CreateInstance<ModuleUISettings>();
            created.logo = DefaultLogo();
            AssetDatabase.CreateAsset(created, "Assets/ModuleUISettings.asset");
            AssetDatabase.SaveAssets();
            Debug.Log("[ModuleUI] Created Assets/ModuleUISettings.asset; fill in your module's wording.", created);
            return created;
        }

        static MonoBehaviour FindAdapter()
        {
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (mb is IModuleNavigation) return mb;
            return null;
        }

        static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");
            go.AddComponent<EventSystem>();
            var inputModule = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputModule != null) go.AddComponent(inputModule);
            else go.AddComponent<StandaloneInputModule>();
        }

        // ---------- Starter adapter ----------

        static void OfferStarterAdapter(ModuleUIRoot root)
        {
            if (!EditorUtility.DisplayDialog("Module UI: no adapter yet",
                    "The Module UI needs one script that tells it about your module (steps, completion, what the menu lists).\n\n" +
                    "Create a starter script at " + StarterPath + " to fill in?", "Create starter", "Not now"))
            {
                Debug.LogWarning("[ModuleUI] No IModuleNavigation adapter in the scene; navigation and menu actions stay disabled until you add one.", root);
                return;
            }
            if (!File.Exists(StarterPath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(StarterPath));
                File.WriteAllText(StarterPath, StarterSource);
                AssetDatabase.ImportAsset(StarterPath);
            }
            // Link it after the script compiles (see AttachPendingAdapter)
            SessionState.SetString(PendingAdapterKey, GlobalObjectId.GetGlobalObjectIdSlow(root).ToString());
            Debug.Log("[ModuleUI] Created " + StarterPath + ". It will be added and linked once it compiles; then fill in the TODOs.");
        }

        [InitializeOnLoadMethod]
        static void AttachPendingAdapter()
        {
            var id = SessionState.GetString(PendingAdapterKey, "");
            if (string.IsNullOrEmpty(id)) return;
            EditorApplication.delayCall += () =>
            {
                SessionState.EraseString(PendingAdapterKey);
                if (!GlobalObjectId.TryParse(id, out var gid)) return;
                var root = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(gid) as ModuleUIRoot;
                var type = System.Type.GetType("ModuleNavigationAdapter, Assembly-CSharp");
                if (root == null || type == null) return;
                var adapter = (MonoBehaviour)Undo.AddComponent(root.gameObject, type);
                root.navigationSource = adapter;
                EditorUtility.SetDirty(root);
                EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
                Debug.Log("[ModuleUI] ModuleNavigationAdapter added to " + root.name + " and linked.", root);
            };
        }

        const string StarterSource =
@"using System;
using MHCockpit.ModuleUI;
using UnityEngine;

/// <summary>
/// Connects this module to the shared MH Cockpit Module UI. Fill in the TODOs with your module's logic and call
/// RaiseChanged() whenever your state changes (step, completion, what Next allows).
/// </summary>
public class ModuleNavigationAdapter : MonoBehaviour, IModuleNavigation
{
    public event Action Changed;
    protected void RaiseChanged() => Changed?.Invoke();

    // TODO: replace this sample state with your module's own
    [SerializeField] string[] stepNames = { ""Introduction"", ""Step 1"", ""Step 2"" };
    int current;
    bool[] completed = new bool[3];

    // ---------- Steps (navigation capsule) ----------
    public int StepCount => stepNames.Length;
    public int CurrentStep => current;
    public bool IsStepCompleted(int step) => completed[step];
    public bool CanGoPrevious => current > 0;
    public bool CanGoNext => completed[current];          // TODO: when may the player go on?
    public bool HasNextStep => current < StepCount - 1;   // false hides Next on the last step
    public void GoPrevious() { if (CanGoPrevious) { current--; RaiseChanged(); } }
    public void GoNext() { if (HasNextStep) { current++; RaiseChanged(); } }

    // ---------- Menu actions ----------
    public void SkipStep() { if (HasNextStep) { current++; RaiseChanged(); } }
    public void RestartStep() { completed[current] = false; RaiseChanged(); }      // TODO: reset the step
    public void RestartModule() { completed = new bool[StepCount]; current = 0; RaiseChanged(); }

    // ---------- Menu list (here: the steps themselves) ----------
    public int EntryCount => StepCount;
    public string EntryName(int entry) => stepNames[entry];
    public bool IsEntryCompleted(int entry) => completed[entry];
    public bool IsEntryCurrent(int entry) => entry == current;
    public void SelectEntry(int entry) { current = entry; RaiseChanged(); }

    /// <summary>Call from your module when the current step is completed.</summary>
    public void CompleteCurrentStep() { completed[current] = true; RaiseChanged(); }
}
";

        // ---------- Navigation capsule and module title ----------

        static void BuildCapsule(RectTransform parent, ModuleUIRoot root, int stepCount, out RectTransform capsule, out Button menuButton, out Button pauseButton)
        {
            capsule = Box("NavCapsule", parent, TL(28, 20, 540, 76), "Navigation/NavCapsule", "Navigation/NavCapsule_Outline", "Navigation/NavCapsule_Glow", 8f);
            SetCornerRadius(capsule, CapsuleRadius, 8f);

            menuButton = RoundIconButton(capsule, "Btn_Menu", TL(6, 6, 64, 64), "Menu_White", 32);
            Solid("Divider_1", capsule, TL(82, 20, 2, 36), "Navigation/Divider_1");
            var prevButton = RoundIconButton(capsule, "Btn_Previous", TL(96, 6, 64, 64), "ChevronLeft_White", 26);

            var step = Rect("Step", capsule, TL(162, 8, 216, 60));
            var stepLabel = Text("Label", step, TopStretch(0, 0, 2, 28), "<b>Step 1</b> of " + stepCount, 19, White, TextAlignmentOptions.Center);
            var dots = Rect("Dots", step, TopStretch(0, 0, 38, 8));
            var indicator = step.gameObject.AddComponent<StepIndicator>();
            indicator.root = root;
            indicator.label = stepLabel;
            indicator.dotRow = dots;
            indicator.currentSprite = S("Navigation/StepDot_Current");
            indicator.doneSprite = S("Navigation/StepDot_Done");
            indicator.restSprite = S("Navigation/StepDot_Rest");
            indicator.dotSprite = indicator.restSprite;
            indicator.dots = DotRow(dots, MaxSteps, stepCount, 8f, 20f, 6f, true, "Navigation/StepDot_Current", "Navigation/StepDot_Rest");
            indicator.currentColor = Cyan;
            indicator.doneColor = Green;
            indicator.mutedText = TextMuted;
            indicator.previousButton = prevButton;

            indicator.nextButton = RoundIconButton(capsule, "Btn_Next", TL(382, 6, 64, 64), "ChevronRight_White", 26);
            Solid("Divider_2", capsule, TL(456, 20, 2, 36), "Navigation/Divider_1");
            pauseButton = RoundIconButton(capsule, "Btn_Pause", TL(470, 6, 64, 64), "Pause_White", 30);
            var pause = pauseButton.gameObject.AddComponent<PauseToggle>();
            pause.button = pauseButton;
            pause.icon = pauseButton.transform.Find("Icon").GetComponent<Image>();
            pause.pauseSprite = S("Icons/Pause_White");
            pause.playSprite = S("Icons/Play_White");

            // Module title: cyan accent bar, eyebrow over title (wording from the settings)
            var bar = Sliced("ModuleName_Accent", parent, TL(592, 39, 6, 38), "Navigation/ModuleName_Accent");
            Sliced("Glow", bar.rectTransform, Fill(-6, -6, -6, -6), "Navigation/ModuleName_Accent_Glow");
            root.eyebrow = Text("ModuleEyebrow", parent, TL(610, 32, 350, 18), "COURSE", 13, new Color(0.66f, 0.91f, 1f), TextAlignmentOptions.MidlineLeft, true);
            root.eyebrow.characterSpacing = 8f;
            root.title = Text("ModuleName", parent, TL(610, 50, 480, 36), "MODULE NAME", 28, White, TextAlignmentOptions.MidlineLeft, true);
            root.title.characterSpacing = 5f;
        }

        /// <summary>Round 64 px icon button inside the capsule (subtle highlight on hover / press).</summary>
        static Button RoundIconButton(RectTransform parent, string name, LayoutRect lr, string icon, float iconSize)
        {
            var hitRect = Rect(name, parent, lr);
            var hit = Image(hitRect, null, true, true, new Color(0f, 0f, 0f, 0f));
            hit.type = UnityEngine.UI.Image.Type.Sliced;
            var hoverColor = new Color(1f, 1f, 1f, 0.10f);
            var glow = Sliced("Highlight", hitRect, Fill(), "Navigation/Btn_Menu_Highlight_Hover");
            Look(glow, Hidden, ("Hover", hoverColor, "Navigation/Btn_Menu_Highlight_Hover"));
            var iconImg = Icon("Icon", hitRect, Center(iconSize, iconSize), icon);
            var b = Interactive(hitRect, hit, iconImg.rectTransform);
            var fb = hitRect.GetComponent<UIButtonFeedback>();
            fb.hoverGlow = glow;
            fb.hoverColor = hoverColor;
            return b;
        }

        static Image[] DotRow(RectTransform row, int count, int visible, float size, float currentWidth, float gap, bool centred, string currentSprite, string restSprite)
        {
            var dots = new Image[count];
            visible = Mathf.Clamp(visible, 1, count);
            float total = (visible - 1) * (size + gap) + currentWidth;
            float x = centred ? -total * 0.5f : 0f;
            float anchorX = centred ? 0.5f : 0f;
            for (int i = 0; i < count; i++)
            {
                float w = i == 0 ? currentWidth : size;
                var img = Sliced("Dot_" + (i + 1), row, Center(w, size), i == 0 ? currentSprite : restSprite);
                var r = img.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(anchorX, 0.5f);
                r.pivot = new Vector2(0f, 0.5f);
                r.anchoredPosition = new Vector2(x, 0f);
                x += w + gap;
                dots[i] = img;
                img.gameObject.SetActive(i < visible);
            }
            return dots;
        }

        // ---------- Menu drawer ----------

        static void BuildDrawer(RectTransform parent, ModuleUIRoot root, RectTransform host, Button menuButton, Button pauseButton, int entries)
        {
            const float W = 520f;

            // Veil bleeds past the safe area so notched screens are covered edge to edge
            var veilRect = Rect("DrawerVeil", parent, Fill(-400, -400, -400, -400));
            var veilImg = Solid(veilRect, "Menu/DrawerVeil", true);
            var overlay = veilRect.gameObject.AddComponent<CanvasGroup>();
            var catcher = veilRect.gameObject.AddComponent<Button>();
            catcher.targetGraphic = veilImg;
            catcher.transition = Selectable.Transition.None;
            catcher.navigation = new Navigation { mode = Navigation.Mode.None };

            // Drawer: full height, left edge, cyan right edge
            var dr = Rect("Drawer", parent, new LayoutRect
            {
                anchorMin = new Vector2(0, 0), anchorMax = new Vector2(0, 1), pivot = new Vector2(0, 0.5f),
                anchoredPosition = Vector2.zero, sizeDelta = new Vector2(W, 0)
            });
            Solid(dr, "Menu/Drawer", true);
            var drawer = dr.gameObject.AddComponent<CanvasGroup>();
            Solid("EdgeGlow", dr, new LayoutRect
            {
                anchorMin = new Vector2(1, 0), anchorMax = new Vector2(1, 1), pivot = new Vector2(0, 0.5f),
                anchoredPosition = Vector2.zero, sizeDelta = new Vector2(10, 0)
            }, "Menu/EdgeGlow");
            Solid("Edge", dr, new LayoutRect
            {
                anchorMin = new Vector2(1, 0), anchorMax = new Vector2(1, 1), pivot = new Vector2(1, 0.5f),
                anchoredPosition = Vector2.zero, sizeDelta = new Vector2(2.5f, 0)
            }, "Menu/Drawer_Edge");

            // Heading band
            Solid("Heading", dr, TopStretch(0, 2.5f, 0, 132), "Menu/Heading");
            var logo = Box("Logo", dr, TL(26, 30, 72, 72), "Menu/Logo", null, null, 0f); // no outline ring over the logo
            // Company logo from the settings fills the badge (aspect kept); without one, the default plane icon
            var brand = root.settings != null && root.settings.logo != null ? root.settings.logo : DefaultLogo();
            var logoIcon = brand != null ? Icon("Icon", logo, Fill(), brand) : Icon("Icon", logo, Center(42, 42), "Plane_White");
            root.menuLogo = logoIcon;
            root.menuTitle = Text("Title", dr, TL(116, 28, 300, 46), "Course", 32, White, TextAlignmentOptions.MidlineLeft, true);
            Sliced("SubAccent", dr, TL(116, 84, 5, 20), "Menu/SubAccent");
            root.menuSubtitle = Text("Subtitle", dr, TL(130, 79, 300, 30), "MODULE NAME", 19, new Color(0.66f, 0.91f, 1f), TextAlignmentOptions.MidlineLeft, true);
            root.menuSubtitle.characterSpacing = 8f;
            var closeRoot = Box("Btn_Close", dr, TL(440, 40, 52, 52), "Menu/Btn_Close", "Menu/Btn_Close_Outline", null, 0f, true);
            var closeIcon = Icon("Icon", closeRoot, Center(22, 22), "Close_White");
            var closeButton = Interactive(closeRoot, closeRoot.GetComponent<Image>(), closeIcon.rectTransform);

            // Progress card: one segment per entry (spares hidden; the menu re-spaces the used ones)
            var prog = Box("Progress", dr, TL(20, 152, 477, 84), "Menu/Progress", "Menu/Progress_Outline", null, 0f);
            Caption(prog, "Caption", TL(22, 12, 300, 20), "YOUR PROGRESS");
            var progText = Text("Text", prog, TL(22, 34, 230, 32), "<b>0</b> of " + entries + " completed", 20, White, TextAlignmentOptions.MidlineLeft);
            const float SegRow = 226f, SegGap = 3f;
            float segW = (SegRow - SegGap * (entries - 1)) / entries;
            var segs = new Image[MaxEntries];
            for (int i = 0; i < MaxEntries; i++)
            {
                segs[i] = Sliced("Seg_" + i, prog, TL(252 + i * (segW + SegGap), 38, segW, 8), "Menu/ProgressSegment_Rest");
                Look(segs[i], Rest, ("Done", Green, "Menu/ProgressSegment_Done"), ("Current", Cyan, "Menu/ProgressSegment_Current"),
                    ("Rest", Rest, "Menu/ProgressSegment_Rest"));
                segs[i].gameObject.SetActive(i < entries);
            }

            var home = DrawerItem(dr, "Item_Home", 254, "Home_White", "Home", White, out _);
            Solid("Divider_Levels", dr, TL(24, 326, 469, 1), "Menu/Divider_Levels");

            // Entry list: collapsible scroll view; nine rows fit without scrolling
            var toggleRect = Rect("Btn_Levels", dr, TL(20, 334, 477, 36));
            var toggleHit = Image(toggleRect, null, false, true, new Color(0f, 0f, 0f, 0f));
            root.listHeading = Caption(toggleRect, "Caption", TL(22, 6, 200, 24), "LEVELS");
            var chevron = Icon("Chevron", toggleRect, RightMid(14, 20, 20), "ChevronDown_Blue");
            chevron.rectTransform.localRotation = Quaternion.Euler(0, 0, 180f);
            var levelsToggle = toggleRect.gameObject.AddComponent<Button>();
            levelsToggle.targetGraphic = toggleHit;
            levelsToggle.transition = Selectable.Transition.None;

            Rect("LevelsArea", dr, TL(20, 334, 477, 470)); // guide spotlight target: header + list
            var listRect = Rect("LevelsList", dr, TL(0, 372, W, 432));
            var list = listRect.gameObject.AddComponent<CanvasGroup>();
            Image(listRect, null, false, true, new Color(0f, 0f, 0f, 0f));
            listRect.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Rows", listRect, TopStretch(0, 0, 0, entries * 48f));
            var scroll = listRect.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = listRect;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            var rows = new HamburgerMenu.EntryRow[MaxEntries];
            for (int i = 0; i < MaxEntries; i++)
            {
                var row = Rect("Entry_" + (i + 1), content, TL(20, i * 48, 477, 46));
                var bg = Sliced("Background", row, Fill(), "Menu/LevelRow_Background_Current", true);
                Look(bg, Hidden, ("Current", CurrentBlue, "Menu/LevelRow_Background_Current"));
                var numBg = Sliced("NumberBackground", row, LeftMid(18, 30, 30), "Menu/LevelRow_NumberBackground_Done");
                Look(numBg, Hidden, ("Done", Green, "Menu/LevelRow_NumberBackground_Done"), ("Current", White, "Menu/LevelRow_NumberBackground_Current"));
                Sliced("Ring", numBg.rectTransform, Fill(), "Menu/LevelRow_NumberBackground_Ring");
                var num = Text("Number", numBg.rectTransform, Fill(), (i + 1).ToString(), 13, White, TextAlignmentOptions.Center, true);
                var tick = Icon("Tick", numBg.rectTransform, Center(16, 16), "Check_Dark");
                tick.gameObject.SetActive(false);
                var label = Text("Label", row, Fill(64, 0, 120, 1), "Entry " + (i + 1), 19, White, TextAlignmentOptions.MidlineLeft);
                var tag = Rect("Tag", row, RightMid(14, 96, 24));
                var tagBg = Sliced("Background", tag, Fill(), "Menu/LevelRow_Tag_Background_Current");
                Look(tagBg, Cyan, ("Current", Cyan, "Menu/LevelRow_Tag_Background_Current"));
                var tagText = Text("Text", tag, Fill(), "THIS STEP", 12, DarkText, TextAlignmentOptions.Center, true);
                tagText.characterSpacing = 4f;
                tag.gameObject.SetActive(false);
                var b = Interactive(row, bg, row);
                var fb = row.GetComponent<UIButtonFeedback>();
                fb.hoverScale = 1f;
                fb.pressScale = 0.98f;
                rows[i] = new HamburgerMenu.EntryRow
                {
                    button = b, background = bg, numberBackground = numBg, number = num, tick = tick,
                    label = label, tag = tag.gameObject, tagBackground = tagBg, tagText = tagText
                };
                row.gameObject.SetActive(i < entries);
            }

            // Session + Exit (moves up when the list collapses)
            var below = Rect("BelowLevels", dr, TL(0, 814, W, 444));
            Solid("Divider_Session", below, TL(24, 0, 469, 1), "Menu/Divider_Levels");
            Caption(below, "Caption", TL(42, 12, 200, 20), "SESSION");
            var sound = DrawerItem(below, "Item_Sound", 38, "Speaker_White", "Sound", White, out var soundRow);
            var track = Sliced("Track", soundRow, RightMid(16, 62, 34), "Menu/Item_Sound_Track_On");
            Look(track, Cyan, ("On", Cyan, "Menu/Item_Sound_Track_On"), ("Off", Rest, "Menu/Item_Sound_Track_Off"));
            var knob = Simple("Knob", track.rectTransform, Center(26, 26), "Menu/Item_Sound_Track_Knob").rectTransform;
            knob.anchoredPosition = new Vector2(14f, 0f);
            var soundState = Text("State", soundRow, RightMid(88, 40, 24), "On", 15, TextMuted, TextAlignmentOptions.MidlineRight);
            var skip = DrawerItem(below, "Item_Skip", 96, "Skip_White", "Skip Step", White, out _);
            var restartTopic = DrawerItem(below, "Item_RestartTopic", 154, "Reset_White", "Restart Topic", White, out _);
            var restartModule = DrawerItem(below, "Item_RestartModule", 212, "RestartAll_White", "Restart Module", White, out _);
            var guideItem = DrawerItem(below, "Item_Guide", 270, "Help_White", "Guide", White, out _);
            Solid("Divider_Exit", below, TL(24, 340, 469, 1), "Menu/Divider_Levels");
            var exitBox = Box("ExitFrame", below, TL(20, 354, 477, 56), "Menu/ExitFrame", "Menu/ExitFrame_Outline", null, 0f);
            var exit = DrawerItem(exitBox, "Item_Exit", 0, "Exit_Red", "Exit", ExitRed, out _);
            var exitRect = (RectTransform)exit.transform;
            exitRect.anchoredPosition = Vector2.zero;
            exitRect.sizeDelta = new Vector2(477, 56);
            Text("Hint", below, TL(0, 424, W - 3, 20), "Tap outside or press Esc to close", 14, new Color(0.5f, 0.59f, 0.75f), TextAlignmentOptions.Center);

            var menu = host.gameObject.AddComponent<HamburgerMenu>();
            menu.root = root;
            menu.openButton = menuButton;
            menu.closeButton = closeButton;
            menu.pauseButton = pauseButton;
            menu.overlay = overlay;
            menu.closeCatcher = catcher;
            menu.drawer = drawer;
            menu.drawerRect = dr;
            menu.drawerWidth = W;
            menu.progressText = progText;
            menu.progressSegments = segs;
            menu.progressRowWidth = SegRow;
            menu.progressGap = SegGap;
            menu.levelsToggle = levelsToggle;
            menu.levelsChevron = chevron.rectTransform;
            menu.levelsList = list;
            menu.listContent = content;
            menu.rowPitch = 48f;
            menu.belowLevels = below;
            menu.levelsListHeight = 432f;
            menu.rows = rows;
            menu.homeButton = home;
            menu.soundButton = sound;
            menu.soundTrack = track;
            menu.soundKnob = knob;
            menu.soundState = soundState;
            menu.skipButton = skip;
            menu.restartTopicButton = restartTopic;
            menu.restartModuleButton = restartModule;
            menu.guideButton = guideItem;
            menu.exitButton = exit;
            menu.namedColor = Green;
            menu.currentColor = CurrentBlue;
            menu.cyan = Cyan;
            menu.restColor = Rest;
            menu.switchOff = Rest;

            // Hidden until opened
            veilRect.gameObject.SetActive(false);
            dr.gameObject.SetActive(false);
        }

        static TextMeshProUGUI Caption(RectTransform parent, string name, LayoutRect lr, string text)
        {
            var t = Text(name, parent, lr, text, 14, IconBlue, TextAlignmentOptions.MidlineLeft, true);
            t.characterSpacing = 8f;
            return t;
        }

        /// <summary>Drawer row: icon + label, full-width hit area with a blue highlight on hover / press.</summary>
        static Button DrawerItem(RectTransform parent, string name, float y, string icon, string text, Color tint, out RectTransform row)
        {
            row = Rect(name, parent, TL(20, y, 477, 56));
            var hit = Image(row, null, false, true, new Color(0f, 0f, 0f, 0f));
            var hoverColor = new Color(CurrentBlue.r, CurrentBlue.g, CurrentBlue.b, 0.85f);
            var glow = Sliced("Highlight", row, Fill(), "Menu/Item_Home_Highlight_Hover");
            Look(glow, Hidden, ("Hover", hoverColor, "Menu/Item_Home_Highlight_Hover"));
            Icon("Icon", row, LeftMid(20, 30, 30), icon);
            Text("Label", row, Fill(68, 0, 10, 2), text, 22, tint, TextAlignmentOptions.MidlineLeft);
            var b = Interactive(row, hit, row);
            var fb = row.GetComponent<UIButtonFeedback>();
            fb.hoverGlow = glow;
            fb.hoverColor = hoverColor;
            fb.hoverScale = 1f;
            fb.pressScale = 0.98f;
            return b;
        }

        // ---------- Controls guide ----------

        static void BuildGuide(RectTransform parent)
        {
            var host = Rect("[Guide]", parent, Fill());
            var tour = host.gameObject.AddComponent<GuideTour>();

            var layerRect = Rect("Layer", host, Fill());
            var layer = layerRect.gameObject.AddComponent<CanvasGroup>();
            Image(layerRect, null, false, true, new Color(0f, 0f, 0f, 0f)); // swallows taps on everything underneath

            // Spotlight: four veil pieces, rounded corners for the hole, pulse + ring
            tour.veilTop = Solid("VeilTop", layerRect, Center(0, 0), "Guide/VeilTop").rectTransform;
            tour.veilBottom = Solid("VeilBottom", layerRect, Center(0, 0), "Guide/VeilTop").rectTransform;
            tour.veilLeft = Solid("VeilLeft", layerRect, Center(0, 0), "Guide/VeilTop").rectTransform;
            tour.veilRight = Solid("VeilRight", layerRect, Center(0, 0), "Guide/VeilTop").rectTransform;
            tour.cornerSoft = S("Guide/Spotlight_Corners_Soft");
            tour.cornerRound = S("Guide/Spotlight_Corners_Round");
            tour.ringSoft = S("Guide/Spotlight_Ring_Soft");
            tour.ringRound = S("Guide/Spotlight_Ring_Round");
            tour.softRadius = 14f;
            tour.roundRadius = 38f;
            tour.holeCorners = Sliced("HoleCorners", layerRect, Center(0, 0), "Guide/Spotlight_Corners_Soft");
            tour.pulse = Sliced("Pulse", layerRect, Center(0, 0), "Guide/Spotlight_Ring_Soft");
            tour.pulse.color = new Color(1f, 1f, 1f, 0.45f);
            tour.ring = Sliced("Ring", layerRect, Center(0, 0), "Guide/Spotlight_Ring_Soft");
            tour.holeCorners.pixelsPerUnitMultiplier = tour.pulse.pixelsPerUnitMultiplier = tour.ring.pixelsPerUnitMultiplier = 1f; // GuideTour sets it per spotlight

            // Arrow (behind the card): cyan diamond with a navy centre
            var arrow = Rect("Arrow", layerRect, Center(26, 26));
            Sliced("Edge", arrow, Fill(), "Guide/Arrow_Edge");
            Sliced("Fill", arrow, Fill(2.5f, 2.5f, 2.5f, 2.5f), "Guide/Arrow_Fill");
            tour.arrow = arrow;

            // Tip card
            var card = Box("TipCard", layerRect, Center(460, 320), "Guide/TipCard", "Guide/TipCard_Outline", "Guide/TipCard_Glow", 8f, true);
            tour.card = card.gameObject.AddComponent<CanvasGroup>();
            tour.cardRect = card;
            tour.cardWidth = 460f;
            tour.eyebrow = Text("Eyebrow", card, TL(24, 22, 412, 18), "NAVIGATION · TIP 1 OF 15", 13, IconBlue, TextAlignmentOptions.MidlineLeft, true);
            tour.eyebrow.characterSpacing = 6f;
            tour.title = Text("Title", card, TL(24, 46, 412, 36), "Previous", 28, White, TextAlignmentOptions.TopLeft, true, true);
            tour.body = Text("Body", card, TL(24, 88, 412, 54), "", 19, new Color(0.9f, 0.93f, 0.98f), TextAlignmentOptions.TopLeft, false, true);
            var hintBox = Box("HintBox", card, TL(24, 150, 412, 56), "Guide/HintBox", null, null, 0f);
            Icon("Icon", hintBox, TL(12, 11, 22, 22), "Bulb_Blue");
            tour.hint = Text("Text", hintBox, Fill(44, 10, 12, 10), "", 16, TextMuted, TextAlignmentOptions.TopLeft, false, true);
            tour.hintBox = hintBox;
            tour.dotRow = Rect("Dots", card, TL(24, 222, 412, 8));
            tour.dotCurrentSprite = S("Guide/TipDot_Current");
            tour.dotDoneSprite = S("Guide/TipDot_Done");
            tour.dotRestSprite = S("Guide/TipDot_Rest");
            tour.dotSprite = tour.dotRestSprite;
            tour.dotDone = IconBlue;
            tour.dotCurrent = Cyan;

            var actions = Rect("Actions", card, TL(24, 246, 412, 48));
            tour.actions = actions;
            var skip = Text("Btn_Skip", actions, TL(0, 0, 120, 48), "<u>Skip tour</u>", 16, TextMuted, TextAlignmentOptions.MidlineLeft);
            skip.raycastTarget = true;
            tour.skipButton = Interactive(skip.rectTransform, skip);
            var back = Box("Btn_Back", actions, TR(132, 0, 110, 48), "Guide/Btn_Back", "Guide/Btn_Back_Outline", null, 0f, true);
            Label("Label", back, Fill(), "Back", 19);
            tour.backButton = Interactive(back, back.GetComponent<Image>());
            var next = Box("Btn_Next", actions, TR(0, 0, 122, 48), "Guide/Btn_Next", null, null, 0f, true);
            tour.nextLabel = Text("Label", next, Fill(), "Next", 19, DarkText, TextAlignmentOptions.Center, true);
            tour.nextButton = Interactive(next, next.GetComponent<Image>());

            // Welcome / finish card
            var intro = Box("IntroCard", layerRect, Center(520, 430), "Guide/TipCard", "Guide/TipCard_Outline", "Guide/TipCard_Glow", 8f, true);
            tour.introCard = intro.gameObject.AddComponent<CanvasGroup>();
            var badge = Box("Badge", intro, TopCenter(34, 84, 84), "Guide/Badge", "Guide/Badge_Outline", null, 0f);
            tour.introIcon = Icon("Icon", badge, Center(46, 46), "Help_White");
            tour.welcomeSprite = S("Icons/Help_White");
            tour.finishSprite = S("Icons/Check_Green");
            tour.welcomeIconColor = tour.finishIconColor = White;
            tour.introEyebrow = Text("Eyebrow", intro, TopCenter(140, 460, 20), "WELCOME", 13, IconBlue, TextAlignmentOptions.Center, true);
            tour.introEyebrow.characterSpacing = 6f;
            tour.introTitle = Text("Title", intro, TopCenter(164, 470, 44), "Quick tour of the controls", 32, White, TextAlignmentOptions.Center, true, false, true, 22f);
            tour.introBody = Text("Body", intro, TopCenter(214, 450, 60), "", 19, new Color(0.9f, 0.93f, 0.98f), TextAlignmentOptions.Top, false, true);
            var introHint = Box("HintBox", intro, TopCenter(286, 444, 44), "Guide/HintBox", null, null, 0f);
            tour.introHint = Text("Text", introHint, Fill(10, 0, 10, 2), "", 16, TextMuted, TextAlignmentOptions.Center);
            var introSkip = Box("Btn_Skip", intro, TopCenter(354, 150, 48), "Guide/Btn_Back", "Guide/Btn_Back_Outline", null, 0f, true);
            introSkip.anchoredPosition = new Vector2(-95f, introSkip.anchoredPosition.y);
            Label("Label", introSkip, Fill(), "Skip", 19);
            tour.introSkip = Interactive(introSkip, introSkip.GetComponent<Image>());
            var introPrimary = Box("Btn_Primary", intro, TopCenter(354, 200, 48), "Guide/Btn_Next", null, null, 0f, true);
            introPrimary.anchoredPosition = new Vector2(85f, introPrimary.anchoredPosition.y);
            tour.introPrimaryLabel = Text("Label", introPrimary, Fill(), "Start tour", 19, DarkText, TextAlignmentOptions.Center, true);
            tour.introPrimary = Interactive(introPrimary, introPrimary.GetComponent<Image>());

            tour.layer = layer;
            tour.space = layerRect;

            // Tips: module-neutral wording, targets in order
            var cap = parent.Find("NavCapsule") as RectTransform;
            var dr = parent.Find("Drawer") as RectTransform;
            var below = dr != null ? dr.Find("BelowLevels") as RectTransform : null;
            RectTransform F(Transform r, string path) => r != null ? r.Find(path) as RectTransform : null;
            GuideTour.Tip T(string section, string title, string body, string hint, RectTransform target, bool inMenu, bool round = false, float pad = 8f)
                => new GuideTour.Tip { section = section, title = title, body = body, hint = hint, target = target, inMenu = inMenu, round = round, padding = pad };
            tour.tips = new[]
            {
                T("Navigation", "Previous", "Goes back to the step before this one.",
                  "It's dimmed on the first step, because there is nothing before it.", F(cap, "Btn_Previous"), false, true, 6f),
                T("Navigation", "Step indicator", "Shows which step you are on and how many there are.",
                  "Green dots are completed steps; the cyan dash is where you are.", F(cap, "Step"), false, false, 6f),
                T("Navigation", "Next", "Moves on to the next step.",
                  "It stays dimmed until you complete the current step.", F(cap, "Btn_Next"), false, true, 6f),
                T("Navigation", "Pause", "Pauses everything. Tap again to carry on.",
                  "On a keyboard, Esc or P does the same.", F(cap, "Btn_Pause"), false, true, 6f),
                T("Navigation", "Menu", "Opens the menu: your progress, every step of this module and the session controls.",
                  "Next, the guide opens it to show you what's inside.", F(cap, "Btn_Menu"), false, true, 6f),
                T("Menu", "Your progress", "How many steps of this module you have completed.",
                  "Each bar is one step; it lights up when that step is completed.", F(dr, "Progress"), true),
                T("Menu", "Home", "Leaves this module and returns to the home screen.",
                  "Your progress in this module is kept.", F(dr, "Item_Home"), true, false, 4f),
                T("Menu", "Levels", "Every step in this module. Tap one to jump straight to it.",
                  "A tick on the number = completed. Blue = the step you are on.", F(dr, "LevelsArea"), true),
                T("Session", "Sound", "Turns all sound on or off.",
                  "Your choice is remembered next time.", F(below, "Item_Sound"), true, false, 4f),
                T("Session", "Skip Step", "Moves on to the next step without completing this one.",
                  "Skipped steps stay unticked, so you can come back to them later.", F(below, "Item_Skip"), true, false, 4f),
                T("Session", "Restart Topic", "Starts the current step again from scratch.",
                  "All settings in this step go back to their defaults.", F(below, "Item_RestartTopic"), true, false, 4f),
                T("Session", "Restart Module", "Starts the whole module again from the first step.",
                  "All completed ticks are cleared.", F(below, "Item_RestartModule"), true, false, 4f),
                T("Session", "Guide", "Opens this guide again whenever you need it.",
                  null, F(below, "Item_Guide"), true, false, 4f),
                T("Session", "Exit", "Closes the app.",
                  "Use Home if you only want to leave this module.", F(below, "ExitFrame"), true, false, 4f),
                T("Menu", "Close", "Closes the menu and takes you back to the step.",
                  "Tapping the dark area or pressing Esc also closes it.", F(dr, "Btn_Close"), true, true, 6f)
            };
            foreach (var tip in tour.tips)
                if (tip.target == null) Debug.LogWarning("[ModuleUI] Guide tip '" + tip.title + "' has no target.");

            // One dot per tip, built into the scene
            tour.dots = DotRow(tour.dotRow, tour.tips.Length, tour.tips.Length, 7f, 18f, 5f, false, "Guide/TipDot_Current", "Guide/TipDot_Rest");

            var menu = cap != null ? cap.GetComponent<HamburgerMenu>() : null;
            tour.menu = menu;
            if (menu != null) menu.guide = tour;

            layerRect.gameObject.SetActive(false);
        }

        // ---------- Building blocks ----------

        public struct LayoutRect
        {
            public Vector2 anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta;

            public void ApplyTo(RectTransform r)
            {
                r.anchorMin = anchorMin;
                r.anchorMax = anchorMax;
                r.pivot = pivot;
                r.anchoredPosition = anchoredPosition;
                r.sizeDelta = sizeDelta;
            }
        }

        // Placement in parent pixels, y measured from the top
        static LayoutRect TL(float x, float y, float w, float h) => new LayoutRect
            { anchorMin = new Vector2(0, 1), anchorMax = new Vector2(0, 1), pivot = new Vector2(0, 1), anchoredPosition = new Vector2(x, -y), sizeDelta = new Vector2(w, h) };
        static LayoutRect TR(float xFromRight, float y, float w, float h) => new LayoutRect
            { anchorMin = new Vector2(1, 1), anchorMax = new Vector2(1, 1), pivot = new Vector2(1, 1), anchoredPosition = new Vector2(-xFromRight, -y), sizeDelta = new Vector2(w, h) };
        static LayoutRect TopStretch(float left, float right, float top, float h) => new LayoutRect
            { anchorMin = new Vector2(0, 1), anchorMax = new Vector2(1, 1), pivot = new Vector2(0.5f, 1), anchoredPosition = new Vector2((left - right) * 0.5f, -top), sizeDelta = new Vector2(-(left + right), h) };
        static LayoutRect Fill(float left = 0, float top = 0, float right = 0, float bottom = 0) => new LayoutRect
            { anchorMin = Vector2.zero, anchorMax = Vector2.one, pivot = new Vector2(0.5f, 0.5f), anchoredPosition = new Vector2((left - right) * 0.5f, (bottom - top) * 0.5f), sizeDelta = new Vector2(-(left + right), -(top + bottom)) };
        static LayoutRect TopCenter(float y, float w, float h) => new LayoutRect
            { anchorMin = new Vector2(0.5f, 1), anchorMax = new Vector2(0.5f, 1), pivot = new Vector2(0.5f, 1), anchoredPosition = new Vector2(0, -y), sizeDelta = new Vector2(w, h) };
        static LayoutRect Center(float w, float h) => new LayoutRect
            { anchorMin = new Vector2(0.5f, 0.5f), anchorMax = new Vector2(0.5f, 0.5f), pivot = new Vector2(0.5f, 0.5f), anchoredPosition = Vector2.zero, sizeDelta = new Vector2(w, h) };
        static LayoutRect LeftMid(float x, float w, float h) => new LayoutRect
            { anchorMin = new Vector2(0, 0.5f), anchorMax = new Vector2(0, 0.5f), pivot = new Vector2(0, 0.5f), anchoredPosition = new Vector2(x, 0), sizeDelta = new Vector2(w, h) };
        static LayoutRect RightMid(float xFromRight, float w, float h) => new LayoutRect
            { anchorMin = new Vector2(1, 0.5f), anchorMax = new Vector2(1, 0.5f), pivot = new Vector2(1, 0.5f), anchoredPosition = new Vector2(-xFromRight, 0), sizeDelta = new Vector2(w, h) };

        static Sprite S(string path)
        {
            var file = SpritesRoot() + "/" + path + ".png";
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(file);
            if (s == null) Debug.LogWarning("[ModuleUI] Missing sprite " + file);
            return s;
        }

        /// <summary>Where this package's PNGs are: by folder GUID, else by locating the runtime asmdef, else the default.</summary>
        static string SpritesRoot()
        {
            if (spritesRoot != null && AssetDatabase.IsValidFolder(spritesRoot)) return spritesRoot;
            var byGuid = AssetDatabase.GUIDToAssetPath(SpritesFolderGuid);
            if (!string.IsNullOrEmpty(byGuid) && AssetDatabase.IsValidFolder(byGuid)) return spritesRoot = byGuid;
            foreach (var guid in AssetDatabase.FindAssets("MHCockpit.ModuleUI t:AssemblyDefinitionAsset", new[] { "Assets", "Packages" }))
            {
                var asmdef = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileName(asmdef) != "MHCockpit.ModuleUI.asmdef") continue;
                var folder = Path.GetDirectoryName(asmdef).Replace('\\', '/') + "/Sprites";
                if (AssetDatabase.IsValidFolder(folder)) return spritesRoot = folder;
            }
            Debug.LogWarning("[ModuleUI] Could not find the package's Sprites folder; trying " + DefaultSprites);
            return spritesRoot = DefaultSprites;
        }

        static RectTransform Rect(string name, Transform parent, LayoutRect lr)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            lr.ApplyTo(r);
            return r;
        }

        static Image Image(RectTransform r, string sprite, bool sliced, bool raycast, Color? color = null)
        {
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = sprite != null ? S(sprite) : null;
            img.color = color ?? White;
            img.type = sliced && img.sprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            if (sliced) img.pixelsPerUnitMultiplier = Res;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>9-sliced PNG drawn at 2x.</summary>
        static Image Sliced(string name, RectTransform parent, LayoutRect lr, string sprite, bool raycast = false)
            => Image(Rect(name, parent, lr), sprite, true, raycast);

        /// <summary>Flat colour PNG, stretched.</summary>
        static Image Solid(string name, RectTransform parent, LayoutRect lr, string sprite) => Image(Rect(name, parent, lr), sprite, false, false);
        static Image Solid(RectTransform r, string sprite, bool raycast) => Image(r, sprite, false, raycast);
        static Image Simple(string name, RectTransform parent, LayoutRect lr, string sprite) => Image(Rect(name, parent, lr), sprite, false, false);

        static Image Icon(string name, RectTransform parent, LayoutRect lr, string icon)
        {
            var img = Image(Rect(name, parent, lr), "Icons/" + icon, false, false);
            img.preserveAspect = true;
            return img;
        }

        /// <summary>Icon from a sprite asset (e.g. the project's own logo) instead of the package's Icons folder.</summary>
        static Image Icon(string name, RectTransform parent, LayoutRect lr, Sprite sprite)
        {
            var img = Image(Rect(name, parent, lr), null, false, false);
            img.sprite = sprite;
            img.preserveAspect = true;
            return img;
        }

        /// <summary>Rounded panel: fill, optional outline and soft outer glow, each its own PNG.</summary>
        static RectTransform Box(string name, RectTransform parent, LayoutRect lr, string fill, string outline, string glow, float glowSize, bool raycast = false)
        {
            var root = Rect(name, parent, lr);
            Image(root, fill, true, raycast);
            if (glow != null) Sliced("Glow", root, Fill(-glowSize, -glowSize, -glowSize, -glowSize), glow);
            if (outline != null) Sliced("Outline", root, Fill(), outline);
            return root;
        }

        /// <summary>
        /// Draws a Box's 9-sliced fill, outline and glow with a smaller corner radius than the PNG was made for, by
        /// scaling the slice borders (pixels-per-unit multiplier). The glow PNG is the box shape plus a soft halo
        /// 'glowSize' canvas px wide (at the default 2x); it gets the same multiplier as the fill so its inner edge
        /// still sits exactly on the box edge, and its rect is pulled in to the scaled halo width (no gap).
        /// </summary>
        static void SetCornerRadius(RectTransform box, float radius, float glowSize)
        {
            var fill = box.GetComponent<Image>();
            if (fill == null || fill.sprite == null || fill.type != UnityEngine.UI.Image.Type.Sliced) return;
            var b = fill.sprite.border;
            float border = Mathf.Max(b.x, b.y, b.z, b.w);
            if (border <= 0f) return;
            float mult = border / Mathf.Max(1f, radius);
            fill.pixelsPerUnitMultiplier = mult;

            var outline = box.Find("Outline");
            if (outline != null && outline.TryGetComponent<Image>(out var o)) o.pixelsPerUnitMultiplier = mult;

            if (box.Find("Glow") is RectTransform glow && glow.TryGetComponent<Image>(out var g))
            {
                g.pixelsPerUnitMultiplier = mult;
                float halo = glowSize * Res / mult; // halo PNG px (glowSize * Res) drawn at the new scale
                Fill(-halo, -halo, -halo, -halo).ApplyTo(glow);
            }
        }

        /// <summary>State looks: each colour the scripts use maps to its own PNG; 'current' is today's colour.</summary>
        static void Look(Image img, Color current, params (string state, Color color, string sprite)[] variants)
        {
            var look = img.gameObject.AddComponent<UILook>();
            foreach (var (state, color, sprite) in variants)
                look.variants.Add(new UILook.Variant { state = state, color = color, sprite = S(sprite) });
            UILook.SetColor(img, current);
        }

        static TextMeshProUGUI Text(string name, RectTransform parent, LayoutRect lr, string text, float size, Color color,
            TextAlignmentOptions align, bool bold = false, bool wrap = false, bool autoSize = false, float minSize = 10f)
        {
            var r = Rect(name, parent, lr);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.richText = true;
            t.raycastTarget = false;
            if (autoSize)
            {
                t.enableAutoSizing = true;
                t.fontSizeMax = size;
                t.fontSizeMin = Mathf.Min(minSize, size);
            }
            return t;
        }

        static TextMeshProUGUI Label(string name, RectTransform parent, LayoutRect lr, string text, float size)
            => Text(name, parent, lr, text, size, TextPrimary, TextAlignmentOptions.Center, false, false, true, Mathf.Round(size * 0.7f));

        /// <summary>Button with hover / press / disabled feedback on the given graphic.</summary>
        static Button Interactive(RectTransform root, Graphic target, RectTransform scaleTarget = null)
        {
            var b = root.gameObject.AddComponent<Button>();
            b.targetGraphic = target;
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            var group = root.gameObject.AddComponent<CanvasGroup>();
            var fb = root.gameObject.AddComponent<UIButtonFeedback>();
            fb.selectable = b;
            fb.scaleTarget = scaleTarget != null ? scaleTarget : root;
            fb.canvasGroup = group;
            fb.hoverColor = ThemeHover;
            fb.hoverScale = HoverScale;
            fb.pressScale = PressScale;
            fb.tweenTime = TweenTime;
            return b;
        }
    }
}
