using System;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_ANDROID || UNITY_IOS
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
#endif

// Неделя 14–15: реклама AdMob по правилам курса.
// Rewarded: игрок сам жмёт «+1 LIFE (AD)» на экране смерти, награда — только в колбэке Show(reward).
// Interstitial: только между уровнями и не чаще раза в 3 минуты после ЛЮБОЙ полноэкранной рекламы.
// Banner: только в меню и на экране победы, в уровне его нет.
// Перед первым запросом рекламы — согласие через Google UMP (для EEA, UK, Швейцарии).
// В WebGL и в редакторе без Android/iOS реклама просто выключена (код ниже не компилируется).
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
#endif
    }

    // ---------- согласие (UMP), каждый запуск до любого запроса рекламы
#if UNITY_ANDROID || UNITY_IOS
    void RequestConsent()
    {
        var request = new ConsentRequestParameters();
        if (Debug.isDebugBuild && debugConsentAsEEA)
        {
            request.ConsentDebugSettings = new ConsentDebugSettings
            {
                DebugGeography = DebugGeography.EEA,
                TestDeviceHashedIds = new List<string>()   // Сюда — ID своего телефона из Logcat.
            };
        }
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
#endif
    }
}
