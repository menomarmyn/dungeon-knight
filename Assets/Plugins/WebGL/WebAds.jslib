// Мост Unity -> страница для рекламы в веб-версии.
// Вся логика рекламы живёт в WebGL-шаблоне (TemplateData/ads.js, объект window.DKAds).
// Ответы страница шлёт обратно через unityInstance.SendMessage("Ads", ...).
mergeInto(LibraryManager.library, {
  WebAds_Init: function (goName) {
    if (window.DKAds) window.DKAds.init(UTF8ToString(goName));
  },
  WebAds_ShowRewarded: function () {
    if (window.DKAds) window.DKAds.showRewarded();
  },
  WebAds_ShowInterstitial: function () {
    if (window.DKAds) window.DKAds.showInterstitial();
  },
  WebAds_SetBanner: function (show) {
    if (window.DKAds) window.DKAds.setBanner(show !== 0);
  },
  WebAds_ShowPrivacyOptions: function () {
    if (window.DKAds) window.DKAds.showConsent(true);
  },
  WebAds_Available: function () {
    return window.DKAds ? 1 : 0;
  }
});
