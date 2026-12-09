/* Dungeon Knight — реклама в веб-версии (Weeks 14–15).
 *
 * Те же правила, что и в Android-версии с AdMob:
 *  - rewarded: только по кнопке «+1 LIFE (AD)», награда — только когда реклама досмотрена;
 *  - interstitial: только между уровнями, кулдаун 3 минуты считает Unity (Ads.cs);
 *  - banner: только в меню и на экране победы;
 *  - согласие спрашивается до первой рекламы, его можно поменять в Settings → PRIVACY OPTIONS.
 *
 * Провайдер: Google H5 Games Ads (Ad Placement API, adBreak) в тестовом режиме.
 * Для него нужен AdSense publisher ID (ca-pub-...). Пока он не указан в CONFIG,
 * показываются встроенные тестовые объявления с пометкой TEST AD — аналог тестовых
 * ID AdMob: та же последовательность колбэков, никаких настоящих показов и денег.
 */
(function () {
  var CONFIG = {
    publisherId: "",      // "ca-pub-XXXXXXXXXXXXXXXX" — только для финальной публикации
    bannerSlot: "",       // ID блока AdSense для баннера
    testMode: true,       // data-adbreak-test="on"
    testAdSeconds: 5,
    privacyUrl: "privacy.html"
  };

  var go = "Ads";
  var started = false;
  var rewardReady = false;
  var h5 = false;
  var busy = false;
  var bannerWanted = false;
  var pending = [];

  var CONSENT_KEY = "dk_ad_consent";   // "granted" | "denied"
  function consent() { try { return localStorage.getItem(CONSENT_KEY); } catch (e) { return null; } }
  function setConsent(v) { try { localStorage.setItem(CONSENT_KEY, v); } catch (e) {} }

  function send(method, arg) {
    var u = window.dkUnity;
    if (u) u.SendMessage(go, method, arg == null ? "" : String(arg));
    else pending.push([method, arg]);
  }
  function flush() {
    while (pending.length && window.dkUnity) {
      var m = pending.shift();
      window.dkUnity.SendMessage(go, m[0], m[1] == null ? "" : String(m[1]));
    }
  }
  function pushState() {
    // consentKnown, rewardReady, privacyOptionsAvailable
    send("OnWebState", (consent() ? 1 : 0) + "," + (rewardReady ? 1 : 0) + ",1");
  }

  function root() {
    return document.querySelector("#unity-fullscreen-container") || document.body;
  }
  function el(tag, cls, html) {
    var e = document.createElement(tag);
    if (cls) e.className = cls;
    if (html != null) e.innerHTML = html;
    return e;
  }

  // ---------------- согласие
  function showConsent(fromSettings) {
    if (document.querySelector(".dk-consent")) return;
    var box = el("div", "dk-overlay dk-consent");
    var card = el("div", "dk-card");
    card.appendChild(el("h2", null, "Dungeon Knight asks for your consent"));
    card.appendChild(el("p", null,
      "The free web version shows ads (a banner in menus, a short ad between levels, " +
      "and an optional ad for +1 life). With your consent the ad partner may use cookies " +
      "and similar data to personalise ads. Without it you still see ads, but not personalised ones. " +
      "<a href='" + CONFIG.privacyUrl + "' target='_blank' rel='noopener'>Privacy policy</a>."));
    card.appendChild(el("p", "dk-small",
      "Ойын жарнама көрсетеді. Келісім берсеңіз, жарнама сізге бейімделеді. · " +
      "Игра показывает рекламу. С согласием реклама будет персонализированной."));
    var row = el("div", "dk-row");
    var yes = el("button", "dk-btn dk-primary", "Consent");
    var no = el("button", "dk-btn", "Do not consent");
    row.appendChild(no); row.appendChild(yes);
    card.appendChild(row);
    box.appendChild(card);
    root().appendChild(box);
    function done(v) {
      var changed = consent() !== v;
      setConsent(v);
      box.remove();
      if (!started) start();
      else if (changed && h5) location.reload();   // AdSense читает настройку при загрузке
      pushState();
    }
    yes.onclick = function () { done("granted"); };
    no.onclick = function () { done("denied"); };
  }

  // ---------------- запуск провайдера
  function start() {
    started = true;
    if (CONFIG.publisherId) startH5(); else loadTestRewarded();
    setBanner(bannerWanted);
  }

  function startH5() {
    h5 = true;
    window.adsbygoogle = window.adsbygoogle || [];
    window.adBreak = window.adConfig = function (o) { window.adsbygoogle.push(o); };
    if (consent() !== "granted") window.adsbygoogle.requestNonPersonalizedAds = 1;
    var s = document.createElement("script");
    s.async = true;
    s.src = "https://pagead2.googlesyndication.com/pagead/js/adsbygoogle.js?client=" + CONFIG.publisherId;
    s.crossOrigin = "anonymous";
    if (CONFIG.testMode) s.setAttribute("data-adbreak-test", "on");
    s.setAttribute("data-ad-frequency-hint", "180s");
    document.head.appendChild(s);
    window.adConfig({
      preloadAdBreaks: "on",
      sound: "on",
      onReady: function () { rewardReady = true; pushState(); }
    });
  }

  function loadTestRewarded() {
    rewardReady = false;
    pushState();
    setTimeout(function () { rewardReady = true; pushState(); }, 1500);   // «загрузка» объявления
  }

  // ---------------- полноэкранные объявления
  function testAd(kind, onReward, onDone) {
    var box = el("div", "dk-overlay dk-ad");
    var label = el("div", "dk-ad-label", "TEST AD");
    var title = el("div", "dk-ad-title",
      kind === "reward" ? "Rewarded test ad" : "Interstitial test ad");
    var body = el("div", "dk-ad-body",
      kind === "reward"
        ? "Watch to the end to get <b>+1 life</b>. Closing early gives no reward."
        : "Short break between levels.");
    var timer = el("div", "dk-ad-timer", "");
    var close = el("button", "dk-ad-close", "✕");
    box.appendChild(label); box.appendChild(close);
    box.appendChild(title); box.appendChild(body); box.appendChild(timer);
    root().appendChild(box);

    var left = CONFIG.testAdSeconds, rewarded = false;
    close.style.visibility = kind === "reward" ? "visible" : "hidden";
    function tick() {
      if (left > 0) {
        timer.textContent = (kind === "reward" ? "Reward in " : "Ad ends in ") + left + "…";
        left--; t = setTimeout(tick, 1000);
      } else {
        timer.textContent = kind === "reward" ? "Reward granted — close the ad" : "You can close the ad";
        close.style.visibility = "visible";
        if (kind === "reward" && !rewarded) { rewarded = true; onReward(); }
      }
    }
    var t = null; tick();
    close.onclick = function () {
      // Закрыл rewarded раньше конца — как в AdMob: награды нет, игрок остаётся на экране смерти.
      clearTimeout(t); box.remove(); onDone();
    };
  }

  function beginFullScreen() { busy = true; send("OnWebAdStart"); }
  function endFullScreen() { busy = false; send("OnWebAdDone"); }

  function showRewarded() {
    if (busy || !rewardReady) return;
    rewardReady = false;
    pushState();
    beginFullScreen();
    if (h5) {
      var gotReward = false;
      window.adBreak({
        type: "reward", name: "revive",
        beforeAd: function () {}, afterAd: function () {},
        beforeReward: function (showAdFn) { showAdFn(); },
        adDismissed: function () {},
        adViewed: function () { gotReward = true; send("OnWebReward"); },
        adBreakDone: function () { endFullScreen(); rewardReady = true; pushState(); }
      });
      return;
    }
    testAd("reward",
      function () { send("OnWebReward"); },
      function () { endFullScreen(); loadTestRewarded(); });
  }

  function showInterstitial() {
    if (busy) { send("OnWebAdDone"); return; }
    beginFullScreen();
    if (h5) {
      window.adBreak({
        type: "next", name: "next-level",
        beforeAd: function () {}, afterAd: function () {},
        adBreakDone: function () { endFullScreen(); }
      });
      return;
    }
    testAd("next", function () {}, endFullScreen);
  }

  // ---------------- баннер (только меню)
  var bannerEl = null;
  function setBanner(show) {
    bannerWanted = show;
    if (!started) return;
    if (!show) { if (bannerEl) { bannerEl.remove(); bannerEl = null; } return; }
    if (bannerEl) return;
    bannerEl = el("div", "dk-banner");
    if (h5 && CONFIG.bannerSlot) {
      bannerEl.innerHTML = '<ins class="adsbygoogle" style="display:inline-block;width:320px;height:50px" ' +
        'data-ad-client="' + CONFIG.publisherId + '" data-ad-slot="' + CONFIG.bannerSlot + '"' +
        (CONFIG.testMode ? ' data-adtest="on"' : '') + '></ins>';
      root().appendChild(bannerEl);
      (window.adsbygoogle = window.adsbygoogle || []).push({});
    } else {
      bannerEl.innerHTML = '<span class="dk-ad-label">TEST AD</span> 320×50 banner · Dungeon Knight';
      root().appendChild(bannerEl);
    }
  }

  window.DKAds = {
    init: function (goName) {
      go = goName || "Ads";
      if (consent()) { if (!started) start(); }
      else showConsent(false);
      pushState();
    },
    unityReady: function (instance) { window.dkUnity = instance; flush(); },
    showRewarded: showRewarded,
    showInterstitial: showInterstitial,
    setBanner: setBanner,
    showConsent: showConsent
  };
})();
