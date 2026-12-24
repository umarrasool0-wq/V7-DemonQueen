using UnityEngine;

namespace CrowdCannon
{
    /// <summary>
    /// The only place that talks to Luna. Luna turns InstallFullGame into each ad network's own store
    /// call (MRAID open for AppLovin / Unity / ironSource, ExitApi for Google, openAppStore for TikTok,
    /// install for Mintegral). The store links are passed with every call; CrowdGame sets them from its
    /// "App Store link" and "Google Play link" fields, which can also be changed per creative in Luna Playground.
    /// </summary>
    public static class StoreLink
    {
        public const string DefaultIosUrl = "https://apps.apple.com/pk/app/mob-control/id1562817072";
        public const string DefaultAndroidUrl = "https://play.google.com/store/apps/details?id=com.vincentb.MobControl";

        public static string IosUrl = DefaultIosUrl;
        public static string AndroidUrl = DefaultAndroidUrl;

        public static int InstallCalls { get; private set; }
        public static bool GameStartedSent { get; private set; }
        public static bool GameEndedSent { get; private set; }

        public static void SetLinks(string ios, string android)
        {
            IosUrl = string.IsNullOrEmpty(ios) ? DefaultIosUrl : ios.Trim();
            AndroidUrl = string.IsNullOrEmpty(android) ? DefaultAndroidUrl : android.Trim();
        }

        public static void Install()
        {
            InstallCalls++;
            Debug.Log("[CrowdCannon] InstallFullGame " + IosUrl + " | " + AndroidUrl);
            Luna.Unity.Playable.InstallFullGame(IosUrl, AndroidUrl);
        }

        /// <summary>Tells Luna the player has started playing (the first touch that fires the cannon). Sent once.</summary>
        public static void GameStarted()
        {
            if (GameStartedSent) return;
            GameStartedSent = true;
            Debug.Log("[CrowdCannon] GameStarted");
            Luna.Unity.LifeCycle.GameStarted();
        }

        // Luna analytics. Rounds are numbered from 1.
        public static void LevelStart(int round) { LogEvent(Luna.Unity.Analytics.EventType.LevelStart, round); }
        public static void LevelWon(int round) { LogEvent(Luna.Unity.Analytics.EventType.LevelWon, round); }
        public static void LevelFailed(int round) { LogEvent(Luna.Unity.Analytics.EventType.LevelFailed, round); }
        public static void LevelRetry(int round) { LogEvent(Luna.Unity.Analytics.EventType.LevelRetry, round); }

        static void LogEvent(Luna.Unity.Analytics.EventType type, int value)
        {
            Debug.Log("[CrowdCannon] Luna event " + type + " " + value);
            Luna.Unity.Analytics.LogEvent(type, value);
        }

        /// <summary>Tells the network the ad's gameplay is over, as the end card shows. Sent once.</summary>
        public static void GameEnded()
        {
            if (GameEndedSent) return;
            GameEndedSent = true;
            LogEvent(Luna.Unity.Analytics.EventType.EndCardShown, 1);
            Debug.Log("[CrowdCannon] GameEnded");
            Luna.Unity.LifeCycle.GameEnded();
        }

        static bool hooked;

        /// <summary>
        /// Follows the ad network's mute, pause and resume (sent through Luna; never in the Editor).
        /// </summary>
        public static void HookNetworkEvents()
        {
            if (hooked) return;
            hooked = true;
            Luna.Unity.LifeCycle.OnMute += () => { networkMuted = true; ApplyNetworkAudio(); };
            Luna.Unity.LifeCycle.OnUnmute += () => { networkMuted = false; ApplyNetworkAudio(); };
            Luna.Unity.LifeCycle.OnPause += () => { networkPaused = true; ApplyNetworkAudio(); Time.timeScale = 0f; };
            Luna.Unity.LifeCycle.OnResume += () => { networkPaused = false; ApplyNetworkAudio(); Time.timeScale = 1f; };
        }

        static bool networkMuted, networkPaused;

        /// <summary>Silent while the network has the ad muted or paused (Luna has no AudioListener.pause).</summary>
        static void ApplyNetworkAudio()
        {
            AudioListener.volume = networkMuted || networkPaused ? 0f : 1f;
        }

        /// <summary>Lets the editor self-test run the flow more than once.</summary>
        public static void ResetForTests()
        {
            InstallCalls = 0;
            GameStartedSent = false;
            GameEndedSent = false;
        }
    }
}
