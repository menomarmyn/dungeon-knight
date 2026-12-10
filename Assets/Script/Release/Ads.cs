using System;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_ANDROID || UNITY_IOS
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

// Неделя 14–15: реклама AdMob по правилам курса.
// Rewarded: игрок сам жмёт «+1 LIFE (AD)» на экране смерти, награда — только в колбэке Show(reward).
// Interstitial: только между уровнями и не чаще раза в 3 минуты после ЛЮБОЙ полноэкранной рекламы.
// Banner: только в меню и на экране победы, в уровне его нет.
// Перед первым запросом рекламы — согласие через Google UMP (для EEA, UK, Швейцарии).
// WebGL (GitHub Pages): те же правила, показы делает страница (WebGL-шаблон DungeonKnight, TemplateData/ads.js)
// через Google H5 Games Ads в тестовом режиме; мост — Assets/Plugins/WebGL/WebAds.jslib.
// В редакторе реклама выключена.
public class Ads : MonoBehaviour
{
    public static Ads Instance { get; private set; }

    public const string PrivacyPolicyUrl = "https://menomarmyn.github.io/dungeon-knight/privacy.html";
    const float InterstitialCooldown = 180f;

#if UNITY_ANDROID
    // Тестовые блоки Google: на них можно нажимать. Настоящие ID — только в финальную сборку для стора.
    const string BannerId = "ca-app-pub-3940256099942544/6300978111";
    const string InterId = "ca-app-pub-3940256099942544/1033173712";
    const string RewardedId = "ca-app-pub-3940256099942544/5224354917";
#elif UNITY_IOS
    const string BannerId = "ca-app-pub-3940256099942544/2934735716";
    const string InterId = "ca-app-pub-3940256099942544/4411468910";
    const string RewardedId = "ca-app-pub-3940256099942544/1712485313";
#endif

    // Для теста из Алматы: показать форму согласия так, будто мы в ЕС (только в Development Build).
    public bool debugConsentAsEEA = true;
    public bool CanRequestAds { get; private set; }
    public bool PrivacyOptionsRequired { get; private set; }
    public static event Action StateChanged;

    float lastFullScreenAd = -999f;

#if UNITY_ANDROID || UNITY_IOS
    RewardedAd rewarded;
    InterstitialAd inter;
    BannerView banner;
    bool initialized;
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void WebAds_Init(string receiver);
    [DllImport("__Internal")] static extern void WebAds_ShowRewarded();
    [DllImport("__Internal")] static extern void WebAds_ShowInterstitial();
    [DllImport("__Internal")] static extern void WebAds_SetBanner(int show);
    [DllImport("__Internal")] static extern void WebAds_ShowPrivacyOptions();
    [DllImport("__Internal")] static extern int WebAds_Available();

