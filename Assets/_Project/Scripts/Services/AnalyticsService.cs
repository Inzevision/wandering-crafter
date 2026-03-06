using System.Collections.Generic;
using UnityEngine;

namespace WanderingCrafter.Services
{
    /// <summary>
    /// Analytics abstraction layer.
    /// Swap the backend (Firebase, Unity Analytics, Amplitude) by changing the implementation,
    /// never the call sites.
    ///
    /// Usage: _analytics.LogEvent("craft_complete", new() { ["recipe"] = "IronAxe", ["time"] = 3.2f });
    /// </summary>
    public class AnalyticsService
    {
        private IAnalyticsBackend _backend;

        public AnalyticsService()
        {
            // Default: log to console in Editor, swap to real backend in builds
#if UNITY_EDITOR
            _backend = new ConsoleAnalyticsBackend();
#else
            _backend = new FirebaseAnalyticsBackend(); // implement as needed
#endif
        }

        public void LogEvent(string eventName, Dictionary<string, object> parameters = null)
        {
            _backend.LogEvent(eventName, parameters ?? new());
        }

        // ── Typed helpers (avoids magic strings at call sites) ───────────────────

        public void LogCraftComplete(string recipeId, float craftTime)
            => LogEvent("craft_complete", new() { ["recipe_id"] = recipeId, ["craft_time"] = craftTime });

        public void LogTerritoryUnlocked(string territoryId)
            => LogEvent("territory_unlocked", new() { ["territory_id"] = territoryId });

        public void LogSessionStart()
            => LogEvent("session_start");

        public void LogSessionEnd(float sessionSeconds)
            => LogEvent("session_end", new() { ["duration_s"] = sessionSeconds });
    }

    // ── Backends ─────────────────────────────────────────────────────────────────

    public interface IAnalyticsBackend
    {
        void LogEvent(string name, Dictionary<string, object> parameters);
    }

    public class ConsoleAnalyticsBackend : IAnalyticsBackend
    {
        public void LogEvent(string name, Dictionary<string, object> parameters)
        {
            var sb = new System.Text.StringBuilder($"[Analytics] {name}");
            foreach (var kv in parameters) sb.Append($" | {kv.Key}={kv.Value}");
            Debug.Log(sb.ToString());
        }
    }

    public class FirebaseAnalyticsBackend : IAnalyticsBackend
    {
        public void LogEvent(string name, Dictionary<string, object> parameters)
        {
            // Firebase.Analytics.FirebaseAnalytics.LogEvent(name, ConvertParams(parameters));
            Debug.Log($"[Firebase] {name} (implement Firebase SDK call)");
        }
    }
}
