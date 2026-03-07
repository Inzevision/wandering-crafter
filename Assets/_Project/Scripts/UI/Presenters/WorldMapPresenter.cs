using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using WanderingCrafter.Systems;
using WanderingCrafter.World;

namespace WanderingCrafter.UI.Presenters
{
    public class WorldMapPresenter : PresenterBase
    {
        private readonly TravelSystem _travel;
        private readonly WorldState _worldState;
        private readonly WorldMapSO _worldMap;

        // ── Events ───────────────────────────────────────────────────────────────
        public event System.Action<List<LocationNodeViewModel>> OnMapUpdated;
        public event System.Action<LocationSO, LocationSO> OnTravelStarted;
        public event System.Action<float> OnTravelProgress;
        public event System.Action<LocationSO> OnArrived;
        public event System.Action<LocationPanelViewModel> OnLocationPanelOpen;
        public event System.Action OnLocationPanelClose;
        public event System.Action<string> OnRandomEvent;

        // ── Random events ─────────────────────────────────────────────────────────
        private static readonly string[] TravelEvents =
        {
            "⚔️  Разбойники на дороге!",
            "🧙  Странник предлагает сделку",
            "🌧️  Начинается дождь…",
            "🦅  Орёл несёт свиток",
            "🐗  Кабан перебежал дорогу",
            "💨  Попутный ветер!",
            "🌟  Падающая звезда",
            "🍄  Запах грибов у дороги",
            "👻  Странный шорох в кустах…",
            "🗺️  Находка: старая карта",
        };
        private const float EventChance = 0.45f;

        // ── Constructor ───────────────────────────────────────────────────────────
        public WorldMapPresenter(TravelSystem travel, WorldState worldState, WorldMapSO worldMap)
        {
            _travel = travel;
            _worldState = worldState;
            _worldMap = worldMap;

            _travel.OnDeparted += HandleDeparted;
            _travel.OnArrived += HandleArrived;
            _travel.OnProgressUpdated += HandleProgress;
            _worldState.OnLocationDiscovered += _ => RefreshMap();
        }

        // ── View → Presenter ──────────────────────────────────────────────────────
        public void OnLocationNodeTapped(LocationSO location)
        {
            if (_travel.IsTravelling) return;

            if (location == _travel.CurrentLocation)
            {
                OpenLocationPanel(location);
                return;
            }

            if (_travel.CanTravelTo(location))
                _travel.TravelTo(location);
        }

        public void OnLocationPanelClosePressed() => OnLocationPanelClose?.Invoke();

        // ── Presenter → View ──────────────────────────────────────────────────────
        protected override void OnShow()
        {
            RefreshMap();
            if (!_travel.IsTravelling && _travel.CurrentLocation != null)
                OpenLocationPanel(_travel.CurrentLocation);
        }

        private void RefreshMap()
        {
            var nodes = new List<LocationNodeViewModel>();
            foreach (var loc in _worldMap.allLocations)
            {
                nodes.Add(new LocationNodeViewModel
                {
                    Location = loc,
                    IsDiscovered = _worldState.IsDiscovered(loc),
                    IsCurrent = loc == _travel.CurrentLocation,
                    IsReachable = _travel.CanTravelTo(loc),
                });
            }
            OnMapUpdated?.Invoke(nodes);
        }

        private void OpenLocationPanel(LocationSO location)
        {
            var vm = new LocationPanelViewModel
            {
                Location = location,
                CanGather = false,
                GatherCharges = 0,
                CooldownSecs = 0f,
            };
            OnLocationPanelOpen?.Invoke(vm);
        }

        // ── Travel handlers ───────────────────────────────────────────────────────
        private void HandleDeparted(LocationSO from)
        {
            var to = _travel.TargetLocation;
            OnTravelStarted?.Invoke(from, to);
            OnLocationPanelClose?.Invoke();
            RefreshMap();

            if (to != null && Random.value < EventChance)
                FireEventAsync(to.travelTimeSeconds).Forget();
        }

        private async UniTaskVoid FireEventAsync(float duration)
        {
            var delay = duration * (0.4f + Random.value * 0.3f);
            await UniTask.Delay(System.TimeSpan.FromSeconds(delay));
            if (!_travel.IsTravelling) return;
            OnRandomEvent?.Invoke(TravelEvents[Random.Range(0, TravelEvents.Length)]);
        }

        private void HandleArrived(LocationSO location)
        {
            RefreshMap();
            OnArrived?.Invoke(location);
            OpenLocationPanel(location);
        }

        private void HandleProgress(float progress) => OnTravelProgress?.Invoke(progress);

        // ── Cleanup ───────────────────────────────────────────────────────────────
        public override void Dispose()
        {
            _travel.OnDeparted -= HandleDeparted;
            _travel.OnArrived -= HandleArrived;
            _travel.OnProgressUpdated -= HandleProgress;
        }
    }

    // ── View Models ───────────────────────────────────────────────────────────────

    public class LocationNodeViewModel
    {
        public LocationSO Location;
        public bool IsDiscovered;
        public bool IsCurrent;
        public bool IsReachable;
    }

    public class LocationPanelViewModel
    {
        public LocationSO Location;
        public bool CanGather;
        public int GatherCharges;
        public float CooldownSecs;
    }
}