    bool webRewardReady;
    Action webReward;   // награда за rewarded — только из OnWebReward («досмотрел»)
    Action webDone;     // что делать после закрытия полноэкранной рекламы
    bool webEarned;
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("Ads");
        DontDestroyOnLoad(go);
        go.AddComponent<Ads>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Start()
    {
#if UNITY_ANDROID || UNITY_IOS
        RequestConsent();
#elif UNITY_WEBGL && !UNITY_EDITOR
        if (WebAds_Available() == 0) return;   // страница без ads.js — рекламы нет
        WebAds_Init(gameObject.name);           // страница сама спросит согласие
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    // ---------- ответы страницы (SendMessage из ads.js)
    void OnWebState(string s)   // "согласие известно, rewarded готов, privacy options доступны"
    {
        var p = s.Split(',');
        CanRequestAds = p.Length > 0 && p[0] == "1";
        webRewardReady = p.Length > 1 && p[1] == "1";
        PrivacyOptionsRequired = p.Length > 2 && p[2] == "1";
        StateChanged?.Invoke();
    }

    // «Досмотрел»: награда засчитана, но применяется после закрытия рекламы,
    // чтобы игра не шла под оверлеем (на Android Unity сам на паузе, пока реклама на экране).
    void OnWebReward(string _)
    {
        webEarned = true;
    }

    void OnWebAdStart(string _)
    {
        AudioListener.pause = true;
    }

    void OnWebAdDone(string _)
    {
        AudioListener.pause = false;
        var r = webEarned ? webReward : null;   // закрыл раньше времени — награды нет
        webReward = null;
        webEarned = false;
        r?.Invoke();
        var d = webDone;
        webDone = null;
        d?.Invoke();
    }
#endif

    // ---------- согласие (UMP), каждый запуск до любого запроса рекламы
#if UNITY_ANDROID || UNITY_IOS
    void RequestConsent()
    {
        var request = new ConsentRequestParameters();
        // ВРЕМЕННО ВЫКЛЮЧЕНО: тест формы согласия «как будто игрок в ЕС». В редакторе Unity плагин
        // рисовал вместо неё заглушку поверх меню при каждом Play. Из Казахстана форма не требуется,
        // поэтому без этого блока её нет; чтобы снова проверить форму — раскомментировать.
        // if (Debug.isDebugBuild && debugConsentAsEEA)
        // {
        //     request.ConsentDebugSettings = new ConsentDebugSettings
        //     {
        //         DebugGeography = DebugGeography.EEA,
        //         TestDeviceHashedIds = new List<string>()   // Сюда — ID своего телефона из Logcat.
        //     };
        // }
        ConsentInformation.Update(request, updateError =>
        {
            if (updateError != null)
            {
                Debug.LogWarning("[Ads] Consent update failed: " + updateError.Message);   // Рекламы в этот запуск не будет.
                return;
            }
            ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
            {
                if (formError != null) Debug.LogWarning("[Ads] Consent form: " + formError.Message);
                TryStartAds();
            });
        });
    }

    void TryStartAds()
    {
        CanRequestAds = ConsentInformation.CanRequestAds();
        PrivacyOptionsRequired = ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
        StateChanged?.Invoke();
        if (!CanRequestAds || initialized) return;
        initialized = true;
        MobileAds.Initialize(status =>
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                LoadRewarded();
                LoadInterstitial();
                OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
            });
        });
    }
#endif

    public void ShowPrivacyOptions()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        WebAds_ShowPrivacyOptions();
#endif
#if UNITY_ANDROID || UNITY_IOS
        ConsentForm.ShowPrivacyOptionsForm(error =>
        {
            if (error != null) Debug.LogWarning("[Ads] Privacy options: " + error.Message);
            MobileAdsEventExecutor.ExecuteInUpdate(TryStartAds);
        });
#endif
    }

    public static void OpenPrivacyPolicy()
    {
        Application.OpenURL(PrivacyPolicyUrl);
    }

    // ---------- rewarded: «+1 LIFE (AD)» на экране смерти
#if UNITY_ANDROID || UNITY_IOS
    void LoadRewarded()
    {
        if (rewarded != null) { rewarded.Destroy(); rewarded = null; }
        RewardedAd.Load(RewardedId, new AdRequest(), (RewardedAd ad, LoadAdError error) =>
        {
            if (error != null) { Debug.LogWarning("[Ads] Rewarded not loaded: " + error); return; }
            rewarded = ad;
            rewarded.OnAdFullScreenContentClosed += () => MobileAdsEventExecutor.ExecuteInUpdate(LoadRewarded);
            rewarded.OnAdFullScreenContentFailed += e => MobileAdsEventExecutor.ExecuteInUpdate(LoadRewarded);
            MobileAdsEventExecutor.ExecuteInUpdate(() => StateChanged?.Invoke());
        });
    }
