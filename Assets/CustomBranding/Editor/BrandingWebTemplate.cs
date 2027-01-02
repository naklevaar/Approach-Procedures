using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace CustomBranding.EditorTools
{
    /// <summary>
    /// Writes Assets/WebGLTemplates/CustomBranding: a page with no Unity logo, footer, progress bar or banner.
    /// The page shows the intro GIF (played natively by the browser, original timing), then the branded loading
    /// screen with the generated icon, the topic and real progress (download + start-up, then the first scene,
    /// reported by Unity). It fills the window or LMS frame and uses only relative paths, so it can be hosted anywhere.
    /// </summary>
    public static class BrandingWebTemplate
    {
        public const string Folder = "Assets/WebGLTemplates/CustomBranding";
        public const string TemplateId = "PROJECT:CustomBranding";

        /// <param name="videoUrl">page-relative URL of the loading video (served from StreamingAssets, so it is not stored twice), or null</param>
        public static void Write(BrandingConfig c, string gifFile, string videoUrl, string bgFile, string fontFile, Texture2D icon)
        {
            string data = Folder + "/TemplateData";
            if (Directory.Exists(data)) Directory.Delete(data, true);
            Directory.CreateDirectory(data);

            File.WriteAllBytes(data + "/icon.png", icon.EncodeToPNG());
            if (c.HasCockpit)   // animated cockpit icon layers
                foreach (var (n, t) in new[] { ("plate", c.cpPlate), ("ring", c.cpRing), ("glow", c.cpGlow), ("emblem", c.cpEmblem), ("flight", c.cpFlight) })
                    File.Copy(AssetDatabase.GetAssetPath(t), data + "/cp_" + n + ".png", true);
            bool gif = c.mediaType == LoadingMedia.AnimatedGif && c.hasGif && !string.IsNullOrEmpty(gifFile) && File.Exists(gifFile);
            if (gif) File.Copy(gifFile, data + "/intro.gif", true);
            string media = gif ? "gif" : c.mediaType == LoadingMedia.Video && c.hasVideo && !string.IsNullOrEmpty(videoUrl) ? "video" : "";
            string bgName = null;
            if (!string.IsNullOrEmpty(bgFile) && File.Exists(bgFile)) { bgName = "background" + Path.GetExtension(bgFile).ToLowerInvariant(); File.Copy(bgFile, data + "/" + bgName, true); }
            string fontName = null;
            if (!string.IsNullOrEmpty(fontFile) && File.Exists(fontFile)) { fontName = "brandfont" + Path.GetExtension(fontFile).ToLowerInvariant(); File.Copy(fontFile, data + "/" + fontName, true); }

            // favicon and template thumbnail from the icon
            var small = BrandingIconGenerator.FitSquare(icon, 64); File.WriteAllBytes(data + "/favicon.png", small.EncodeToPNG()); Object.DestroyImmediate(small);
            var thumb = BrandingIconGenerator.Splash(c.backgroundColor, icon, 256, 160); File.WriteAllBytes(Folder + "/thumbnail.png", thumb.EncodeToPNG()); Object.DestroyImmediate(thumb);

            File.WriteAllText(data + "/style.css", Css(c, bgName, fontName), new UTF8Encoding(false));
            File.WriteAllText(Folder + "/index.html", Html(c, media, videoUrl), new UTF8Encoding(false));
            AssetDatabase.Refresh();
        }

        static string Css(Color c) => "rgba(" + Mathf.RoundToInt(c.r * 255) + "," + Mathf.RoundToInt(c.g * 255) + "," + Mathf.RoundToInt(c.b * 255) + "," + c.a.ToString("0.###", CultureInfo.InvariantCulture) + ")";
        static string Px(float v) => v.ToString("0.##", CultureInfo.InvariantCulture) + "px";
        static string Esc(string s) => System.Net.WebUtility.HtmlEncode(s ?? "").Replace("{", "&#123;").Replace("}", "&#125;");

        static string Css(BrandingConfig c, string bg, string font)
        {
            // every line is indented: the template pre-processor treats lines starting with '#' as directives
            float vh = 100f / 1080f;   // reference 1080p sizes scale with the frame height
            string fam = font != null ? "'BrandFont', " : "";
            string radius = c.barStyle == LoadingBarStyle.Rounded ? Px(c.barHeight) : "0";
            var sb = new StringBuilder();
            if (font != null) sb.Append("  @font-face { font-family: 'BrandFont'; src: url('" + font + "'); font-display: block; }\n");
            sb.Append(@"  html, body { margin: 0; padding: 0; width: 100%; height: 100%; overflow: hidden; background: BGCOL; }
  body { font-family: FAM'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif; color: TXT; -webkit-font-smoothing: antialiased; }
  .cb-canvas { position: fixed; left: 0; top: 0; width: 100%; height: 100%; display: block; background: BGCOL; outline: none; }
  .cb-overlay { position: fixed; inset: 0; z-index: 10; background: BGCOL BGIMG; display: flex; align-items: center; justify-content: center; transition: opacity FADEs ease; }
  .cb-overlay.cb-hide { opacity: 0; pointer-events: none; }
  .cb-shade { position: absolute; inset: 0; background: SHADE; }
  .cb-view { position: absolute; inset: 0; display: flex; flex-direction: column; align-items: center; justify-content: center; transition: opacity FADEs ease; }
  .cb-off { opacity: 0; }
  .cb-gone { display: none !important; }
  .cb-intro .cb-media { width: 100%; height: 100%; object-fit: contain; display: block; }
  .cb-slot { display: flex; align-items: center; justify-content: center; }
  .cb-slot .cb-media { width: 37.04vh; height: 20.83vh; object-fit: contain; }
  .cb-icon { height: ICONvh; width: auto; max-width: calc(ICONvh * 2.2); object-fit: contain; }
  .cb-spin { animation: cb-spin 2.4s linear infinite; will-change: transform; }
  .cb-icon.cb-cockpit { position: relative; width: CPSZvh; height: CPSZvh; max-width: none; }
  .cp-l { position: absolute; left: 0; top: 0; width: 100%; height: 100%; transition: opacity FADEs ease; }
  .cp-ring { animation: cb-spin 90s linear infinite; will-change: transform; backface-visibility: hidden; }
  .cp-flight { animation: cb-spin 12s linear infinite; will-change: transform; backface-visibility: hidden; }
  .cp-glow { animation: cp-pulse 2.6s ease-in-out infinite alternate; }
  @keyframes cp-pulse { from { opacity: 0.3; } to { opacity: 0.8; } }
  .cp-final { opacity: 0; }
  .cb-cockpit.cp-done .cp-anim { opacity: 0; }
  .cb-cockpit.cp-done .cp-final { opacity: 1; }
  @keyframes cb-spin { from { transform: rotate(0deg); } to { transform: rotate(360deg); } }
  .cb-title { margin-top: 3.2vh; font-size: TITLEvh; font-weight: 700; letter-spacing: 0.02em; text-align: center; }
  .cb-company { margin-top: 0.6vh; font-size: COMPvh; letter-spacing: 0.25em; text-transform: uppercase; opacity: 0.55; text-align: center; }
  .cb-topic { margin-top: 2.2vh; max-width: 70vw; font-size: TOPICvh; opacity: 0.85; text-align: center; line-height: 1.35; min-height: 1em; }
  .cb-bar { position: relative; margin-top: 4vh; width: BARW%; height: BARHvh; min-height: 2px; background: BARBACK; border-radius: RAD; overflow: hidden; }
  .cb-fill { position: absolute; left: 0; top: 0; bottom: 0; width: 0%; background: FILL; border-radius: RAD; overflow: hidden; }
  .cb-shimmer { position: absolute; top: 0; bottom: 0; width: 160px; left: -160px; background: linear-gradient(90deg, rgba(255,255,255,0), rgba(255,255,255,0.45), rgba(255,255,255,0)); animation: cb-sweep 1.6s linear infinite; }
  @keyframes cb-sweep { from { left: -160px; } to { left: 100%; } }
  .cb-pct { margin-top: 1.6vh; font-size: PCTvh; opacity: 0.75; font-variant-numeric: tabular-nums; min-height: 1em; }
  .cb-msg { margin-top: 2vh; font-size: 1.8vh; color: #ffb4a8; max-width: 70vw; text-align: center; }
  @media (prefers-reduced-motion: reduce) { .cb-spin { animation-duration: 6s; } .cp-flight { animation-duration: 24s; } .cb-shimmer { display: none; } }
");
            string segs = "repeating-linear-gradient(90deg, ACC 0 10px, transparent 10px 14px)";
            sb.Replace("BGCOL", Css(c.backgroundColor)).Replace("TXT", Css(c.textColor)).Replace("FAM", fam)
              .Replace("BGIMG", bg != null ? "url('" + bg + "') center / cover no-repeat" : "")
              .Replace("SHADE", bg != null ? "rgba(0,0,0,0.35)" : "transparent")
              .Replace("FADE", c.fadeTime.ToString("0.##", CultureInfo.InvariantCulture))
              .Replace("CPSZ", (150 * vh).ToString("0.##", CultureInfo.InvariantCulture))
              .Replace("ICON", (132 * vh).ToString("0.##", CultureInfo.InvariantCulture))
              .Replace("TITLE", (c.titleSize * vh).ToString("0.##", CultureInfo.InvariantCulture))
              .Replace("COMP", (Mathf.Max(10, c.topicSize - 6) * vh).ToString("0.##", CultureInfo.InvariantCulture))
              .Replace("TOPIC", (c.topicSize * vh).ToString("0.##", CultureInfo.InvariantCulture))
              .Replace("PCT", (c.percentSize * vh).ToString("0.##", CultureInfo.InvariantCulture))
              .Replace("BARW", (c.barWidth * 100f).ToString("0.#", CultureInfo.InvariantCulture))
              .Replace("BARH", (c.barHeight * vh).ToString("0.###", CultureInfo.InvariantCulture))
              .Replace("BARBACK", Css(c.barBackColor)).Replace("RAD", radius)
              .Replace("FILL", c.barStyle == LoadingBarStyle.Segmented ? segs : "ACC")
              .Replace("ACC", Css(c.accentColor));
            if (!c.barShimmer || c.barStyle == LoadingBarStyle.Segmented) sb.Append("  .cb-shimmer { display: none; }\n");
            return sb.ToString();
        }

        /// <summary>The loading icon: a single image, or the stacked layers of the animated cockpit icon.</summary>
        static string IconTag(BrandingConfig c, bool hidden)
        {
            string gone = hidden ? " cb-gone" : "";
            if (!c.HasCockpit) return "<img id=\"cb-icon\" class=\"cb-icon" + (c.spinIcon ? " cb-spin" : "") + gone + "\" src=\"TemplateData/icon.png\" alt=\"\">";
            string r = (BrandingCockpitIcon.RingRadius * 100f).ToString("0.##", CultureInfo.InvariantCulture);
            string tint = "rgb(" + Mathf.RoundToInt(c.cpTint.r * 255) + "," + Mathf.RoundToInt(c.cpTint.g * 255) + "," + Mathf.RoundToInt(c.cpTint.b * 255) + ")";
            return "<div id=\"cb-icon\" class=\"cb-icon cb-cockpit" + gone + "\"><div class=\"cp-l cp-anim\">"
                 + "<img class=\"cp-l\" src=\"TemplateData/cp_plate.png\" alt=\"\">"
                 + "<img class=\"cp-l cp-ring\" src=\"TemplateData/cp_ring.png\" alt=\"\">"
                 + "<svg class=\"cp-l\" viewBox=\"0 0 100 100\"><circle id=\"cp-arc\" cx=\"50\" cy=\"50\" r=\"" + r + "\" fill=\"none\" stroke=\"" + tint + "\" stroke-width=\"1.5\" pathLength=\"100\" stroke-dasharray=\"0 100\" transform=\"rotate(-90 50 50)\"/></svg>"
                 + "<img class=\"cp-l cp-glow\" src=\"TemplateData/cp_glow.png\" alt=\"\">"
                 + "<img class=\"cp-l\" src=\"TemplateData/cp_emblem.png\" alt=\"\">"
                 + "<img class=\"cp-l cp-flight\" src=\"TemplateData/cp_flight.png\" alt=\"\">"
                 + "</div><img class=\"cp-l cp-final\" src=\"TemplateData/icon.png\" alt=\"\"></div>";
        }

        static string Html(BrandingConfig c, string media, string videoUrl)
        {
            string title = string.IsNullOrEmpty(c.productName) ? PlayerSettings.productName : c.productName;
            bool hasMedia = media != "", full = hasMedia && c.mediaFullScreenFirst;
            string mediaTag = media == "gif" ? "<img id=\"cb-media\" class=\"cb-media\" data-src=\"TemplateData/intro.gif\" alt=\"\">"
                            : media == "video" ? "<video id=\"cb-media\" class=\"cb-media\" data-src=\"" + Esc(videoUrl) + "\" muted playsinline loop preload=\"auto\"></video>" : "";
            var h = new StringBuilder();
            h.Append(@"<!DOCTYPE html>
<html lang=""en"">
  <head>
    <meta charset=""utf-8"">
    <meta name=""viewport"" content=""width=device-width, height=device-height, initial-scale=1.0, user-scalable=no, shrink-to-fit=yes"">
    <title>%%TITLE%%</title>
    <link rel=""icon"" type=""image/png"" href=""TemplateData/favicon.png"">
    <link rel=""stylesheet"" href=""TemplateData/style.css"">
    <link rel=""preload"" as=""image"" href=""TemplateData/icon.png"">
%%PRELOAD%%  </head>
  <body>
    <canvas id=""unity-canvas"" class=""cb-canvas"" tabindex=""-1""></canvas>
    <div id=""cb-overlay"" class=""cb-overlay"">
      <div class=""cb-shade""></div>
%%INTROVIEW%%      <div id=""cb-load"" class=""cb-view %%LOADCLASS%%"">
        <div id=""cb-slot"" class=""cb-slot"">%%ICONTAG%%%%SLOTMEDIA%%</div>
        <div class=""cb-title"">%%TITLE%%</div>
%%COMPANY%%        <div class=""cb-topic"">%%TOPIC%%</div>
        <div class=""cb-bar""><div id=""cb-fill"" class=""cb-fill""><div class=""cb-shimmer""></div></div></div>
        <div id=""cb-pct"" class=""cb-pct"">%%PCTINIT%%</div>
        <div id=""cb-msg"" class=""cb-msg""></div>
      </div>
    </div>
    <script>
      (function () {
        var MEDIA = '%%MEDIA%%', FULL_FIRST = %%FULLFIRST%%, LOOPS = %%LOOPS%%, GIF_MS = %%GIFMS%%, AUDIO = %%AUDIO%%, FADE_MS = %%FADEMS%%;
        var SHOW_PCT = %%SHOWPCT%%, DOWNLOAD_SHARE = 0.7;
        var overlay = document.getElementById('cb-overlay'), intro = document.getElementById('cb-intro'), load = document.getElementById('cb-load');
        var slot = document.getElementById('cb-slot'), icon = document.getElementById('cb-icon'), media = document.getElementById('cb-media');
        var cpArc = document.getElementById('cp-arc');
        var fill = document.getElementById('cb-fill'), pct = document.getElementById('cb-pct'), msg = document.getElementById('cb-msg');
        var target = 0, shown = 0, introDone = !(MEDIA && FULL_FIRST), ready = false, closed = false, sceneSeen = false, mediaStarted = false;

        // loading media (GIF / video): shown only once its first frame is ready (never a blank frame). With
        // FULL_FIRST it plays full-screen, then moves into the loading screen and keeps playing there. The download
        // runs in the background the whole time. Any failure falls back to the static icon.
        function endIntro(now) {
          if (introDone) return; introDone = true;
          if (intro) intro.classList.add('cb-off');
          setTimeout(function () { if (media) slot.appendChild(media); load.classList.remove('cb-off'); maybeClose(); }, now === true ? 0 : FADE_MS);
        }
        function useIcon() {
          if (media) { if (media.pause) media.pause(); if (media.parentNode) media.parentNode.removeChild(media); media = null; }
          icon.classList.remove('cb-gone'); endIntro(true);
        }
        function mediaOn(lenMs) {
          if (mediaStarted || !media) return; mediaStarted = true;
          if (!introDone) { intro.classList.remove('cb-off'); setTimeout(endIntro, lenMs * LOOPS); }
          else { icon.classList.add('cb-gone'); media.classList.remove('cb-gone'); }
        }
        if (MEDIA) {
          var src = media.getAttribute('data-src');
          if (MEDIA === 'gif') {
            var probe = new Image(); probe.onload = function () { media.src = src; mediaOn(GIF_MS); }; probe.onerror = useIcon; probe.src = src;
          } else {
            media.muted = !AUDIO;
            media.addEventListener('error', useIcon);
            media.addEventListener('canplay', function () {
              var pl = media.play();
              if (pl && pl.catch) pl.catch(function () { if (!media) return; media.muted = true; media.play().catch(useIcon); });   // browsers block autoplay with sound
              mediaOn(isFinite(media.duration) && media.duration > 0 ? media.duration * 1000 : 5000);
            }, { once: true });
            media.src = src; media.load();
          }
          setTimeout(function () { if (!mediaStarted) useIcon(); }, 6000);   // media unreachable: use the icon
        }

        function frame() {
          if (closed) return;
          shown += Math.max(0.0035, (target - shown) * 0.12); if (shown > target) shown = target;
          fill.style.width = (shown * 100).toFixed(2) + '%';
          if (cpArc) cpArc.setAttribute('stroke-dasharray', (shown * 100).toFixed(2) + ' 100');
          if (SHOW_PCT) pct.textContent = Math.round(shown * 100) + '%';
          requestAnimationFrame(frame);
        }
        requestAnimationFrame(frame);

        function maybeClose() {
          if (!ready || !introDone || closed) return;
          target = 1; window.brandingState.ready = true;
          (function finish() {
            if (shown < 0.999) { requestAnimationFrame(finish); return; }
            closed = true; fill.style.width = '100%'; if (SHOW_PCT) pct.textContent = '100%';
            if (cpArc) cpArc.setAttribute('stroke-dasharray', '100 100');
            var hide = function () {
              overlay.classList.add('cb-hide');
              setTimeout(function () {
                overlay.style.display = 'none';
                if (media && media.pause) { media.pause(); media.removeAttribute('src'); media.load(); }   // free the video decoder
              }, FADE_MS + 50);
            };
            // animated cockpit icon: settle on the static app icon, then show the app
            if (cpArc && !icon.classList.contains('cb-gone')) { icon.classList.add('cp-done'); setTimeout(hide, FADE_MS + 450); }
            else hide();
          })();
        }

        // called by the game (BrandingLoader) while the first scene loads, and when it is on screen
        window.brandingState = { scene: 0, ready: false, fallback: false };
        window.brandingSceneProgress = function (p) { sceneSeen = true; window.brandingState.scene = p; target = Math.max(target, DOWNLOAD_SHARE + (1 - DOWNLOAD_SHARE) * p); };
        window.brandingReady = function () { ready = true; maybeClose(); };

        var canvas = document.getElementById('unity-canvas');

        // the page always fills the window / LMS frame (no full-screen switch)
        var config = {
          arguments: [],
          dataUrl: ""Build/{{{ DATA_FILENAME }}}"",
          frameworkUrl: ""Build/{{{ FRAMEWORK_FILENAME }}}"",
#if USE_THREADS
          workerUrl: ""Build/{{{ WORKER_FILENAME }}}"",
#endif
#if USE_WASM
          codeUrl: ""Build/{{{ CODE_FILENAME }}}"",
#endif
#if SYMBOLS_FILENAME
          symbolsUrl: ""Build/{{{ SYMBOLS_FILENAME }}}"",
#endif
          streamingAssetsUrl: ""StreamingAssets"",
          companyName: {{{ JSON.stringify(COMPANY_NAME) }}},
          productName: {{{ JSON.stringify(PRODUCT_NAME) }}},
          productVersion: {{{ JSON.stringify(PRODUCT_VERSION) }}},
          showBanner: function (m, type) { if (type === 'error') msg.textContent = m; else console.warn(m); }
        };
        var script = document.createElement('script');
        script.src = ""Build/{{{ LOADER_FILENAME }}}"";
        script.onload = function () {
          createUnityInstance(canvas, config, function (p) { target = Math.max(target, p * DOWNLOAD_SHARE); })
            .then(function (inst) {
              target = Math.max(target, DOWNLOAD_SHARE);
              // a build without the startup scene never reports: do not keep the overlay up
              setTimeout(function () { if (!sceneSeen) { window.brandingState.fallback = true; ready = true; maybeClose(); } }, 15000);
            })
            .catch(function (e) { msg.textContent = 'This content could not be started: ' + e; });
        };
        script.onerror = function () { msg.textContent = 'This content could not be loaded. Please check your connection and reload.'; };
        document.body.appendChild(script);
      })();
    </script>
  </body>
</html>
");
            h.Replace("%%PRELOAD%%", media == "gif" ? "    <link rel=\"preload\" as=\"image\" href=\"TemplateData/intro.gif\">\n" : "")
             .Replace("%%INTROVIEW%%", full ? "      <div id=\"cb-intro\" class=\"cb-view cb-intro cb-off\">" + mediaTag + "</div>\n" : "")
             .Replace("%%SLOTMEDIA%%", hasMedia && !full ? mediaTag.Replace("class=\"cb-media\"", "class=\"cb-media cb-gone\"") : "")
             .Replace("%%ICONTAG%%", IconTag(c, full))
             .Replace("%%LOADCLASS%%", full ? "cb-off" : "")
             .Replace("%%MEDIA%%", media)
             .Replace("%%FULLFIRST%%", full ? "true" : "false")
             .Replace("%%LOOPS%%", Mathf.Max(1, c.gifLoops).ToString(CultureInfo.InvariantCulture))
             .Replace("%%GIFMS%%", Mathf.RoundToInt(Mathf.Max(0.1f, c.gifDuration) * 1000f).ToString(CultureInfo.InvariantCulture))
             .Replace("%%AUDIO%%", c.videoAudio ? "true" : "false")
             .Replace("%%COMPANY%%", string.IsNullOrEmpty(c.companyName) ? "" : "        <div class=\"cb-company\">" + Esc(c.companyName) + "</div>\n")
             .Replace("%%TITLE%%", Esc(title)).Replace("%%TOPIC%%", Esc(c.loadingTopic))
             .Replace("%%PCTINIT%%", c.showPercentage ? "0%" : "")
             .Replace("%%SHOWPCT%%", c.showPercentage ? "true" : "false")
             .Replace("%%FADEMS%%", Mathf.RoundToInt(c.fadeTime * 1000).ToString(CultureInfo.InvariantCulture));
            return h.ToString();
        }
    }
}
