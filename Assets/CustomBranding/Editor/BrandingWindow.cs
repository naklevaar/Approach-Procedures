using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Video;

namespace CustomBranding.EditorTools
{
    /// <summary>Tools → Custom Project Branding.</summary>
    public class BrandingWindow : EditorWindow
    {
        BrandingConfig cfg;
        SerializedObject so;
        Vector2 scroll;
        List<BrandingTool.Msg> messages = new List<BrandingTool.Msg>();

        // media previews (editor only; released when the window closes)
        Texture2D defaultIconPreview;
        GifDecoder.Result gifPreview; string gifPreviewPath; string gifPreviewError;
        readonly EditorVideoPreview videoPreview = new EditorVideoPreview();

        static readonly string[] MediaLabels = { "Static icon (default)", "Animated GIF", "Video" };

        [MenuItem("Tools/Custom Project Branding")]
        public static void Open() { var w = GetWindow<BrandingWindow>("Project Branding"); w.minSize = new Vector2(420, 560); }

        void OnEnable() { cfg = BrandingTool.GetOrCreateConfig(); so = new SerializedObject(cfg); }

        void OnDisable() { ReleasePreviews(); }

        // animated cockpit icon preview (layers rebuilt only when the emblem changes)
        BrandingCockpitIcon.Layers cpLayers; Object cpLayersFor; bool cpLayersBuilt;
        void ReleaseCockpitPreview() { if (cpLayers != null) cpLayers.Destroy(); cpLayers = null; cpLayersFor = null; cpLayersBuilt = false; }

        void ReleasePreviews()
        {
            if (defaultIconPreview != null) DestroyImmediate(defaultIconPreview);
            if (gifPreview != null && gifPreview.sheet != null) DestroyImmediate(gifPreview.sheet);
            defaultIconPreview = null; gifPreview = null; gifPreviewPath = null;
            videoPreview.Close();
            ReleaseCockpitPreview();
        }

        void Update()
        {
            if (cfg == null) return;
            if (cfg.cockpitIcon && cpLayers != null) Repaint();
            if (cfg.mediaType == LoadingMedia.AnimatedGif && gifPreview != null) Repaint();
            else if (cfg.mediaType == LoadingMedia.Video && videoPreview.Active) { videoPreview.Tick(); Repaint(); }
        }

        void OnGUI()
        {
            if (cfg == null) OnEnable();
            so.Update();
            scroll = EditorGUILayout.BeginScrollView(scroll);

            Header("Identity");
            Prop("companyName", "Company name");
            Prop("productName", "Project name");
            EditorGUILayout.LabelField("Loading topic");
            var topic = so.FindProperty("loadingTopic");
            topic.stringValue = EditorGUILayout.TextArea(topic.stringValue, GUILayout.MinHeight(42));

            Header("Loading media");
            var mt = so.FindProperty("mediaType");
            mt.enumValueIndex = EditorGUILayout.Popup(new GUIContent("Show while loading", "Only the selected kind is shown on the loading screen."), mt.enumValueIndex, MediaLabels);
            var media = (LoadingMedia)mt.enumValueIndex;
            DrawIconField(media);
            if (media == LoadingMedia.AnimatedGif) DrawGifField();
            if (media == LoadingMedia.Video) DrawVideoField();
            else videoPreview.Close();
            if (media != LoadingMedia.StaticIcon)
            {
                Prop("mediaFullScreenFirst", "Play full-screen first");
                using (new EditorGUI.DisabledScope(!cfg.mediaFullScreenFirst)) Prop("gifLoops", "Times to play full-screen");
            }

            Header("Background");
            Prop("background", "Background image (optional)");
            Prop("backgroundColor", "Background colour");

            Header("Loading bar");
            Prop("accentColor", "Bar / icon colour");
            Prop("barBackColor", "Bar track colour");
            Prop("barStyle", "Bar design");
            Prop("barWidth", "Bar width (screen fraction)");
            Prop("barHeight", "Bar height (px at 1080p)");
            Prop("barShimmer", "Moving highlight");
            Prop("showPercentage", "Show percentage");

            Header("Text");
            Prop("font", "Font (empty = default)");
            Prop("textColor", "Text colour");
            Prop("titleSize", "Title size");
            Prop("topicSize", "Topic size");
            Prop("percentSize", "Percentage size");

            Header("Timing");
            Prop("fadeTime", "Fade time (s)");
            Prop("minimumLoadingTime", "Minimum loading time (s)");

            so.ApplyModifiedProperties();

            EditorGUILayout.Space(8);
            if (GUILayout.Button("Preview Loading Screen", GUILayout.Height(26))) BrandingPreviewWindow.Open(cfg);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.backgroundColor = new Color(0.55f, 0.85f, 1f);
                if (GUILayout.Button("Apply Branding", GUILayout.Height(32))) { messages = BrandingTool.Apply(cfg); messages.AddRange(BrandingTool.Inspect()); }
                GUI.backgroundColor = Color.white;
                if (GUILayout.Button("Restore Default Settings", GUILayout.Height(32))
                    && EditorUtility.DisplayDialog("Restore default settings", "Restore the Unity settings saved before branding was applied (names, splash screen, WebGL template, start-up images, build scene list)?", "Restore", "Cancel"))
                    messages = BrandingTool.Restore();
            }
            if (GUILayout.Button("Inspect Project Settings")) messages = BrandingTool.Inspect();
            EditorGUILayout.LabelField(BrandingTool.IsApplied ? "Status: branding applied" : "Status: not applied", EditorStyles.miniLabel);

