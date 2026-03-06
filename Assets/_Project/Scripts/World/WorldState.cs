using System;
using System.Collections.Generic;
using WanderingCrafter.Core;
using UnityEngine;

namespace WanderingCrafter.World
{
    /// <summary>
    /// Рантайм-состояние мира.
    /// Хранит какие локации открыты, сколько осталось зарядов сбора,
    /// когда последний раз собирали ресурсы.
    /// Сериализуется в WorldSaveData.
    /// </summary>
    public class WorldState
    {
        // locationId → открыта ли
        private readonly Dictionary<string, bool> _discovered = new();

        // locationId → сколько зарядов осталось
        private readonly Dictionary<string, int> _gatherCharges = new();

        // locationId → Unix timestamp последнего сбора
        private readonly Dictionary<string, long> _lastGatherTime = new();

        public event Action<LocationSO> OnLocationDiscovered;

        // ── Открытие локаций ─────────────────────────────────────────────────────

        public bool IsDiscovered(LocationSO location) =>
            _discovered.GetValueOrDefault(location.id, location.isStartLocation);

        public void Discover(LocationSO location)
        {
            if (IsDiscovered(location)) return;
            _discovered[location.id] = true;
            OnLocationDiscovered?.Invoke(location);
            Debug.Log($"[WorldState] Discovered: {location.displayName}");
        }

        // ── Сбор ресурсов ────────────────────────────────────────────────────────

        public int GetGatherCharges(LocationSO location)
        {
            if (!_gatherCharges.ContainsKey(location.id))
                return location.gatherCharges;
            return _gatherCharges[location.id];
        }

        public bool CanGather(LocationSO location)
        {
            var charges = GetGatherCharges(location);
            if (charges > 0) return true;

            // проверяем восстановление по времени
            if (_lastGatherTime.TryGetValue(location.id, out var lastTime))
            {
                var elapsed = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - lastTime;
                if (elapsed >= location.gatherCooldownSeconds)
                {
                    // восстанавливаем заряды
                    _gatherCharges[location.id] = location.gatherCharges;
                    return true;
                }
            }
            return false;
        }

        public void UseGatherCharge(LocationSO location)
        {
            var charges = GetGatherCharges(location);
            _gatherCharges[location.id] = Mathf.Max(0, charges - 1);
            _lastGatherTime[location.id] = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        public float GetGatherCooldownRemaining(LocationSO location)
        {
            if (GetGatherCharges(location) > 0) return 0f;
            if (!_lastGatherTime.TryGetValue(location.id, out var lastTime)) return 0f;
            var elapsed = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - lastTime;
            return Mathf.Max(0f, location.gatherCooldownSeconds - elapsed);
        }

        // ── Сериализация ─────────────────────────────────────────────────────────

        public void LoadFrom(WorldSaveData data)
        {
            _discovered.Clear();
            _gatherCharges.Clear();
            _lastGatherTime.Clear();

            if (data == null) return;

            foreach (var e in data.discoveredLocations)
                _discovered[e] = true;

            foreach (var e in data.gatherCharges)
                _gatherCharges[e.locationId] = e.charges;

            foreach (var e in data.lastGatherTimes)
                _lastGatherTime[e.locationId] = e.timestamp;
        }

        public void WriteTo(WorldSaveData data)
        {
            data.discoveredLocations = new List<string>(_discovered.Keys);

            data.gatherCharges = new List<GatherChargeSave>();
            foreach (var kv in _gatherCharges)
                data.gatherCharges.Add(new GatherChargeSave { locationId = kv.Key, charges = kv.Value });

            data.lastGatherTimes = new List<GatherTimeSave>();
            foreach (var kv in _lastGatherTime)
                data.lastGatherTimes.Add(new GatherTimeSave { locationId = kv.Key, timestamp = kv.Value });
        }
    }
}
