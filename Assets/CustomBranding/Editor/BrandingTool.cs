using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CustomBranding.EditorTools
{
    /// <summary>Applies / restores the project branding. Used by the window, the build check and automation.</summary>
    public static class BrandingTool
    {
        public const string Root = "Assets/CustomBranding";
        public const string ConfigPath = Root + "/Resources/BrandingConfig.asset";
        public const string GeneratedDir = Root + "/Generated";
        public const string IconPath = GeneratedDir + "/LoadingIcon.png";
        public const string SplashPath = GeneratedDir + "/StartupSplash.png";
        public const string CockpitDir = GeneratedDir + "/CockpitIcon";
        public const string UserDir = Root + "/UserContent";
        public const string StartupScene = Root + "/Scenes/BrandingStartup.unity";
        public const string StreamingDir = "Assets/StreamingAssets/Branding";
        public const string SheetFile = "Branding/intro_sheet.png";
        public static readonly string[] VideoExtensions = { ".mp4", ".webm" };
        public static readonly string[] IconExtensions = { ".png", ".jpg", ".jpeg" };
        public static bool HasExt(string path, string[] exts) => !string.IsNullOrEmpty(path) && exts.Contains(Path.GetExtension(path).ToLowerInvariant());
        const string BackupPath = "ProjectSettings/CustomBrandingBackup.json";

        public struct Msg { public MessageType type; public string text; public Msg(MessageType t, string s) { type = t; text = s; } }

        [Serializable]
        class Backup
        {
            public string companyName, productName, webGLTemplate;
            public bool splashShow, splashUnityLogo;
            public Color splashBackground;
            public string[] logoPaths = new string[0];
            public float[] logoDurations = new float[0];
            public string androidSplash, vrSplash;
            public int androidSplashScale;
            public int androidFullscreen = -1;   // -1: not recorded (backup from an older version of the tool)
            public string[] scenes = new string[0];
            public bool[] scenesEnabled = new bool[0];
        }

        public static bool IsApplied => File.Exists(BackupPath);

        public static BrandingConfig GetOrCreateConfig()
        {
            var c = AssetDatabase.LoadAssetAtPath<BrandingConfig>(ConfigPath);
            if (c != null) return c;
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            c = ScriptableObject.CreateInstance<BrandingConfig>();
            c.companyName = PlayerSettings.companyName == "DefaultCompany" ? "" : PlayerSettings.companyName;
            c.productName = PlayerSettings.productName;
            AssetDatabase.CreateAsset(c, ConfigPath);
            AssetDatabase.SaveAssets();
            return c;
        }

        // ------------------------------------------------------------------ validation
        public static List<Msg> Validate(BrandingConfig c)
        {
            var m = new List<Msg>();
            if (string.IsNullOrWhiteSpace(c.loadingTopic)) m.Add(new Msg(MessageType.Warning, "Loading topic is empty: the loading screen will show the title only."));
            if (string.IsNullOrWhiteSpace(c.productName)) m.Add(new Msg(MessageType.Warning, "Project name is empty: the loading screen title uses the Player Settings product name (" + PlayerSettings.productName + ")."));
            if (c.customIcon != null && !HasExt(AssetDatabase.GetAssetPath(c.customIcon), IconExtensions))
                m.Add(new Msg(MessageType.Error, "The loading icon must be a PNG or JPG image: " + AssetDatabase.GetAssetPath(c.customIcon)));
            if (c.mediaType == LoadingMedia.AnimatedGif)
            {
                if (string.IsNullOrEmpty(c.gifSourcePath)) m.Add(new Msg(MessageType.Warning, "Animated GIF is selected but no GIF is chosen: the static icon is used."));
                else if (!File.Exists(c.gifSourcePath)) m.Add(new Msg(MessageType.Error, "GIF not found: " + c.gifSourcePath));
                else
                {
                    var bytes = File.ReadAllBytes(c.gifSourcePath);
                    if (!GifDecoder.IsGif(bytes)) m.Add(new Msg(MessageType.Error, "The file is not a valid GIF: " + c.gifSourcePath));
                    else
                    {
                        GifDecoder.Scan(bytes, out int w, out int h, out int n);
                        if (n == 0) m.Add(new Msg(MessageType.Error, "The GIF contains no frames."));
                        if (bytes.Length > 8 * 1024 * 1024) m.Add(new Msg(MessageType.Warning, $"The GIF is {bytes.Length / 1048576f:0.0} MB: learners download it before anything else; under 3 MB is recommended."));
                        if (n > 240) m.Add(new Msg(MessageType.Warning, $"The GIF has {n} frames; it will be stored at reduced size on Android / Quest."));
                    }
                }
            }
            if (c.mediaType == LoadingMedia.Video)
            {
                if (string.IsNullOrEmpty(c.videoSourcePath)) m.Add(new Msg(MessageType.Warning, "Video is selected but no video is chosen: the static icon is used."));
                else if (!File.Exists(c.videoSourcePath)) m.Add(new Msg(MessageType.Error, "Video not found: " + c.videoSourcePath));
                else if (!HasExt(c.videoSourcePath, VideoExtensions)) m.Add(new Msg(MessageType.Error, "Unsupported video format: use MP4 (H.264 video, AAC audio) or WebM (VP8/VP9)."));
                else
                {
                    long len = new FileInfo(c.videoSourcePath).Length;
                    if (len > 25L * 1024 * 1024) m.Add(new Msg(MessageType.Warning, $"The video is {len / 1048576f:0.0} MB: it is added to every build; under 10 MB is recommended."));
                    if (c.videoSourcePath.ToLowerInvariant().EndsWith(".webm")) m.Add(new Msg(MessageType.Info, "WebM does not play in some Safari / iOS versions; MP4 (H.264) plays in every browser and on Android / Quest."));
                }
            }
            if (c.font != null)
            {
                string fp = AssetDatabase.GetAssetPath(c.font);
                string ext = Path.GetExtension(fp).ToLowerInvariant();
                if (ext != ".ttf" && ext != ".otf") m.Add(new Msg(MessageType.Warning, "The font is not a .ttf/.otf file, so the WebGL page uses the system font (the app itself uses your font)."));
            }
            if (c.cockpitIcon && c.cockpitEmblem != null && !HasExt(AssetDatabase.GetAssetPath(c.cockpitEmblem), IconExtensions))
                m.Add(new Msg(MessageType.Error, "The cockpit icon emblem must be a PNG (with transparency) or JPG image."));
            if (c.cockpitIcon && c.cockpitEmblem == null) m.Add(new Msg(MessageType.Info, "Animated cockpit icon without an emblem: compass and aircraft only."));
            if (c.background != null)
            {
                string ext = Path.GetExtension(AssetDatabase.GetAssetPath(c.background)).ToLowerInvariant();
                if (ext != ".png" && ext != ".jpg" && ext != ".jpeg") m.Add(new Msg(MessageType.Warning, "The background is not PNG/JPG: the WebGL page shows the background colour (the app shows the image)."));
            }
            if (!EditorBuildSettings.scenes.Any(s => s.enabled && s.path != StartupScene)) m.Add(new Msg(MessageType.Error, "Build Settings has no scene to load after the startup screen."));
            return m;
        }

        // ------------------------------------------------------------------ apply
        public static List<Msg> Apply(BrandingConfig c)
        {
            var log = Validate(c);
            if (log.Any(x => x.type == MessageType.Error)) { log.Insert(0, new Msg(MessageType.Error, "Branding not applied: fix the errors below.")); return log; }
            try
            {
                EditorUtility.DisplayProgressBar("Custom Project Branding", "Saving current settings", 0.05f);
                if (!IsApplied) SaveBackup();
                else
                {
                    var bk = JsonUtility.FromJson<Backup>(File.ReadAllText(BackupPath));
                    if (bk.androidFullscreen < 0) { bk.androidFullscreen = PlayerSettings.Android.startInFullscreen ? 1 : 0; File.WriteAllText(BackupPath, JsonUtility.ToJson(bk, true)); }
                }

                // 1. loading icon (your image, or the generated aviation icon when none is set) + startup splash image
                EditorUtility.DisplayProgressBar("Custom Project Branding", "Preparing the loading icon", 0.15f);
                Directory.CreateDirectory(GeneratedDir);
                Texture2D icon;
                if (c.customIcon != null)
                {
                    string ip = AssetDatabase.GetAssetPath(c.customIcon);
                    icon = BrandingIconGenerator.LoadReadable(ip);
                    if (icon == null) throw new Exception("the loading icon image could not be read: " + ip);
                    ConfigureTexture(ip, 512);
                    c.loadingIcon = c.customIcon;
                    log.Add(new Msg(MessageType.Info, $"Loading icon: your image ({icon.width}x{icon.height})."));
                }
                else
                {
                    icon = BrandingIconGenerator.Icon(c.accentColor);
                    File.WriteAllBytes(IconPath, icon.EncodeToPNG());
                    AssetDatabase.ImportAsset(IconPath); ConfigureTexture(IconPath, 256);
                    c.loadingIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
                    log.Add(new Msg(MessageType.Info, "Loading icon: generated aviation icon."));
                }
                BuildCockpitLayers(c, log);
                var splash = BrandingIconGenerator.Splash(c.backgroundColor, icon);
                File.WriteAllBytes(SplashPath, splash.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(splash);
                AssetDatabase.ImportAsset(SplashPath); ConfigureTexture(SplashPath, 1024);

                // 2. loading media: only the selected kind goes into the build (nothing unused is shipped)
                //    GIF → sprite sheet for the app (the WebGL page plays the GIF itself); video → StreamingAssets copy
                EditorUtility.DisplayProgressBar("Custom Project Branding", "Preparing the loading media", 0.3f);
                if (Directory.Exists(StreamingDir)) { AssetDatabase.DeleteAsset(StreamingDir); }
                c.hasGif = false; c.gifSheetFile = ""; c.gifDelays = new float[0]; c.gifDuration = 0; c.gifFrames = 0;
                c.hasVideo = false; c.videoFile = "";
                string webVideo = null;
                if (c.mediaType == LoadingMedia.Video && File.Exists(c.videoSourcePath) && HasExt(c.videoSourcePath, VideoExtensions))
                {
                    Directory.CreateDirectory(StreamingDir);
                    c.videoFile = "Branding/intro" + Path.GetExtension(c.videoSourcePath).ToLowerInvariant();
                    File.Copy(c.videoSourcePath, "Assets/StreamingAssets/" + c.videoFile, true);
                    c.hasVideo = true; webVideo = "StreamingAssets/" + c.videoFile;
                    log.Add(new Msg(MessageType.Info, $"Loading video: {Path.GetFileName(c.videoSourcePath)} ({new FileInfo(c.videoSourcePath).Length / 1048576f:0.0} MB)."));
                }
                if (c.mediaType == LoadingMedia.AnimatedGif && !string.IsNullOrEmpty(c.gifSourcePath) && File.Exists(c.gifSourcePath))
                {
                    var r = GifDecoder.Decode(File.ReadAllBytes(c.gifSourcePath), 512, 4096);
                    Directory.CreateDirectory(StreamingDir);
                    File.WriteAllBytes("Assets/StreamingAssets/" + SheetFile, r.sheet.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(r.sheet);
                    c.hasGif = true; c.gifSheetFile = SheetFile; c.gifFrames = r.frames; c.gifColumns = r.columns; c.gifRows = r.rows;
                    c.gifFrameWidth = r.frameW; c.gifFrameHeight = r.frameH; c.gifDelays = r.delays; c.gifDuration = r.duration;
                    log.Add(new Msg(MessageType.Info, $"Intro GIF: {r.frames} frames, {r.duration:0.00} s, {r.srcW}x{r.srcH} (sheet {r.columns}x{r.rows} of {r.frameW}x{r.frameH})."));
                    if (r.warning != null) log.Add(new Msg(MessageType.Warning, r.warning));
                }
                EditorUtility.SetDirty(c);

                // 3. Player settings: names, Unity splash screen, platform start-up images
                EditorUtility.DisplayProgressBar("Custom Project Branding", "Updating Player Settings", 0.5f);
                if (!string.IsNullOrWhiteSpace(c.companyName)) PlayerSettings.companyName = c.companyName.Trim();
                if (!string.IsNullOrWhiteSpace(c.productName)) PlayerSettings.productName = c.productName.Trim();
                PlayerSettings.SplashScreen.showUnityLogo = false;
                PlayerSettings.SplashScreen.logos = new PlayerSettings.SplashScreenLogo[0];
                PlayerSettings.SplashScreen.backgroundColor = c.backgroundColor;
                PlayerSettings.SplashScreen.background = null;
                PlayerSettings.SplashScreen.show = false;
                if (PlayerSettings.SplashScreen.show)
                    log.Add(new Msg(MessageType.Warning, "LIMITATION: this Unity licence does not allow turning the Unity splash screen off. It still shows before the custom startup."));
                else log.Add(new Msg(MessageType.Info, "Unity splash screen and Unity logo: disabled."));
                var splashTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SplashPath);
                SetPlayerProperty("androidSplashScreen", splashTex, log);
                SetPlayerInt("AndroidSplashScreenScale", 0);
                SetPlayerProperty("m_VirtualRealitySplashScreen", splashTex, log);
                PlayerSettings.Android.startInFullscreen = true;   // Android / Quest: full screen from the first frame, no system bars

                // 4. start-up scene in front of the application's own first scene
                EditorUtility.DisplayProgressBar("Custom Project Branding", "Creating the startup scene", 0.65f);
                CreateStartupScene(c);
                var list = EditorBuildSettings.scenes.Where(s => s.path != StartupScene).ToList();
                list.Insert(0, new EditorBuildSettingsScene(StartupScene, true));
                EditorBuildSettings.scenes = list.ToArray();

                // 5. WebGL template
                EditorUtility.DisplayProgressBar("Custom Project Branding", "Writing the WebGL template", 0.8f);
                string bg = c.background != null ? AssetDatabase.GetAssetPath(c.background) : null;
                if (bg != null) { var e = Path.GetExtension(bg).ToLowerInvariant(); if (e != ".png" && e != ".jpg" && e != ".jpeg") bg = null; }
                string font = c.font != null ? AssetDatabase.GetAssetPath(c.font) : null;
                if (font != null) { var e = Path.GetExtension(font).ToLowerInvariant(); if (e != ".ttf" && e != ".otf") font = null; }
                BrandingWebTemplate.Write(c, c.hasGif ? c.gifSourcePath : null, webVideo, bg, font, icon);
                PlayerSettings.WebGL.template = BrandingWebTemplate.TemplateId;
                UnityEngine.Object.DestroyImmediate(icon);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                log.Insert(0, new Msg(MessageType.Info, "Branding applied. Startup scene: " + StartupScene + ", WebGL template: " + BrandingWebTemplate.TemplateId + "."));
            }
            catch (Exception e)
            {
                log.Insert(0, new Msg(MessageType.Error, "Apply failed: " + e.Message));
                Debug.LogException(e);
            }
            finally { EditorUtility.ClearProgressBar(); }
            return log;
        }

        /// <summary>Animated cockpit icon: generates the layers (plate, compass ring, arc, glow, emblem, aircraft).</summary>
        static void BuildCockpitLayers(BrandingConfig c, List<Msg> log)
        {
            c.cpPlate = c.cpRing = c.cpArc = c.cpGlow = c.cpEmblem = c.cpFlight = null;
            if (!c.cockpitIcon) return;
            var em = c.cockpitEmblem != null ? BrandingIconGenerator.LoadReadable(AssetDatabase.GetAssetPath(c.cockpitEmblem)) : null;
            var L = BrandingCockpitIcon.Build(em, 512);
            if (em != null) UnityEngine.Object.DestroyImmediate(em);
            Directory.CreateDirectory(CockpitDir);
            var tex = L.All; var outTex = new Texture2D[tex.Length];
            for (int i = 0; i < tex.Length; i++)
            {
                string path = CockpitDir + "/cp_" + BrandingCockpitIcon.Names[i] + ".png";
                File.WriteAllBytes(path, tex[i].EncodeToPNG());
                AssetDatabase.ImportAsset(path); ConfigureTexture(path, 512, true);   // mipmaps: no shimmer while rotating
                outTex[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            c.cpPlate = outTex[0]; c.cpRing = outTex[1]; c.cpArc = outTex[2]; c.cpGlow = outTex[3]; c.cpEmblem = outTex[4]; c.cpFlight = outTex[5];
            c.cpTint = L.tint;
            L.Destroy();
            log.Add(new Msg(MessageType.Info, "Animated cockpit icon: generated (compass, orbiting aircraft, " + (c.cockpitEmblem != null ? "your emblem" : "no emblem") + "); it settles on the static icon when loading completes."));
        }

        public static void ConfigureTexture(string path, int max, bool mips = false)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti == null) return;
            ti.textureType = TextureImporterType.Default; ti.mipmapEnabled = mips; ti.alphaIsTransparency = true;
            ti.filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = max; ti.sRGBTexture = true;
            ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.npotScale = TextureImporterNPOTScale.None;
            ti.SaveAndReimport();
        }

        static SerializedObject PlayerSO() => new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));

        static void SetPlayerProperty(string name, UnityEngine.Object value, List<Msg> log)
        {
            var so = PlayerSO(); var p = so.FindProperty(name);
            if (p == null) { log?.Add(new Msg(MessageType.Warning, "Player setting '" + name + "' not found in this Unity version (skipped).")); return; }
            p.objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetPlayerInt(string name, int v) { var so = PlayerSO(); var p = so.FindProperty(name); if (p == null) return; p.intValue = v; so.ApplyModifiedPropertiesWithoutUndo(); }
        static string GetPlayerObjectPath(string name) { var p = PlayerSO().FindProperty(name); return p != null && p.objectReferenceValue != null ? AssetDatabase.GetAssetPath(p.objectReferenceValue) : ""; }
        static int GetPlayerInt(string name) { var p = PlayerSO().FindProperty(name); return p != null ? p.intValue : 0; }

        static void CreateStartupScene(BrandingConfig c)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StartupScene));
            var active = SceneManager.GetActiveScene();
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(s);
            try
            {
                var camGo = new GameObject("StartupCamera");
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = c.backgroundColor; cam.cullingMask = 0;
                cam.allowMSAA = false; cam.allowHDR = false;
                camGo.AddComponent<AudioListener>();
                new GameObject("BrandingStartup").AddComponent<BrandingBootstrap>();
                EditorSceneManager.SaveScene(s, StartupScene);
            }
            finally
            {
                if (active.IsValid()) SceneManager.SetActiveScene(active);
                EditorSceneManager.CloseScene(s, true);
            }
        }

        // ------------------------------------------------------------------ backup / restore
        static void SaveBackup()
        {
            var b = new Backup
            {
                companyName = PlayerSettings.companyName, productName = PlayerSettings.productName, webGLTemplate = PlayerSettings.WebGL.template,
                splashShow = PlayerSettings.SplashScreen.show, splashUnityLogo = PlayerSettings.SplashScreen.showUnityLogo,
                splashBackground = PlayerSettings.SplashScreen.backgroundColor,
                androidSplash = GetPlayerObjectPath("androidSplashScreen"), vrSplash = GetPlayerObjectPath("m_VirtualRealitySplashScreen"),
                androidSplashScale = GetPlayerInt("AndroidSplashScreenScale"), androidFullscreen = PlayerSettings.Android.startInFullscreen ? 1 : 0,
                scenes = EditorBuildSettings.scenes.Select(s => s.path).ToArray(), scenesEnabled = EditorBuildSettings.scenes.Select(s => s.enabled).ToArray()
            };
            var logos = PlayerSettings.SplashScreen.logos ?? new PlayerSettings.SplashScreenLogo[0];
            b.logoPaths = logos.Select(l => l.logo != null ? AssetDatabase.GetAssetPath(l.logo) : "").ToArray();
            b.logoDurations = logos.Select(l => l.duration).ToArray();
            File.WriteAllText(BackupPath, JsonUtility.ToJson(b, true));
        }

        public static List<Msg> Restore()
        {
            var log = new List<Msg>();
            if (!IsApplied) { log.Add(new Msg(MessageType.Info, "Nothing to restore: branding has not been applied (or was already restored).")); return log; }
            var b = JsonUtility.FromJson<Backup>(File.ReadAllText(BackupPath));
            PlayerSettings.companyName = b.companyName; PlayerSettings.productName = b.productName;
            PlayerSettings.WebGL.template = b.webGLTemplate;
            PlayerSettings.SplashScreen.backgroundColor = b.splashBackground;
            PlayerSettings.SplashScreen.show = b.splashShow; PlayerSettings.SplashScreen.showUnityLogo = b.splashUnityLogo;
            var logos = new List<PlayerSettings.SplashScreenLogo>();
            for (int i = 0; i < b.logoPaths.Length; i++)
            {
                var spr = string.IsNullOrEmpty(b.logoPaths[i]) ? null : AssetDatabase.LoadAssetAtPath<Sprite>(b.logoPaths[i]);
                logos.Add(PlayerSettings.SplashScreenLogo.Create(i < b.logoDurations.Length ? b.logoDurations[i] : 2f, spr));
            }
            PlayerSettings.SplashScreen.logos = logos.ToArray();
            SetPlayerProperty("androidSplashScreen", string.IsNullOrEmpty(b.androidSplash) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(b.androidSplash), null);
            SetPlayerProperty("m_VirtualRealitySplashScreen", string.IsNullOrEmpty(b.vrSplash) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(b.vrSplash), null);
            SetPlayerInt("AndroidSplashScreenScale", b.androidSplashScale);
            if (b.androidFullscreen >= 0) PlayerSettings.Android.startInFullscreen = b.androidFullscreen == 1;
            // build list: the original scenes, without the startup scene
            var keep = new List<EditorBuildSettingsScene>();
            for (int i = 0; i < b.scenes.Length; i++) if (b.scenes[i] != StartupScene && File.Exists(b.scenes[i])) keep.Add(new EditorBuildSettingsScene(b.scenes[i], b.scenesEnabled[i]));
            foreach (var s in EditorBuildSettings.scenes) if (s.path != StartupScene && !keep.Any(k => k.path == s.path)) keep.Add(s);
            EditorBuildSettings.scenes = keep.ToArray();
            if (Directory.Exists(StreamingDir)) AssetDatabase.DeleteAsset(StreamingDir);
            File.Delete(BackupPath);
            AssetDatabase.SaveAssets();
            log.Add(new Msg(MessageType.Info, "Original Unity settings restored: names, splash screen, WebGL template (" + b.webGLTemplate + "), start-up images and build scene list. Your branding fields are kept, so Apply re-enables them."));
            return log;
        }

        // ------------------------------------------------------------------ inspection (validation report)
        public static List<Msg> Inspect()
        {
            var m = new List<Msg>();
            void Check(bool ok, string good, string bad) => m.Add(new Msg(ok ? MessageType.Info : MessageType.Warning, (ok ? "✔ " : "✖ ") + (ok ? good : bad)));
            Check(!PlayerSettings.SplashScreen.show, "Unity splash screen off", "Unity splash screen is ON");
            Check(!PlayerSettings.SplashScreen.showUnityLogo || !PlayerSettings.SplashScreen.show, "Unity logo not shown", "Unity logo is shown");
            Check(PlayerSettings.WebGL.template == BrandingWebTemplate.TemplateId, "WebGL template: custom (no Unity logo, bar or footer)", "WebGL template is " + PlayerSettings.WebGL.template);
            Check(File.Exists(BrandingWebTemplate.Folder + "/index.html"), "WebGL template files present", "WebGL template files missing");
            var sc = EditorBuildSettings.scenes;
            Check(sc.Length > 1 && sc[0].path == StartupScene && sc[0].enabled, "Startup scene is first in Build Settings", "Startup scene is not first in Build Settings");
            var cfg = AssetDatabase.LoadAssetAtPath<BrandingConfig>(ConfigPath);
            if (cfg != null)
            {
                if (cfg.cockpitIcon) Check(cfg.HasCockpit, "Animated cockpit icon: layers generated", "Animated cockpit icon: layers missing (press Apply)");
                Check(cfg.loadingIcon != null, "Loading icon: " + (cfg.customIcon != null ? "your image" : "generated aviation icon"), "Loading icon missing (press Apply)");
                string media = cfg.mediaType == LoadingMedia.AnimatedGif ? (cfg.hasGif ? "animated GIF" : "animated GIF selected but not applied, icon shown")
                             : cfg.mediaType == LoadingMedia.Video ? (cfg.hasVideo ? "video (" + cfg.videoFile + ")" : "video selected but not applied, icon shown") : "static icon";
                m.Add(new Msg(MessageType.Info, "Loading media: " + media));
            }
            Check(PlayerSettings.Android.startInFullscreen, "Android / Quest: starts in full screen", "Android / Quest: does not start in full screen");
            Check(!string.IsNullOrEmpty(GetPlayerObjectPath("androidSplashScreen")), "Android start-up image: custom", "Android start-up image not set");
            Check(PlayerSettings.companyName != "DefaultCompany", "Company name: " + PlayerSettings.companyName, "Company name is still 'DefaultCompany'");
            m.Add(new Msg(MessageType.Info, "Product name: " + PlayerSettings.productName));
            return m;
        }
    }

    /// <summary>Warns in the build log if a build would show default branding.</summary>
    class BrandingBuildCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report)
        {
            if (!BrandingTool.IsApplied) return;
            var sc = EditorBuildSettings.scenes;
            if (sc.Length == 0 || sc[0].path != BrandingTool.StartupScene) Debug.LogWarning("[Branding] The startup scene is not first in Build Settings: the custom startup will not run. Press Apply in Tools → Custom Project Branding.");
            if (report.summary.platform == BuildTarget.WebGL && PlayerSettings.WebGL.template != BrandingWebTemplate.TemplateId) Debug.LogWarning("[Branding] WebGL template is not the custom one: the default Unity loader will show.");
            if (PlayerSettings.SplashScreen.show) Debug.LogWarning("[Branding] The Unity splash screen is enabled.");
        }
    }
}
