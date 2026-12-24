// Stand-in for the Luna (Unity Playworks) plugin, so the project compiles and plays without it.
// Unity leaves this out automatically when the real plugin (uk.lunalabs.luna) is in Packages/manifest.json.
// Luna's own build ignores it because it is inside an Editor folder.
#pragma warning disable 67
using System;

[AttributeUsage(AttributeTargets.Field)]
public class LunaPlaygroundFieldAttribute : Attribute
{
    public LunaPlaygroundFieldAttribute(string title, int order, string section) { }
}

namespace Luna.Unity
{
    public static class Playable
    {
        public static void InstallFullGame(string iosUrl, string androidUrl)
        {
            UnityEngine.Debug.Log("[Luna stand-in] The store would open here.");
        }
    }

    public static class LifeCycle
    {
        public static event Action OnMute, OnUnmute, OnPause, OnResume;
        public static void GameStarted() { }
        public static void GameEnded() { }
    }

    public static class Analytics
    {
        public enum EventType { TutorialStarted, TutorialComplete, EndCardShown, LevelStart, LevelWon, LevelFailed, LevelRetry, Score }
        public static void LogEvent(EventType type, int value) { }
        public static void LogEvent(string name, int value) { }
    }
}