using System;
using GoogleMobileAds.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AdsManager : MonoBehaviour
{
#if UNITY_IOS
    const string BannerId = "ca-app-pub-3940256099942544/2934735716";
    const string InterstitialId = "ca-app-pub-3940256099942544/4411468910";
    const string RewardedId = "ca-app-pub-3940256099942544/1712485313";
#else
    const string BannerId = "ca-app-pub-3940256099942544/6300978111";
    const string InterstitialId = "ca-app-pub-3940256099942544/1033173712";
    const string RewardedId = "ca-app-pub-3940256099942544/5224354917";
#endif

    const string MenuScene = "MainMenu";

    public static AdsManager Instance { get; private set; }

    bool ready;
    BannerView banner;
    InterstitialAd interstitial;
    RewardedAd rewarded;

    public bool HasRewarded => rewarded != null && rewarded.CanShowAd();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        if (Instance != null) return;
        var go = new GameObject("AdsManager");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<AdsManager>();
    }

    void Start()
    {
        MobileAds.RaiseAdEventsOnUnityMainThread = true;
        MobileAds.Initialize(status =>
        {
            ready = true;
            LoadInterstitial();
            LoadRewarded();
            UpdateBanner(SceneManager.GetActiveScene().name);
        });
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UpdateBanner(scene.name);
    }

    void UpdateBanner(string sceneName)
    {
        if (!ready) return;
        if (sceneName == MenuScene)
        {
            if (banner == null)
            {
                banner = new BannerView(BannerId, AdSize.Banner, AdPosition.Bottom);
                banner.LoadAd(new AdRequest());
            }
            banner.Show();
        }
        else if (banner != null)
        {
            banner.Hide();
        }
    }

    void LoadInterstitial()
    {
        if (interstitial != null) { interstitial.Destroy(); interstitial = null; }
        InterstitialAd.Load(InterstitialId, new AdRequest(), (ad, error) =>
        {
            if (error != null || ad == null) { Debug.Log("Interstitial failed: " + error); return; }
            interstitial = ad;
        });
    }

    void LoadRewarded()
    {
        if (rewarded != null) { rewarded.Destroy(); rewarded = null; }
        RewardedAd.Load(RewardedId, new AdRequest(), (ad, error) =>
        {
            if (error != null || ad == null) { Debug.Log("Rewarded failed: " + error); return; }
            rewarded = ad;
        });
    }

    public void ShowInterstitial(Action onClosed)
    {
        if (interstitial == null || !interstitial.CanShowAd())
        {
            onClosed?.Invoke();
            if (ready) LoadInterstitial();
            return;
        }
        InterstitialAd ad = interstitial;
        ad.OnAdFullScreenContentClosed += () => { onClosed?.Invoke(); LoadInterstitial(); };
        ad.OnAdFullScreenContentFailed += error => { onClosed?.Invoke(); LoadInterstitial(); };
        ad.Show();
    }

    public void ShowRewarded(Action<bool> onFinished)
    {
        if (!HasRewarded)
        {
            onFinished?.Invoke(false);
            if (ready) LoadRewarded();
            return;
        }
        bool earned = false;
        RewardedAd ad = rewarded;
        ad.OnAdFullScreenContentClosed += () => { onFinished?.Invoke(earned); LoadRewarded(); };
        ad.OnAdFullScreenContentFailed += error => { onFinished?.Invoke(false); LoadRewarded(); };
        ad.Show(reward => earned = true);
    }
}
