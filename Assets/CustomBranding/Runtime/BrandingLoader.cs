using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace CustomBranding
{
    /// <summary>
    /// Persistent loading manager (one instance for the whole session). It builds its own overlay UI from
    /// <see cref="BrandingConfig"/> (no per-scene Canvas or prefab needed), plays the intro GIF at startup and shows
    /// the branded loading screen with real progress for every scene change made through <see cref="LoadScene(string)"/>.
    /// WebGL startup is presented by the page itself (custom WebGL template); Unity reports progress to it.
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    public class BrandingLoader : MonoBehaviour
    {
        public static BrandingLoader Instance { get; private set; }
        public static bool IsLoading => Instance != null && Instance.busy;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void BrandingJS_Progress(float p);
        [DllImport("__Internal")] static extern void BrandingJS_Ready();
#else
        static void BrandingJS_Progress(float p) { }
        static void BrandingJS_Ready() { }
#endif

        BrandingConfig cfg;
        Canvas canvas;
        CanvasGroup rootGroup, gifGroup, loadGroup;
        RawImage gifImage, iconImage, slotImage, barFillRaw, shimmer;
        RectTransform barFill, barBack, shimmerRt, gifRt, slotRt;
        Text percentText;
        Texture2D gifSheet;
        VideoPlayer video;
        RenderTexture videoRt;
        bool mediaReady;                 // the selected GIF / video is loaded and playing
        float mediaClock;                // GIF playback time
        float[] gifEnds;                 // cumulative frame end times (one loop)
        readonly System.Collections.Generic.List<UnityEngine.Object> owned = new System.Collections.Generic.List<UnityEngine.Object>();
        float shownProgress, targetProgress;
        // animated cockpit icon (compass ring, progress arc, glow, emblem, orbiting aircraft); ends on the static icon
        GameObject cpRoot; CanvasGroup cpGroup; RectTransform cpRing, cpFlight; Image cpArc; RawImage cpGlow;
        bool Cockpit => cpRoot != null;
        float cpAngle;
        const float RingSpeed = 4f, FlightSpeed = 30f;      // degrees per second (one orbit = 12 s)
        bool busy, xr;

        // ------------------------------------------------------------------ public API
        public static void LoadScene(string sceneName) => Ensure().StartCoroutine(Ensure().LoadRoutine(() => SceneManager.LoadSceneAsync(sceneName), false));
        public static void LoadScene(int buildIndex) => Ensure().StartCoroutine(Ensure().LoadRoutine(() => SceneManager.LoadSceneAsync(buildIndex), false));

        /// <summary>Startup sequence: intro GIF, then the loading screen while <paramref name="buildIndex"/> loads.</summary>
        public static void RunStartup(int buildIndex) => Ensure().StartCoroutine(Ensure().LoadRoutine(() => SceneManager.LoadSceneAsync(buildIndex), true));

        public static BrandingLoader Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[BrandingLoader]");
            DontDestroyOnLoad(go);
            return go.AddComponent<BrandingLoader>();
        }

        // ------------------------------------------------------------------ lifecycle
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }   // never two loading screens
            Instance = this;
            DontDestroyOnLoad(gameObject);
            cfg = BrandingConfig.Load();
            if (cfg == null) { cfg = ScriptableObject.CreateInstance<BrandingConfig>(); owned.Add(cfg); Debug.LogWarning("[Branding] Resources/BrandingConfig missing: using defaults. Open Tools → Custom Project Branding and press Apply."); }
            BuildUI();
            rootGroup.alpha = 0; canvas.enabled = false;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            ReleaseMedia();
            foreach (var o in owned) if (o != null) Destroy(o);
        }

        // ------------------------------------------------------------------ load sequence
        IEnumerator LoadRoutine(Func<AsyncOperation> begin, bool startup)
        {
            if (busy) { Debug.LogWarning("[Branding] A load is already in progress; request ignored."); yield break; }
            busy = true;
            bool web = Application.platform == RuntimePlatform.WebGLPlayer;
            bool overlay = !(startup && web);                 // WebGL startup: the page shows the same design
            float t0 = Time.realtimeSinceStartup;
            targetProgress = shownProgress = 0; UpdateBar(0);

            AsyncOperation op = null;
            if (overlay)
            {
                canvas.enabled = true;
                if (Cockpit) { cpGroup.alpha = 1; SetIconAlpha(0); }
                ShowMediaInSlot(false);
                if (cfg.mediaType != LoadingMedia.StaticIcon)
                {
                    // the loading screen (with the icon) is up while the GIF / video is prepared: never an empty screen
                    gifGroup.alpha = 0; loadGroup.alpha = 1;
                    if (rootGroup.alpha < 1) yield return Fade(rootGroup, 1);
                    op = begin(); if (op != null) op.allowSceneActivation = false;   // loading runs during the media: no added waiting
                    yield return PrepareMedia();
                    if (mediaReady && startup && cfg.mediaFullScreenFirst)
                    {
                        yield return Cross(loadGroup, gifGroup);
                        ShowMediaInSlot(true);
                        float end = Time.realtimeSinceStartup + MediaLength() * Mathf.Max(1, cfg.gifLoops);
                        while (Time.realtimeSinceStartup < end && mediaReady) yield return null;
                        yield return Cross(gifGroup, loadGroup);
                    }
                    else ShowMediaInSlot(mediaReady);
                }
                if (rootGroup.alpha < 1) { gifGroup.alpha = 0; loadGroup.alpha = 1; yield return Fade(rootGroup, 1); }
            }
            if (op == null) { op = begin(); if (op != null) op.allowSceneActivation = false; }
            if (op == null) { Debug.LogError("[Branding] Scene could not be loaded (is it in Build Settings?)."); yield return Close(overlay); yield break; }

            while (op.progress < 0.9f || Time.realtimeSinceStartup - t0 < cfg.minimumLoadingTime)
            {
                targetProgress = Mathf.Clamp01(op.progress / 0.9f) * 0.95f;
                if (startup && web) BrandingJS_Progress(targetProgress);
                yield return null;
            }
            op.allowSceneActivation = true;
            while (!op.isDone) { yield return null; }
            targetProgress = 1f;
            if (startup && web) BrandingJS_Progress(1f);
            // keep the screen up for the new scene's first frames (GPU programs compile there)
            for (int i = 0; i < 3; i++) yield return null;
            yield return new WaitForSecondsRealtime(0.15f);
            while (overlay && shownProgress < 0.999f) yield return null;
            if (overlay && Cockpit && cpRoot.activeSelf)
            {
                // loading complete: the animated icon settles into the static app icon
                float d = Mathf.Max(0.01f, cfg.fadeTime);
                for (float t = 0; t < d; t += Time.unscaledDeltaTime) { float k = Smooth(t / d); cpGroup.alpha = 1 - k; SetIconAlpha(k); yield return null; }
                cpGroup.alpha = 0; SetIconAlpha(1);
                yield return new WaitForSecondsRealtime(0.4f);
            }
            if (startup && web) BrandingJS_Ready();
            yield return Close(overlay);
        }

        IEnumerator Close(bool overlay)
        {
            if (overlay) yield return Fade(rootGroup, 0);
            canvas.enabled = false;
            ReleaseMedia();
            busy = false;
        }

        // ------------------------------------------------------------------ loading media (GIF / video)
        static string StreamingUrl(string file)
        {
            string path = System.IO.Path.Combine(Application.streamingAssetsPath, file);
            return path.Contains("://") ? path : "file://" + path;
        }

        /// <summary>Loads the selected GIF / video. On any failure the static icon is used instead.</summary>
        IEnumerator PrepareMedia()
        {
            mediaReady = false;
            if (cfg.mediaType == LoadingMedia.AnimatedGif && cfg.hasGif && !string.IsNullOrEmpty(cfg.gifSheetFile)) yield return LoadGifSheet();
            else if (cfg.mediaType == LoadingMedia.Video && cfg.hasVideo && !string.IsNullOrEmpty(cfg.videoFile)) yield return PrepareVideo();
        }

        IEnumerator LoadGifSheet()
        {
            using (var req = UnityWebRequestTexture.GetTexture(StreamingUrl(cfg.gifSheetFile), true))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) { Debug.LogWarning("[Branding] GIF sheet not found (" + req.error + "): showing the icon."); yield break; }
                gifSheet = DownloadHandlerTexture.GetContent(req);
            }
            gifSheet.wrapMode = TextureWrapMode.Clamp;
            int n = Mathf.Max(1, cfg.gifFrames);
            gifEnds = new float[n];
            float acc = 0;
            for (int f = 0; f < n; f++) { acc += Mathf.Max(0.02f, cfg.gifDelays != null && f < cfg.gifDelays.Length ? cfg.gifDelays[f] : 0.1f); gifEnds[f] = acc; }
            mediaClock = 0;
            SetMediaTexture(gifSheet, cfg.gifFrameWidth / (float)Mathf.Max(1, cfg.gifFrameHeight));
            StepGif(0);
            mediaReady = true;
        }

        IEnumerator PrepareVideo()
        {
            if (video == null)
            {
                video = gameObject.AddComponent<VideoPlayer>();
                video.playOnAwake = false; video.waitForFirstFrame = true; video.skipOnDrop = true;
                video.source = VideoSource.Url; video.renderMode = VideoRenderMode.RenderTexture;
                video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;   // plays even if the app pauses time
            }
            bool failed = false;
            VideoPlayer.ErrorEventHandler onError = (v, m) => { failed = true; Debug.LogWarning("[Branding] Loading video could not be played (" + m + "): showing the icon."); };
            video.errorReceived += onError;
            video.isLooping = true;
            video.audioOutputMode = cfg.videoAudio ? VideoAudioOutputMode.Direct : VideoAudioOutputMode.None;
            video.url = StreamingUrl(cfg.videoFile);
            video.Prepare();
            float limit = Time.realtimeSinceStartup + 6f;
            while (!video.isPrepared && !failed && Time.realtimeSinceStartup < limit) yield return null;
            if (!video.isPrepared || failed) { video.errorReceived -= onError; ReleaseMedia(); yield break; }
            int w = (int)Mathf.Max(16, video.width), h = (int)Mathf.Max(16, video.height);
            videoRt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { name = "BrandingVideo" };
            videoRt.Create();
            video.targetTexture = videoRt;
            video.Play();
            // wait for the first decoded frame: never a blank or black frame on screen
            limit = Time.realtimeSinceStartup + 2f;
            while (video.frame < 1 && !failed && Time.realtimeSinceStartup < limit) yield return null;
            video.errorReceived -= onError;
            if (failed) { ReleaseMedia(); yield break; }
            SetMediaTexture(videoRt, w / (float)h);
            mediaReady = true;
        }

        float MediaLength()
        {
            if (gifSheet != null) return Mathf.Max(0.1f, gifEnds[gifEnds.Length - 1]);
            if (video != null && video.length > 0.05) return (float)video.length;
            return 3f;
        }

        void SetMediaTexture(Texture t, float aspect)
        {
            gifImage.texture = t; slotImage.texture = t;
            gifImage.uvRect = slotImage.uvRect = new Rect(0, 0, 1, 1);
            gifRt.GetComponent<AspectRatioFitter>().aspectRatio = aspect;
            slotRt.GetComponent<AspectRatioFitter>().aspectRatio = aspect;
        }

        /// <summary>Selected media in the loading screen, or the static icon when there is none.</summary>
        void ShowMediaInSlot(bool media)
        {
            slotImage.enabled = media;
            iconImage.enabled = !media && cfg.loadingIcon != null;
            if (Cockpit) cpRoot.SetActive(!media);
        }

        void SetIconAlpha(float a) { var c = iconImage.color; c.a = a; iconImage.color = c; }

        void StepGif(float dt)
        {
            if (gifSheet == null || gifEnds == null) return;
            float len = gifEnds[gifEnds.Length - 1];
            mediaClock = Mathf.Repeat(mediaClock + dt, len);
            int f = 0;
            while (f < gifEnds.Length - 1 && gifEnds[f] <= mediaClock) f++;
            int cols = Mathf.Max(1, cfg.gifColumns), rows = Mathf.Max(1, cfg.gifRows);
            float w = 1f / cols, h = 1f / rows;
            var uv = new Rect((f % cols) * w, 1f - (f / cols + 1) * h, w, h);
            gifImage.uvRect = uv; slotImage.uvRect = uv;
        }

        void ReleaseMedia()
        {
            mediaReady = false;
            if (gifImage != null) gifImage.texture = null;
            if (slotImage != null) { slotImage.texture = null; slotImage.enabled = false; }
            if (gifSheet != null) { Destroy(gifSheet); gifSheet = null; }
            gifEnds = null;
            if (video != null) { video.Stop(); video.targetTexture = null; video.url = ""; }
            if (videoRt != null) { videoRt.Release(); Destroy(videoRt); videoRt = null; }
            if (iconImage != null) iconImage.enabled = cfg.loadingIcon != null;
            if (Cockpit) cpRoot.SetActive(true);
        }

        IEnumerator Fade(CanvasGroup g, float to)
        {
            float from = g.alpha, d = Mathf.Max(0.01f, cfg.fadeTime);
            for (float t = 0; t < d; t += Time.unscaledDeltaTime) { g.alpha = Mathf.Lerp(from, to, Smooth(t / d)); yield return null; }
            g.alpha = to;
        }

        IEnumerator Cross(CanvasGroup a, CanvasGroup b)
        {
            float d = Mathf.Max(0.01f, cfg.fadeTime);
            for (float t = 0; t < d; t += Time.unscaledDeltaTime) { float k = Smooth(t / d); a.alpha = 1 - k; b.alpha = k; yield return null; }
            a.alpha = 0; b.alpha = 1;
        }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

        // ------------------------------------------------------------------ per frame
        void Update()
        {
            if (canvas == null || !canvas.enabled) return;
            float dt = Time.unscaledDeltaTime;
            shownProgress = Mathf.MoveTowards(shownProgress, targetProgress, dt * Mathf.Max(0.6f, (targetProgress - shownProgress) * 4f));
            UpdateBar(shownProgress);
            if (Cockpit)
            {
                // a slow frame while the scene loads slows the motion a little instead of making it jump
                cpAngle += Mathf.Min(dt, 1f / 30f);
                cpRing.localRotation = Quaternion.Euler(0, 0, -RingSpeed * cpAngle);     // compass markings turn slowly
                cpFlight.localRotation = Quaternion.Euler(0, 0, -FlightSpeed * cpAngle); // aircraft flies the circle
                cpArc.fillAmount = shownProgress;
                var g = cpGlow.color; g.a = 0.45f + 0.3f * Mathf.Sin(Time.unscaledTime * 2.4f); cpGlow.color = g;
            }
            else if (iconImage != null && cfg.spinIcon) iconImage.rectTransform.Rotate(0, 0, -150f * dt);
            StepGif(dt);
            if (shimmer != null && cfg.barShimmer)
            {
                float fw = barFill.rect.width, sx = Mathf.Repeat(Time.unscaledTime * 0.7f, 1.6f) - 0.3f;
                shimmerRt.anchoredPosition = new Vector2(sx * Mathf.Max(fw, 1f), 0);
            }
            if (xr) FollowHead();
        }

        void UpdateBar(float p)
        {
            if (barFill == null) return;
            barFill.anchorMax = new Vector2(p, 1);
            if (cfg.barStyle == LoadingBarStyle.Segmented && barFillRaw != null)
                barFillRaw.uvRect = new Rect(0, 0, Mathf.Max(0.01f, barFill.rect.width / 14f), 1);
            if (percentText != null) percentText.text = Mathf.RoundToInt(p * 100f) + "%";
        }

        void FollowHead()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var t = canvas.transform;
            t.position = cam.transform.position + cam.transform.forward * 2f;
            t.rotation = Quaternion.LookRotation(t.position - cam.transform.position, Vector3.up);
        }

        // ------------------------------------------------------------------ UI construction
        void BuildUI()
        {
            xr = UnityEngine.XR.XRSettings.enabled && UnityEngine.XR.XRSettings.isDeviceActive;
            var cgo = new GameObject("BrandingCanvas", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            canvas = cgo.AddComponent<Canvas>();
            if (xr)
            {
                // headset: a panel 2 m in front of the eyes (screen-space overlays are not visible in a headset)
                canvas.renderMode = RenderMode.WorldSpace;
                var rt = (RectTransform)cgo.transform; rt.sizeDelta = new Vector2(1920, 1080); rt.localScale = Vector3.one * 0.0012f;
            }
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var sc = cgo.AddComponent<CanvasScaler>();
                sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            }
            canvas.sortingOrder = 32760;
            cgo.AddComponent<GraphicRaycaster>();          // blocks clicks reaching the app while loading
            rootGroup = cgo.AddComponent<CanvasGroup>();

            Font font = cfg.font != null ? cfg.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // background: colour, then the optional image covering the screen
            var bg = Child<RawImage>(cgo.transform, "Background"); Stretch(bg.rectTransform); bg.color = cfg.backgroundColor; bg.texture = null;
            if (cfg.background != null)
            {
                var bimg = Child<RawImage>(cgo.transform, "BackgroundImage"); bimg.texture = cfg.background;
                var fit = bimg.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = cfg.background.width / (float)Mathf.Max(1, cfg.background.height);
                var shade = Child<RawImage>(cgo.transform, "Shade"); Stretch(shade.rectTransform); shade.color = new Color(0, 0, 0, 0.35f);
            }

            // intro GIF view
            var gv = new GameObject("IntroGif", typeof(RectTransform), typeof(CanvasGroup)); gv.transform.SetParent(cgo.transform, false);
            Stretch((RectTransform)gv.transform); gifGroup = gv.GetComponent<CanvasGroup>(); gifGroup.alpha = 0;
            var frameBox = new GameObject("FrameBox", typeof(RectTransform)); frameBox.transform.SetParent(gv.transform, false);
            var fb = (RectTransform)frameBox.transform; fb.anchorMin = Vector2.zero; fb.anchorMax = Vector2.one;   // full screen, aspect kept (letterboxed, never stretched or cropped) fb.sizeDelta = Vector2.zero;
            gifImage = Child<RawImage>(fb, "Frame"); gifRt = gifImage.rectTransform; Stretch(gifRt);
            var gfit = gifImage.gameObject.AddComponent<AspectRatioFitter>(); gfit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

            // loading view
            var lv = new GameObject("Loading", typeof(RectTransform), typeof(CanvasGroup)); lv.transform.SetParent(cgo.transform, false);
            Stretch((RectTransform)lv.transform); loadGroup = lv.GetComponent<CanvasGroup>();

            // static icon: aspect kept, at most 132 high and 290 wide (wide logos fit too)
            iconImage = Child<RawImage>(lv.transform, "Icon");
            iconImage.texture = cfg.loadingIcon; iconImage.enabled = cfg.loadingIcon != null;
            Vector2 isz = new Vector2(132, 132);
            if (cfg.loadingIcon != null)
            {
                float a = cfg.loadingIcon.width / (float)Mathf.Max(1, cfg.loadingIcon.height);
                isz = a >= 1 ? new Vector2(Mathf.Min(132 * a, 290), Mathf.Min(132 * a, 290) / a) : new Vector2(132 * a, 132);
            }
            Place(iconImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 190), isz);
            if (cfg.HasCockpit) BuildCockpit(lv.transform);

            // GIF / video in the loading screen, in place of the icon (aspect kept inside a 400x225 box)
            var slotBox = new GameObject("MediaBox", typeof(RectTransform)); slotBox.transform.SetParent(lv.transform, false);
            Place((RectTransform)slotBox.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 228), new Vector2(400, 225));
            slotImage = Child<RawImage>(slotBox.transform, "Media"); slotRt = slotImage.rectTransform; Stretch(slotRt); slotImage.enabled = false;
            slotImage.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;

            string title = !string.IsNullOrEmpty(cfg.productName) ? cfg.productName : Application.productName;
            var tt = MakeText(lv.transform, "Title", font, title, cfg.titleSize, FontStyle.Bold, cfg.textColor);
            Place(tt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 75), new Vector2(1600, cfg.titleSize * 1.6f));
            if (!string.IsNullOrEmpty(cfg.companyName))
            {
                var ct = MakeText(lv.transform, "Company", font, cfg.companyName.ToUpperInvariant(), Mathf.Max(10, cfg.topicSize - 6), FontStyle.Normal, new Color(cfg.textColor.r, cfg.textColor.g, cfg.textColor.b, 0.55f));
                Place(ct.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 75 - cfg.titleSize * 0.8f - 8), new Vector2(1600, cfg.topicSize * 1.5f));
            }
            var topic = MakeText(lv.transform, "Topic", font, cfg.loadingTopic, cfg.topicSize, FontStyle.Normal, new Color(cfg.textColor.r, cfg.textColor.g, cfg.textColor.b, 0.85f));
            Place(topic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, string.IsNullOrEmpty(cfg.companyName) ? 0 : -30), new Vector2(1500, cfg.topicSize * 3.2f));

            // bar
            float bw = 1920 * cfg.barWidth, bh = cfg.barHeight;
            var back = Child<Image>(lv.transform, "BarBack"); barBack = back.rectTransform;
            Place(barBack, new Vector2(0.5f, 0.5f), new Vector2(0, -115), new Vector2(bw, bh));
            back.color = cfg.barBackColor;
            var mask = new GameObject("Mask", typeof(RectTransform), typeof(RectMask2D)); mask.transform.SetParent(barBack, false); Stretch((RectTransform)mask.transform);
            Graphic fill;
            if (cfg.barStyle == LoadingBarStyle.Segmented)
            {
                var seg = MakeTex(14, 2, (x, y) => x < 10 ? Color.white : Color.clear, TextureWrapMode.Repeat);
                barFillRaw = Child<RawImage>(mask.transform, "Fill"); barFillRaw.texture = seg; fill = barFillRaw;
                back.color = new Color(cfg.barBackColor.r, cfg.barBackColor.g, cfg.barBackColor.b, cfg.barBackColor.a * 0.6f);
            }
            else fill = Child<Image>(mask.transform, "Fill");
            fill.color = cfg.accentColor;
            barFill = fill.rectTransform; barFill.anchorMin = Vector2.zero; barFill.anchorMax = new Vector2(0, 1); barFill.pivot = new Vector2(0, 0.5f); barFill.sizeDelta = Vector2.zero; barFill.anchoredPosition = Vector2.zero;
            if (cfg.barStyle == LoadingBarStyle.Rounded)
            {
                var pill = RoundedSprite();
                back.sprite = pill; back.type = Image.Type.Sliced; back.pixelsPerUnitMultiplier = 16f / Mathf.Max(1f, bh * 0.5f);
                if (fill is Image fi) { fi.sprite = pill; fi.type = Image.Type.Sliced; fi.pixelsPerUnitMultiplier = back.pixelsPerUnitMultiplier; }
            }
            if (cfg.barShimmer)
            {
                var glow = MakeTex(64, 1, (x, y) => { float u = x / 63f; return new Color(1, 1, 1, Mathf.Pow(Mathf.Sin(u * Mathf.PI), 2) * 0.55f); }, TextureWrapMode.Clamp);
                shimmer = Child<RawImage>(barFill, "Shimmer"); shimmer.texture = glow; shimmerRt = shimmer.rectTransform;
                shimmerRt.anchorMin = new Vector2(0, 0); shimmerRt.anchorMax = new Vector2(0, 1); shimmerRt.pivot = new Vector2(0.5f, 0.5f); shimmerRt.sizeDelta = new Vector2(160, 0);
            }
            if (cfg.showPercentage)
            {
                percentText = MakeText(lv.transform, "Percent", font, "0%", cfg.percentSize, FontStyle.Normal, new Color(cfg.textColor.r, cfg.textColor.g, cfg.textColor.b, 0.75f));
                Place(percentText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -115 - bh * 0.5f - cfg.percentSize), new Vector2(400, cfg.percentSize * 1.6f));
            }
        }

        static T Child<T>(Transform parent, string name) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var c = go.AddComponent<T>();
            if (c is Graphic g) g.raycastTarget = name == "Background";
            return c;
        }

        Text MakeText(Transform parent, string name, Font f, string s, int size, FontStyle style, Color col)
        {
            var t = Child<Text>(parent, name);
            t.font = f; t.text = s; t.fontSize = size; t.fontStyle = style; t.color = col;
            t.alignment = TextAnchor.MiddleCenter; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.sizeDelta = Vector2.zero; r.anchoredPosition = Vector2.zero; }
        static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size) { r.anchorMin = r.anchorMax = anchor; r.anchoredPosition = pos; r.sizeDelta = size; }

        void BuildCockpit(Transform parent)
        {
            const float size = 150f;
            cpRoot = new GameObject("CockpitIcon", typeof(RectTransform), typeof(CanvasGroup)); cpRoot.transform.SetParent(parent, false);
            cpRoot.transform.SetSiblingIndex(iconImage.transform.GetSiblingIndex());          // drawn under the final icon
            Place((RectTransform)cpRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 190), new Vector2(size, size));
            cpGroup = cpRoot.GetComponent<CanvasGroup>();
            RawImage Layer(string n, Texture2D t) { var r = Child<RawImage>(cpRoot.transform, n); r.texture = t; Stretch(r.rectTransform); return r; }
            Layer("Plate", cfg.cpPlate);
            cpRing = Layer("Compass", cfg.cpRing).rectTransform;
            cpArc = Child<Image>(cpRoot.transform, "Progress"); Stretch(cpArc.rectTransform);
            var sp = Sprite.Create(cfg.cpArc, new Rect(0, 0, cfg.cpArc.width, cfg.cpArc.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            owned.Add(sp);
            cpArc.sprite = sp; cpArc.type = Image.Type.Filled; cpArc.fillMethod = Image.FillMethod.Radial360;
            cpArc.fillOrigin = (int)Image.Origin360.Top; cpArc.fillClockwise = true; cpArc.fillAmount = 0;
            cpGlow = Layer("Glow", cfg.cpGlow);
            Layer("Emblem", cfg.cpEmblem);
            cpFlight = Layer("Aircraft", cfg.cpFlight).rectTransform;
            // the final (static) icon shares the box and fades in when loading completes
            Place(iconImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 190), new Vector2(size, size));
            SetIconAlpha(0);
        }

        Texture2D MakeTex(int w, int h, Func<int, int, Color> f, TextureWrapMode wrap)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = wrap, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
            t.SetPixels(px); t.Apply(false, true);
            owned.Add(t);
            return t;
        }

        Sprite RoundedSprite()
        {
            const int s = 32; const float r = 16f;
            var tex = MakeTex(s, s, (x, y) =>
            {
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - r) - 0f, 0), dy = Mathf.Max(Mathf.Abs(y + 0.5f - r) - 0f, 0);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                return new Color(1, 1, 1, Mathf.Clamp01(r - d));
            }, TextureWrapMode.Clamp);
            var sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(15, 15, 15, 15));
            owned.Add(sp);
            return sp;
        }
    }
}
