using System.Collections.Generic;
using WanderingCrafter.Systems;
using WanderingCrafter.World;

namespace WanderingCrafter.UI.Presenters
{
    /// <summary>
    /// Presenter экрана карты мира.
    ///
    /// View показывает:
    ///   - узлы локаций (открытые / закрытые / текущая)
    ///   - линии связей между ними
    ///   - иконку кареты с анимацией движения
    ///   - прогресс-бар путешествия
    ///   - панель локации при прибытии
    /// </summary>
    public class WorldMapPresenter : PresenterBase
    {
        private readonly TravelSystem _travel;
        private readonly WorldState   _worldState;
        private readonly WorldMapSO   _worldMap;

        // ── События для View ─────────────────────────────────────────────────────

        public event System.Action<List<LocationNodeViewModel>> OnMapUpdated;
        public event System.Action<LocationSO, LocationSO>      OnTravelStarted;   // (from, to)
        public event System.Action<float>                        OnTravelProgress;  // 0..1
        public event System.Action<LocationSO>                   OnArrived;
        public event System.Action<LocationPanelViewModel>       OnLocationPanelOpen;
        public event System.Action                               OnLocationPanelClose;

        public WorldMapPresenter(TravelSystem travel, WorldState worldState, WorldMapSO worldMap)
        {
            _travel     = travel;
            _worldState = worldState;
            _worldMap   = worldMap;

            _travel.OnDeparted         += HandleDeparted;
            _travel.OnArrived          += HandleArrived;
            _travel.OnProgressUpdated  += HandleProgress;
            _worldState.OnLocationDiscovered += _ => RefreshMap();
        }

        // ── View → Presenter ─────────────────────────────────────────────────────

        public void OnLocationNodeTapped(LocationSO location)
        {
            if (_travel.IsTravelling) return;

            if (location == _travel.CurrentLocation)
            {
                // Тап на текущую локацию — открываем панель действий
                OpenLocationPanel(location);
                return;
            }

            if (_travel.CanTravelTo(location))
                _travel.TravelTo(location);
        }

        public void OnLocationPanelClosePressed()
        {
            OnLocationPanelClose?.Invoke();
        }

        // ── Presenter → View ─────────────────────────────────────────────────────

        protected override void OnShow()
        {
            RefreshMap();

            // Если уже стоим на локации — сразу показываем панель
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
                    Location    = loc,
                    IsDiscovered = _worldState.IsDiscovered(loc),
                    IsCurrent   = loc == _travel.CurrentLocation,
                    IsReachable = _travel.CanTravelTo(loc),
                });
            }
            OnMapUpdated?.Invoke(nodes);
        }

        private void OpenLocationPanel(LocationSO location)
        {
            var vm = new LocationPanelViewModel
            {
                Location      = location,
                CanGather     = false, // TODO: _gatherSystem.CanGather(location)
                GatherCharges = 0,     // TODO
                CooldownSecs  = 0f,    // TODO
            };
            OnLocationPanelOpen?.Invoke(vm);
        }

        private void HandleDeparted(LocationSO from)
        {
            var to = _travel.TargetLocation;
            OnTravelStarted?.Invoke(from, to);
            OnLocationPanelClose?.Invoke();
            RefreshMap();
        }

        private void HandleArrived(LocationSO location)
        {
            RefreshMap();
            OnArrived?.Invoke(location);
            OpenLocationPanel(location);
        }

        private void HandleProgress(float progress) => OnTravelProgress?.Invoke(progress);

        public override void Dispose()
        {
            _travel.OnDeparted         -= HandleDeparted;
            _travel.OnArrived          -= HandleArrived;
            _travel.OnProgressUpdated  -= HandleProgress;
        }
    }

    // ── View Models (данные которые View просто отображает) ───────────────────────

    public class LocationNodeViewModel
    {
        public LocationSO Location;
        public bool       IsDiscovered;
        public bool       IsCurrent;
        public bool       IsReachable;
    }

    public class LocationPanelViewModel
    {
        public LocationSO Location;
        public bool       CanGather;
        public int        GatherCharges;
        public float      CooldownSecs;
    }
}