            foreach (var m in messages) EditorGUILayout.HelpBox(m.text, m.type);
            EditorGUILayout.EndScrollView();
        }

        // ------------------------------------------------------------------ loading icon
        void DrawIconField(LoadingMedia media)
        {
            var iconProp = so.FindProperty("customIcon");
            EditorGUI.BeginChangeCheck();
            var picked = (Texture2D)EditorGUILayout.ObjectField(new GUIContent("Loading icon", "PNG or JPG. Empty = the generated aviation icon."), iconProp.objectReferenceValue, typeof(Texture2D), false);
            if (EditorGUI.EndChangeCheck())
            {
                if (picked != null && !BrandingTool.HasExt(AssetDatabase.GetAssetPath(picked), BrandingTool.IconExtensions))
                    EditorUtility.DisplayDialog("Loading icon", "Please choose a PNG or JPG image.\n(SVG needs Unity's Vector Graphics package, which this project does not use: export the SVG as PNG.)", "OK");
                else SetIcon(iconProp, picked);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Upload image from disk…"))
                {
                    string src = EditorUtility.OpenFilePanelWithFilters("Choose the loading icon", "", new[] { "Image (PNG, JPG)", "png,jpg,jpeg" });
                    if (!string.IsNullOrEmpty(src))
                    {
                        if (!BrandingTool.HasExt(src, BrandingTool.IconExtensions)) EditorUtility.DisplayDialog("Loading icon", "Please choose a PNG or JPG image.", "OK");
                        else
                        {
                            string dst = CopyIn(src);
                            if (dst == null) return;
                            BrandingTool.ConfigureTexture(dst, 512);
                            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
                            if (tex == null) EditorUtility.DisplayDialog("Loading icon", "The image could not be imported: " + Path.GetFileName(src), "OK");
                            else SetIcon(iconProp, tex);
                        }
                    }
                }
                using (new EditorGUI.DisabledScope(iconProp.objectReferenceValue == null))
                    if (GUILayout.Button("Reset to default", GUILayout.Width(110))) SetIcon(iconProp, null);
            }

            // preview, aspect kept, on the loading-screen background colour
            var custom = iconProp.objectReferenceValue as Texture2D;
            Texture shown = custom;
            if (shown == null)
            {
                if (defaultIconPreview == null) defaultIconPreview = BrandingIconGenerator.Icon(cfg.accentColor, 128);
                shown = defaultIconPreview;
            }
            var r = GUILayoutUtility.GetRect(10, 84, GUILayout.ExpandWidth(true));
            r = EditorGUI.IndentedRect(r); r.xMin += EditorGUIUtility.labelWidth;
            EditorGUI.DrawRect(r, cfg.backgroundColor);
            GUI.DrawTexture(new Rect(r.x + 6, r.y + 6, r.width - 12, r.height - 12), shown, ScaleMode.ScaleToFit);
            string info = custom != null ? $"Your image ({custom.width}x{custom.height})" : "Default: generated aviation icon in the bar colour";
            if (media != LoadingMedia.StaticIcon) info += ". Shown if the " + (media == LoadingMedia.Video ? "video" : "GIF") + " is missing; also used for the favicon and start-up image.";
            EditorGUILayout.LabelField(info, EditorStyles.wordWrappedMiniLabel);
            Prop("cockpitIcon", "Animated cockpit icon");
            if (!cfg.cockpitIcon) { Prop("spinIcon", "Rotate icon"); return; }
            DrawCockpitField(shown);
        }