#endif

    public bool RewardReady
    {
        get
        {
#if UNITY_ANDROID || UNITY_IOS
            return rewarded != null && rewarded.CanShowAd();
#elif UNITY_WEBGL && !UNITY_EDITOR
            return CanRequestAds && webRewardReady;
#else
            return false;
#endif
        }
    }

    // giveReward вызывается ТОЛЬКО если игрок досмотрел рекламу до конца.
    public void ShowRewarded(Action giveReward)
    {
#if UNITY_ANDROID || UNITY_IOS
        if (!RewardReady) return;
        lastFullScreenAd = Time.realtimeSinceStartup;
        rewarded.Show(reward => MobileAdsEventExecutor.ExecuteInUpdate(giveReward));
#elif UNITY_WEBGL && !UNITY_EDITOR
        if (!RewardReady) return;
        lastFullScreenAd = Time.realtimeSinceStartup;
        webReward = giveReward;
        webEarned = false;
        webDone = () => lastFullScreenAd = Time.realtimeSinceStartup;
        WebAds_ShowRewarded();
#endif
    }

    // ---------- interstitial: только между уровнями, кулдаун 3 минуты
#if UNITY_ANDROID || UNITY_IOS
    void LoadInterstitial()
    {
        if (inter != null) { inter.Destroy(); inter = null; }
        InterstitialAd.Load(InterId, new AdRequest(), (InterstitialAd ad, LoadAdError error) =>
        {
            if (error != null) { Debug.LogWarning("[Ads] Interstitial not loaded: " + error); return; }
            inter = ad;
        });
    }
#endif

    // Естественная пауза между уровнями. then — что делать дальше (загрузить следующую сцену).
    public void BetweenLevels(Action then)
    {
#if UNITY_ANDROID || UNITY_IOS
        bool cooledDown = Time.realtimeSinceStartup - lastFullScreenAd >= InterstitialCooldown;
        if (cooledDown && inter != null && inter.CanShowAd())
        {
            lastFullScreenAd = Time.realtimeSinceStartup;
            var ad = inter;
            bool done = false;
            void Continue()
            {
                if (done) return;
                done = true;
                lastFullScreenAd = Time.realtimeSinceStartup;   // Кулдаун считаем от конца рекламы.
                LoadInterstitial();
                then?.Invoke();
            }
            ad.OnAdFullScreenContentClosed += () => MobileAdsEventExecutor.ExecuteInUpdate(Continue);
            ad.OnAdFullScreenContentFailed += e => MobileAdsEventExecutor.ExecuteInUpdate(Continue);
            ad.Show();
            return;
        }
#elif UNITY_WEBGL && !UNITY_EDITOR
        bool webCooled = Time.realtimeSinceStartup - lastFullScreenAd >= InterstitialCooldown;
        if (webCooled && CanRequestAds && webDone == null)
        {
            lastFullScreenAd = Time.realtimeSinceStartup;
            webDone = () =>
            {
                lastFullScreenAd = Time.realtimeSinceStartup;   // Кулдаун считаем от конца рекламы.
                then?.Invoke();
            };
            WebAds_ShowInterstitial();
            return;
        }
#endif
        then?.Invoke();
    }

    // ---------- banner: только в меню и на экране победы
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
#if UNITY_ANDROID || UNITY_IOS
        if (!initialized) return;
        bool menu = scene.name == GameSession.MenuScene || scene.name == GameSession.WinScene;
        if (menu)
        {
            if (banner == null)
            {
                banner = new BannerView(BannerId, AdSize.Banner, AdPosition.Bottom);
                banner.LoadAd(new AdRequest());
            }
            else banner.Show();
        }
        else if (banner != null)
        {
            banner.Destroy();   // В уровне баннера нет: он не закроет джойстик и кнопки.
            banner = null;
        }
#elif UNITY_WEBGL && !UNITY_EDITOR
        bool menuScene = scene.name == GameSession.MenuScene || scene.name == GameSession.WinScene;
        WebAds_SetBanner(menuScene ? 1 : 0);
#endif
    }
}
