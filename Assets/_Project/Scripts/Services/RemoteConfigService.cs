using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace WanderingCrafter.Services
{
    /// <summary>
    /// Remote Config abstraction.
    /// Swap backend (Firebase Remote Config, Unity Gaming Services, etc.)
    /// without touching the rest of the codebase.
    ///
    /// Values fetched at boot, cached locally for offline play.
    /// </summary>
    public class RemoteConfigService
    {
        private readonly Dictionary<string, object> _cache = new();
        private bool _isFetched;

        // ── Keys (centralize to avoid magic strings) ─────────────────────────────
        public static class Keys
        {
            public const string CraftSpeedMultiplier = "craft_speed_multiplier";
            public const string IdleOfflineCapHours  = "idle_offline_cap_hours";
            public const string EventBannerEnabled   = "event_banner_enabled";
        }

        // ── Defaults (used before fetch or on offline) ───────────────────────────
        private static readonly Dictionary<string, object> Defaults = new()
        {
            [Keys.CraftSpeedMultiplier] = 1.0f,
            [Keys.IdleOfflineCapHours]  = 8,
            [Keys.EventBannerEnabled]   = false,
        };

        public async UniTask FetchAsync(CancellationToken ct = default)
        {
            // TODO: Replace with actual SDK call
            // await FirebaseRemoteConfig.FetchAndActivateAsync();
            await UniTask.Delay(100, cancellationToken: ct); // simulate network

            // Merge fetched values into cache
            foreach (var kv in Defaults) _cache[kv.Key] = kv.Value; // placeholder

            _isFetched = true;
            Debug.Log("[RemoteConfig] Fetched (using defaults for now)");
        }

        public float  GetFloat(string key)  => _cache.TryGetValue(key, out var v) ? (float)v  : (float)Defaults.GetValueOrDefault(key, 0f);
        public int    GetInt(string key)    => _cache.TryGetValue(key, out var v) ? (int)v    : (int)Defaults.GetValueOrDefault(key, 0);
        public bool   GetBool(string key)   => _cache.TryGetValue(key, out var v) ? (bool)v   : (bool)Defaults.GetValueOrDefault(key, false);
        public string GetString(string key) => _cache.TryGetValue(key, out var v) ? (string)v : (string)Defaults.GetValueOrDefault(key, "");
    }
}
