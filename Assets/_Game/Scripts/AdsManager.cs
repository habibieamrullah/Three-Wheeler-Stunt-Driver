#if UNITY_ANDROID || UNITY_IOS
#define ADS
#endif
using System;
using UnityEngine;
#if ADS
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif

namespace MadBajaj
{
    /// <summary>
    /// AdMob: banner (menus only), interstitial (between levels) and rewarded.
    /// Release builds use the real ad units. The editor and Development Builds use Google's
    /// test units, because clicking your own live ads can get an AdMob account suspended.
    /// </summary>
    public class AdsManager : MonoBehaviour
    {
        // Android app id (ca-app-pub-5796843895531667~7332994417) lives in
        // Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset
        const string LiveBanner = "ca-app-pub-5796843895531667/8472582347";
        const string LiveInterstitial = "ca-app-pub-5796843895531667/1824422679";
        const string LiveRewarded = "ca-app-pub-5796843895531667/7807377096";

        const string TestBanner = "ca-app-pub-3940256099942544/6300978111";
        const string TestInterstitial = "ca-app-pub-3940256099942544/1033173712";
        const string TestRewarded = "ca-app-pub-3940256099942544/5224354917";

        /// <summary>Finished or failed runs between two interstitials, and the minimum gap in seconds.</summary>
        const int RunsPerInterstitial = 2;
        const float InterstitialGap = 75f;

        /// <summary>Set by automated tests.</summary>
        public static bool Disabled;

        static AdsManager instance;
        static int runs;
        static float lastInterstitial;

#if ADS
        // The ad units above are Android units, so other platforms always fall back to test units.
        static bool UseTest => Debug.isDebugBuild || Application.platform != RuntimePlatform.Android;
        static string BannerId => UseTest ? TestBanner : LiveBanner;
        static string InterstitialId => UseTest ? TestInterstitial : LiveInterstitial;
        static string RewardedId => UseTest ? TestRewarded : LiveRewarded;

        BannerView banner;
        InterstitialAd interstitial;
        RewardedAd rewarded;
        bool ready, wantBanner;
        int interstitialFails, rewardedFails;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance || Disabled || Application.isBatchMode) return;
            var go = new GameObject("Ads");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AdsManager>();
        }

        public static bool RewardedReady
        {
            get
            {
#if ADS
                return instance && instance.rewarded != null && instance.rewarded.CanShowAd();
#else
                return false;
#endif
            }
        }

        /// <summary>True when the consent form must stay reachable from Settings (EEA/UK).</summary>
        public static bool PrivacyOptionsRequired
        {
            get
            {
#if ADS
                return instance && ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
#else
                return false;
#endif
            }
        }

        public static void ShowPrivacyOptions()
        {
#if ADS
            ConsentForm.ShowPrivacyOptionsForm(e => { if (e != null) Debug.LogWarning("[Ads] " + e.Message); });
#endif
        }

        public static void ShowBanner(bool show)
        {
#if ADS
            if (!instance) { pendingBanner = show; return; }
            instance.wantBanner = show;
            instance.ApplyBanner();
#endif
        }

        /// <summary>Call at a natural break. Runs <paramref name="then"/> after the ad, or at once when none is due.</summary>
        public static void Break(Action then)
        {
            runs++;
#if ADS
            if (instance && instance.interstitial != null && instance.interstitial.CanShowAd()
                && runs >= RunsPerInterstitial && Time.realtimeSinceStartup - lastInterstitial > InterstitialGap)
            {
                runs = 0;
                lastInterstitial = Time.realtimeSinceStartup;
                instance.ShowInterstitial(then);
                return;
            }
#endif
            then?.Invoke();
        }

        /// <summary>Shows a rewarded ad; the callback gets true only when the reward was earned.</summary>
        public static void ShowRewarded(Action<bool> done)
        {
#if ADS
            if (RewardedReady) { instance.ShowRewardedInternal(done); return; }
#endif
            done?.Invoke(false);
        }

#if ADS
        static bool pendingBanner;

        void Start()
        {
            wantBanner = pendingBanner;
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            // Ask for consent first (needed in the EEA/UK); elsewhere this returns immediately.
            ConsentInformation.Update(new ConsentRequestParameters(), error =>
            {
                if (error != null) { Debug.LogWarning("[Ads] Consent: " + error.Message); InitIfAllowed(); return; }
                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    if (formError != null) Debug.LogWarning("[Ads] Consent form: " + formError.Message);
                    InitIfAllowed();
                });
            });
            InitIfAllowed(); // consent from an earlier session
        }

        bool initStarted;
        void InitIfAllowed()
        {
            if (initStarted || !ConsentInformation.CanRequestAds()) return;
            initStarted = true;
            MobileAds.Initialize(_ =>
            {
                ready = true;
                LoadInterstitial();
                LoadRewarded();
                ApplyBanner();
            });
        }

        void ApplyBanner()
        {
            if (!ready) return;
            if (wantBanner && banner == null)
            {
                banner = new BannerView(BannerId, AdSize.Banner, AdPosition.Bottom);
                banner.OnBannerAdLoadFailed += e => Debug.LogWarning("[Ads] Banner: " + e.GetMessage());
                // An ad that finishes loading after the player left the menu must stay hidden.
                banner.OnBannerAdLoaded += () => { if (!wantBanner) banner.Hide(); };
                banner.LoadAd(new AdRequest());
            }
            else if (banner != null) { if (wantBanner) banner.Show(); else banner.Hide(); }
        }

        static float Backoff(int fails) => Mathf.Min(120f, Mathf.Pow(2f, Mathf.Min(fails, 6) + 2));

        void LoadInterstitial()
        {
            interstitial?.Destroy();
            interstitial = null;
            InterstitialAd.Load(InterstitialId, new AdRequest(), (ad, err) =>
            {
                if (err != null || ad == null) { Invoke(nameof(LoadInterstitial), Backoff(interstitialFails++)); return; }
                interstitialFails = 0;
                interstitial = ad;
            });
        }

        void ShowInterstitial(Action then)
        {
            bool finished = false;
            void Finish()
            {
                if (finished) return;
                finished = true;
                AudioListener.pause = false;
                LoadInterstitial();
                then?.Invoke();
            }
            interstitial.OnAdFullScreenContentClosed += Finish;
            interstitial.OnAdFullScreenContentFailed += _ => Finish();
            AudioListener.pause = true;
            interstitial.Show();
        }

        void LoadRewarded()
        {
            rewarded?.Destroy();
            rewarded = null;
            RewardedAd.Load(RewardedId, new AdRequest(), (ad, err) =>
            {
                if (err != null || ad == null) { Invoke(nameof(LoadRewarded), Backoff(rewardedFails++)); return; }
                rewardedFails = 0;
                rewarded = ad;
            });
        }

        void ShowRewardedInternal(Action<bool> done)
        {
            bool earned = false, finished = false;
            void Finish()
            {
                if (finished) return;
                finished = true;
                AudioListener.pause = false;
                lastInterstitial = Time.realtimeSinceStartup; // no interstitial right after a rewarded ad
                LoadRewarded();
                done?.Invoke(earned);
            }
            rewarded.OnAdFullScreenContentClosed += Finish;
            rewarded.OnAdFullScreenContentFailed += _ => Finish();
            AudioListener.pause = true;
            rewarded.Show(_ => earned = true);
        }
#endif
    }
}
