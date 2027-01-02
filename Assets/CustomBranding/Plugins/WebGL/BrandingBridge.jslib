// Unity → page bridge for the custom WebGL loading screen (see the CustomBranding WebGL template).
mergeInto(LibraryManager.library, {
  BrandingJS_Progress: function (p) { if (typeof window !== 'undefined' && window.brandingSceneProgress) window.brandingSceneProgress(p); },
  BrandingJS_Ready: function () { if (typeof window !== 'undefined' && window.brandingReady) window.brandingReady(); }
});