        void DrawCockpitField(Texture finalIcon)
        {
            var emProp = so.FindProperty("cockpitEmblem");
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                var em = (Texture2D)EditorGUILayout.ObjectField(new GUIContent("Centre emblem", "Transparent PNG of the logo mark (e.g. the wing). Shown with a soft glow; the loading icon above is shown when loading completes."), emProp.objectReferenceValue, typeof(Texture2D), false);
                if (EditorGUI.EndChangeCheck())
                {
                    if (em != null && !BrandingTool.HasExt(AssetDatabase.GetAssetPath(em), BrandingTool.IconExtensions)) EditorUtility.DisplayDialog("Centre emblem", "Please choose a PNG or JPG image.", "OK");
                    else emProp.objectReferenceValue = em;
                }
                if (GUILayout.Button("Upload…", GUILayout.Width(70)))
                {
                    string src = EditorUtility.OpenFilePanelWithFilters("Choose the centre emblem", "", new[] { "Image (PNG, JPG)", "png,jpg,jpeg" });
                    if (!string.IsNullOrEmpty(src) && BrandingTool.HasExt(src, BrandingTool.IconExtensions))
                    {
                        string dst = CopyIn(src);
                        if (dst != null) { BrandingTool.ConfigureTexture(dst, 512); emProp.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(dst); }
                    }
                }
            }
            var cur = emProp.objectReferenceValue;
            if (!cpLayersBuilt || cur != cpLayersFor)
            {
                ReleaseCockpitPreview();
                var src = cur != null ? BrandingIconGenerator.LoadReadable(AssetDatabase.GetAssetPath(cur)) : null;
                cpLayers = BrandingCockpitIcon.Build(src, 192);
                if (src != null) DestroyImmediate(src);
                cpLayersFor = cur; cpLayersBuilt = true;
            }
            // preview: one loading cycle, then the static icon
            var r = GUILayoutUtility.GetRect(10, 110, GUILayout.ExpandWidth(true));
            r = EditorGUI.IndentedRect(r); r.xMin += EditorGUIUtility.labelWidth;
            EditorGUI.DrawRect(r, cfg.backgroundColor);
            float t = (float)EditorApplication.timeSinceStartup, cyc = Mathf.Repeat(t, 6.5f);
            float p = Mathf.Clamp01(cyc / 4.5f), done = Mathf.Clamp01((cyc - 4.7f) / 0.45f);
            float sz = r.height - 12;
            BrandingCockpitIcon.Draw(new Rect(r.center.x - sz / 2, r.y + 6, sz, sz), cpLayers, finalIcon, t, p, done, 1f);
            EditorGUILayout.LabelField("Aircraft circles the compass while loading; the ring fills with progress, then it settles on the loading icon above.", EditorStyles.wordWrappedMiniLabel);
        }

        void SetIcon(SerializedProperty iconProp, Texture2D tex)
        {
            iconProp.objectReferenceValue = tex;
            so.FindProperty("spinIcon").boolValue = tex == null;   // logos stay upright; the default aviation icon circles
            if (defaultIconPreview != null) { DestroyImmediate(defaultIconPreview); defaultIconPreview = null; }
        }

        // ------------------------------------------------------------------ GIF
        void DrawGifField()
        {
            var pathProp = so.FindProperty("gifSourcePath");
            Object current = string.IsNullOrEmpty(pathProp.stringValue) ? null : AssetDatabase.LoadMainAssetAtPath(pathProp.stringValue);
            EditorGUI.BeginChangeCheck();
            var picked = EditorGUILayout.ObjectField("GIF", current, typeof(Object), false);
            if (EditorGUI.EndChangeCheck())
            {
                string p = picked != null ? AssetDatabase.GetAssetPath(picked) : "";
                if (p != "" && !p.ToLowerInvariant().EndsWith(".gif")) EditorUtility.DisplayDialog("Animated GIF", "Please choose a .gif file.", "OK");
                else pathProp.stringValue = p;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Upload GIF from disk…"))
                {
                    string src = EditorUtility.OpenFilePanel("Choose the loading GIF", "", "gif");
                    if (!string.IsNullOrEmpty(src)) { var dst = CopyIn(src); if (dst != null) pathProp.stringValue = dst; }
                }
                if (GUILayout.Button("Clear", GUILayout.Width(60))) pathProp.stringValue = "";
            }
            string path = pathProp.stringValue;
            if (string.IsNullOrEmpty(path)) { EditorGUILayout.HelpBox("No GIF chosen: the static icon is shown.", MessageType.None); return; }
            if (!File.Exists(path)) { EditorGUILayout.HelpBox("GIF not found: " + path, MessageType.Error); return; }

            if (path != gifPreviewPath)
            {
                if (gifPreview != null && gifPreview.sheet != null) DestroyImmediate(gifPreview.sheet);
                gifPreview = null; gifPreviewError = null; gifPreviewPath = path;
                var bytes = File.ReadAllBytes(path);
                if (!GifDecoder.IsGif(bytes)) gifPreviewError = "This file is not a valid GIF.";
                else
                {
                    try { gifPreview = GifDecoder.Decode(bytes, 160, 2048); }
                    catch (System.Exception e) { gifPreviewError = "The GIF could not be decoded: " + e.Message; }
                }
            }
            if (gifPreviewError != null) { EditorGUILayout.HelpBox(gifPreviewError, MessageType.Error); return; }
            if (gifPreview == null) return;
            EditorGUILayout.LabelField($"   {gifPreview.srcW}x{gifPreview.srcH}, {gifPreview.frames} frames, {gifPreview.duration:0.0} s, {new FileInfo(path).Length / 1024} KB", EditorStyles.miniLabel);
            var r = MediaRect();
            EditorGUI.DrawRect(r, cfg.backgroundColor);
            float lt = Mathf.Repeat((float)EditorApplication.timeSinceStartup, Mathf.Max(0.01f, gifPreview.duration));
            GUI.DrawTextureWithTexCoords(Fit(r, gifPreview.frameW / (float)gifPreview.frameH), gifPreview.sheet, GifUv(gifPreview, lt));
        }

        // ------------------------------------------------------------------ video
        void DrawVideoField()
        {
            var pathProp = so.FindProperty("videoSourcePath");
            Object current = string.IsNullOrEmpty(pathProp.stringValue) ? null : AssetDatabase.LoadMainAssetAtPath(pathProp.stringValue);
            EditorGUI.BeginChangeCheck();
            var picked = EditorGUILayout.ObjectField(new GUIContent("Video", "MP4 (H.264 / AAC) or WebM (VP8 / VP9)."), current, typeof(VideoClip), false);
            if (EditorGUI.EndChangeCheck())
            {
                string p = picked != null ? AssetDatabase.GetAssetPath(picked) : "";
                if (p != "" && !BrandingTool.HasExt(p, BrandingTool.VideoExtensions)) EditorUtility.DisplayDialog("Video", "Please choose an MP4 or WebM video: other formats do not play in every browser.", "OK");
                else pathProp.stringValue = p;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Upload video from disk…"))
                {
                    string src = EditorUtility.OpenFilePanelWithFilters("Choose the loading video", "", new[] { "Video (MP4, WebM)", "mp4,webm" });
                    if (!string.IsNullOrEmpty(src))
                    {
                        if (!BrandingTool.HasExt(src, BrandingTool.VideoExtensions)) EditorUtility.DisplayDialog("Video", "Please choose an MP4 or WebM video.", "OK");
                        else { videoPreview.Close(); var dst = CopyIn(src); if (dst != null) pathProp.stringValue = dst; }   // the preview holds the file open
                    }
                }
                if (GUILayout.Button("Clear", GUILayout.Width(60))) pathProp.stringValue = "";
            }
            Prop("videoAudio", "Play sound");
            string path = pathProp.stringValue;
            if (string.IsNullOrEmpty(path)) { videoPreview.Close(); EditorGUILayout.HelpBox("No video chosen: the static icon is shown.", MessageType.None); return; }
            if (!File.Exists(path)) { videoPreview.Close(); EditorGUILayout.HelpBox("Video not found: " + path, MessageType.Error); return; }
            if (!BrandingTool.HasExt(path, BrandingTool.VideoExtensions)) { videoPreview.Close(); EditorGUILayout.HelpBox("Unsupported format: use MP4 or WebM.", MessageType.Error); return; }

            videoPreview.Open(path);
            var vp = videoPreview.Player;
            string size = $"{new FileInfo(path).Length / 1048576f:0.0} MB";
            EditorGUILayout.LabelField(vp != null && vp.isPrepared ? $"   {vp.width}x{vp.height}, {vp.length:0.0} s, {size}" : "   " + size + (videoPreview.Error == null ? ", loading preview…" : ""), EditorStyles.miniLabel);
            if (videoPreview.Error != null) { EditorGUILayout.HelpBox("This video cannot be played: " + videoPreview.Error, MessageType.Error); return; }
            var r = MediaRect();
            EditorGUI.DrawRect(r, Color.black);
            var tex = videoPreview.Texture;
            if (tex != null) GUI.DrawTexture(Fit(r, tex.width / (float)Mathf.Max(1, tex.height)), tex, ScaleMode.StretchToFill);
            if (vp == null || !vp.isPrepared) return;

            // playback controls
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(EditorGUIUtility.labelWidth);
                if (GUILayout.Button(vp.isPlaying ? "Pause" : "Play", GUILayout.Width(52))) { if (vp.isPlaying) vp.Pause(); else vp.Play(); }
                if (GUILayout.Button("Restart", GUILayout.Width(58))) { vp.time = 0; vp.Play(); }
                float len = Mathf.Max(0.01f, (float)vp.length);
                EditorGUI.BeginChangeCheck();
                float t = GUILayout.HorizontalSlider((float)vp.time, 0, len, GUILayout.MinWidth(60));
                if (EditorGUI.EndChangeCheck()) vp.time = t;
                GUILayout.Label($"{vp.time:0.0}/{len:0.0}s", EditorStyles.miniLabel, GUILayout.Width(64));
                bool muted = videoPreview.Muted;
                bool sound = GUILayout.Toggle(!muted, "Sound", GUILayout.Width(56));
                if (sound == muted) videoPreview.Muted = !sound;
            }
        }

        // ------------------------------------------------------------------ helpers
        Rect MediaRect()
        {
            var r = GUILayoutUtility.GetRect(10, 150, GUILayout.ExpandWidth(true));
            r = EditorGUI.IndentedRect(r); r.xMin += EditorGUIUtility.labelWidth;
            return r;
        }

        public static Rect Fit(Rect box, float aspect)
        {
            float w = box.width, h = box.height;
            if (w / h > aspect) w = h * aspect; else h = w / aspect;
            return new Rect(box.center.x - w / 2, box.center.y - h / 2, w, h);
        }

        public static Rect GifUv(GifDecoder.Result g, float time)
        {
            int f = 0;
            for (float acc = 0; f < g.frames - 1; f++) { acc += g.delays[f]; if (acc > time) break; }
            int cx = f % g.columns, cy = f / g.columns;
            return new Rect(cx / (float)g.columns, 1f - (cy + 1) / (float)g.rows, 1f / g.columns, 1f / g.rows);
        }

        /// <summary>Copies a file from disk into the project (UserContent), so it is kept across editor sessions. Null on failure.</summary>
        static string CopyIn(string src)
        {
            string dst = BrandingTool.UserDir + "/" + Path.GetFileName(src);
            try
            {
                Directory.CreateDirectory(BrandingTool.UserDir);
                if (Path.GetFullPath(src) != Path.GetFullPath(dst)) File.Copy(src, dst, true);
            }
            catch (System.Exception e)
            {
                EditorUtility.DisplayDialog("Upload", "The file could not be copied into the project:\n" + e.Message, "OK");
                return null;
            }
            AssetDatabase.ImportAsset(dst);
            return dst;
        }

        void Prop(string name, string label) => EditorGUILayout.PropertyField(so.FindProperty(name), new GUIContent(label));
        static void Header(string t) { EditorGUILayout.Space(6); EditorGUILayout.LabelField(t, EditorStyles.boldLabel); }
    }

    /// <summary>Plays a video file in the editor (outside Play mode) for previews. Hidden object, never saved.</summary>
    public class EditorVideoPreview
    {
        GameObject go;
        string path;
        public VideoPlayer Player { get; private set; }
        public string Error { get; private set; }
        public bool Active => Player != null;
        public Texture Texture => Player != null && Player.isPrepared ? Player.texture : null;

        public bool Muted
        {
            get => Player == null || Player.audioTrackCount == 0 || Player.GetDirectAudioMute(0);
            set { if (Player != null && Player.audioTrackCount > 0) Player.SetDirectAudioMute(0, value); }
        }

        public void Open(string p)
        {
            if (p == path && go != null) return;
            Close();
            path = p; Error = null;
            go = EditorUtility.CreateGameObjectWithHideFlags("BrandingVideoPreview", HideFlags.HideAndDontSave, typeof(VideoPlayer));
            var vp = Player = go.GetComponent<VideoPlayer>();
            vp.playOnAwake = false; vp.isLooping = true; vp.skipOnDrop = true;
            vp.source = VideoSource.Url; vp.url = Path.GetFullPath(p);
            vp.renderMode = VideoRenderMode.APIOnly;
            vp.audioOutputMode = VideoAudioOutputMode.Direct;
            vp.errorReceived += (v, m) => Error = m;
            vp.prepareCompleted += v => { if (v.audioTrackCount > 0) v.SetDirectAudioMute(0, true); v.Play(); };
            vp.Prepare();
        }

        public void Tick() { if (Player != null) EditorApplication.QueuePlayerLoopUpdate(); }

        public void Close()
        {
            if (go != null) { if (Player != null) Player.Stop(); Object.DestroyImmediate(go); }
            go = null; Player = null; path = null; Error = null;
        }
    }

    /// <summary>Animated preview of the whole sequence (media → loading screen) with the current settings.</summary>
    public class BrandingPreviewWindow : EditorWindow
    {
        BrandingConfig cfg;
        Texture2D sheet, icon, white, glow;
        BrandingCockpitIcon.Layers cp;
        GifDecoder.Result gif;
        readonly EditorVideoPreview video = new EditorVideoPreview();
        double start;
        string error;

        public static void Open(BrandingConfig c)
        {
            var w = GetWindow<BrandingPreviewWindow>("Loading Preview");
            w.minSize = new Vector2(480, 270);
            w.cfg = c; w.Load(); w.start = EditorApplication.timeSinceStartup;
        }

        void Load()
        {
            Release();
            error = null;
            icon = cfg.customIcon != null ? BrandingIconGenerator.LoadReadable(AssetDatabase.GetAssetPath(cfg.customIcon)) : null;
            if (icon == null) icon = BrandingIconGenerator.Icon(cfg.accentColor, 192);
            if (cfg.cockpitIcon)
            {
                var em = cfg.cockpitEmblem != null ? BrandingIconGenerator.LoadReadable(AssetDatabase.GetAssetPath(cfg.cockpitEmblem)) : null;
                cp = BrandingCockpitIcon.Build(em, 256);
                if (em != null) DestroyImmediate(em);
            }
            white = Texture2D.whiteTexture;
            glow = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 64; x++) glow.SetPixel(x, 0, new Color(1, 1, 1, Mathf.Pow(Mathf.Sin(x / 63f * Mathf.PI), 2) * 0.55f));
            glow.Apply();
            if (cfg.mediaType == LoadingMedia.AnimatedGif && !string.IsNullOrEmpty(cfg.gifSourcePath) && File.Exists(cfg.gifSourcePath))
            {
                try { gif = GifDecoder.Decode(File.ReadAllBytes(cfg.gifSourcePath), 384, 4096); sheet = gif.sheet; }
                catch (System.Exception e) { error = "GIF could not be decoded: " + e.Message; }
            }
            if (cfg.mediaType == LoadingMedia.Video && File.Exists(cfg.videoSourcePath) && BrandingTool.HasExt(cfg.videoSourcePath, BrandingTool.VideoExtensions))
                video.Open(cfg.videoSourcePath);
        }

        void Release()
        {
            if (sheet != null) DestroyImmediate(sheet);
            if (icon != null) DestroyImmediate(icon);
            if (glow != null) DestroyImmediate(glow);
            sheet = icon = glow = null; gif = null;
            if (cp != null) cp.Destroy(); cp = null;
            video.Close();
        }

        void OnDisable() => Release();
        void Update() { video.Tick(); Repaint(); }

        void OnGUI()
        {
            if (cfg == null) { EditorGUILayout.HelpBox("Open the preview from Tools → Custom Project Branding.", MessageType.Info); return; }
            if (icon == null) Load();
            var r = new Rect(0, 22, position.width, position.height - 22);
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Replay", EditorStyles.toolbarButton, GUILayout.Width(60))) { start = EditorApplication.timeSinceStartup; if (video.Player != null) video.Player.time = 0; }
                if (GUILayout.Button("Reload settings", EditorStyles.toolbarButton, GUILayout.Width(100))) { Load(); start = EditorApplication.timeSinceStartup; }
                GUILayout.FlexibleSpace();
                GUILayout.Label(error ?? video.Error ?? "", EditorStyles.miniLabel);
            }

            // current media frame (GIF or video); null = static icon
            Texture mediaTex = null; Rect mediaUv = new Rect(0, 0, 1, 1); float mediaAspect = 1, mediaLen = 0;
            float t = (float)(EditorApplication.timeSinceStartup - start);
            if (gif != null && sheet != null) { mediaTex = sheet; mediaUv = BrandingWindow.GifUv(gif, Mathf.Repeat(t, Mathf.Max(0.01f, gif.duration))); mediaAspect = gif.frameW / (float)gif.frameH; mediaLen = gif.duration; }
            else if (video.Texture != null) { mediaTex = video.Texture; mediaAspect = mediaTex.width / (float)Mathf.Max(1, mediaTex.height); mediaLen = Mathf.Max(0.1f, (float)video.Player.length); }

            float introLen = mediaTex != null && cfg.mediaFullScreenFirst ? mediaLen * Mathf.Max(1, cfg.gifLoops) : 0f;
            float fade = Mathf.Max(0.05f, cfg.fadeTime), loadLen = 4f, total = introLen + fade + loadLen + 1.2f;
            if (t > total) { start = EditorApplication.timeSinceStartup; t = 0; }

            EditorGUI.DrawRect(r, cfg.backgroundColor);
            if (cfg.background != null)
            {
                float a = cfg.background.width / (float)cfg.background.height, ra = r.width / r.height;
                var uv = a > ra ? new Rect((1 - ra / a) / 2, 0, ra / a, 1) : new Rect(0, (1 - a / ra) / 2, 1, a / ra);
                GUI.DrawTextureWithTexCoords(r, cfg.background, uv);
                EditorGUI.DrawRect(r, new Color(0, 0, 0, 0.35f));
            }
            float k = r.height / 1080f;

            float introAlpha = introLen <= 0 ? 0 : (t < introLen ? 1 : 1 - Mathf.Clamp01((t - introLen) / fade));
            float loadAlpha = introLen <= 0 ? 1 : Mathf.Clamp01((t - introLen) / fade);
            if (introAlpha > 0 && mediaTex != null)
            {
                GUI.color = new Color(1, 1, 1, introAlpha);
                GUI.DrawTextureWithTexCoords(BrandingWindow.Fit(r, mediaAspect), mediaTex, mediaUv);
            }
            if (loadAlpha > 0)
            {
                GUI.color = new Color(1, 1, 1, loadAlpha);
                float p = Mathf.Clamp01((t - introLen - fade) / loadLen);
                p = 1 - Mathf.Pow(1 - p, 1.6f);
                Vector2 c = r.center;
                if (mediaTex != null)
                {
                    // GIF / video in place of the icon
                    var box = new Rect(c.x - 200 * k, c.y - 228 * k - 112.5f * k, 400 * k, 225 * k);
                    GUI.DrawTextureWithTexCoords(BrandingWindow.Fit(box, mediaAspect), mediaTex, mediaUv);
                }
                else if (cp != null)
                {
                    // animated cockpit icon, then the static icon when loading completes
                    float s = 150 * k, done = Mathf.Clamp01((t - introLen - fade - loadLen) / fade);
                    BrandingCockpitIcon.Draw(new Rect(c.x - s / 2, c.y - 190 * k - s / 2, s, s), cp, icon, t, p, done, loadAlpha);
                    GUI.color = new Color(1, 1, 1, loadAlpha);
                }
                else
                {
                    // icon, aspect kept (at most 132 high, 290 wide)
                    float a = icon.width / (float)Mathf.Max(1, icon.height);
                    Vector2 isz = a >= 1 ? new Vector2(Mathf.Min(132 * a, 290), Mathf.Min(132 * a, 290) / a) : new Vector2(132 * a, 132);
                    isz *= k;
                    var ir = new Rect(c.x - isz.x / 2, c.y - 190 * k - isz.y / 2, isz.x, isz.y);
                    var m = GUI.matrix;
                    if (cfg.spinIcon) GUIUtility.RotateAroundPivot(t * 150f, ir.center);
                    GUI.DrawTexture(ir, icon); GUI.matrix = m;
                }
                // texts
                string title = string.IsNullOrEmpty(cfg.productName) ? PlayerSettings.productName : cfg.productName;
                Label(new Rect(r.x, c.y - 75 * k - cfg.titleSize * 0.8f * k, r.width, cfg.titleSize * 1.6f * k), title, cfg.titleSize * k, FontStyle.Bold, cfg.textColor, loadAlpha);
                if (!string.IsNullOrEmpty(cfg.companyName))
                    Label(new Rect(r.x, c.y - 75 * k + cfg.titleSize * 0.8f * k + 8 * k - cfg.topicSize * 0.75f * k, r.width, cfg.topicSize * 1.5f * k), cfg.companyName.ToUpperInvariant(), Mathf.Max(10, cfg.topicSize - 6) * k, FontStyle.Normal, cfg.textColor, loadAlpha * 0.55f);
                Label(new Rect(r.x + r.width * 0.1f, c.y + (string.IsNullOrEmpty(cfg.companyName) ? 0 : 30) * k - cfg.topicSize * 1.6f * k, r.width * 0.8f, cfg.topicSize * 3.2f * k), cfg.loadingTopic, cfg.topicSize * k, FontStyle.Normal, cfg.textColor, loadAlpha * 0.85f);
                // bar
                float bw = r.width * cfg.barWidth, bh = Mathf.Max(2, cfg.barHeight * k);
                var back = new Rect(c.x - bw / 2, c.y + 115 * k - bh / 2, bw, bh);
                float rad = cfg.barStyle == LoadingBarStyle.Rounded ? bh / 2 : 0;
                GUI.DrawTexture(back, white, ScaleMode.StretchToFill, true, 0, cfg.barBackColor * new Color(1, 1, 1, loadAlpha), 0, rad);
                var fill = new Rect(back.x, back.y, back.width * p, back.height);
                if (cfg.barStyle == LoadingBarStyle.Segmented)
                {
                    float seg = 14 * k, on = 10 * k;
                    for (float x = 0; x < fill.width; x += seg)
                        EditorGUI.DrawRect(new Rect(fill.x + x, fill.y, Mathf.Min(on, fill.width - x), fill.height), cfg.accentColor * new Color(1, 1, 1, loadAlpha));
                }
                else if (fill.width > 0.5f)
                {
                    GUI.DrawTexture(fill, white, ScaleMode.StretchToFill, true, 0, cfg.accentColor * new Color(1, 1, 1, loadAlpha), 0, Mathf.Min(rad, fill.width / 2));
                    if (cfg.barShimmer)
                    {
                        GUI.BeginClip(fill);
                        float sw = 160 * k, sx = (Mathf.Repeat(t * 0.7f, 1.6f) - 0.3f) * fill.width - sw / 2;
                        GUI.DrawTexture(new Rect(sx, 0, sw, fill.height), glow);
                        GUI.EndClip();
                    }
                }
                if (cfg.showPercentage)
                    Label(new Rect(r.x, back.yMax + cfg.percentSize * 0.4f * k, r.width, cfg.percentSize * 1.6f * k), Mathf.RoundToInt(p * 100) + "%", cfg.percentSize * k, FontStyle.Normal, cfg.textColor, loadAlpha * 0.75f);
            }
            GUI.color = Color.white;
        }

        void Label(Rect rr, string s, float size, FontStyle style, Color col, float alpha)
        {
            var st = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Max(6, Mathf.RoundToInt(size)), fontStyle = style, wordWrap = true, richText = false };
            if (cfg.font != null) st.font = cfg.font;
            col.a *= alpha; st.normal.textColor = col;
            GUI.Label(rr, s, st);
        }
    }
}
