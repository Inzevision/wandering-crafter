using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using WanderingCrafter.Core;
using WanderingCrafter.World;

namespace WanderingCrafter.Systems
{
    /// <summary>
    /// Управляет перемещением игрока между локациями.
    /// 
    /// Флоу:
    ///   1. UI вызывает TravelTo(destination)
    ///   2. TravelSystem проверяет доступность
    ///   3. Запускает таймер путешествия (UniTask)
    ///   4. По прибытии — открывает локацию, кидает событие OnArrived
    ///   5. WorldMapPresenter реагирует и показывает панель локации
    /// </summary>
    public class TravelSystem
    {
        private readonly WorldMapSO   _worldMap;
        private readonly WorldState   _worldState;
        private readonly GameStateMachine _stateMachine;

        public LocationSO CurrentLocation  { get; private set; }
        public LocationSO TargetLocation   { get; private set; }
        public bool       IsTravelling     => TargetLocation != null;
        public float      TravelProgress   { get; private set; } // 0..1

        public event Action<LocationSO>         OnDeparted;   // (откуда уехали)
        public event Action<LocationSO>         OnArrived;    // (куда приехали)
        public event Action<float>              OnProgressUpdated; // каждый кадр во время поездки
        public event Action<string>             OnTravelBlocked;   // (причина)

        private CancellationTokenSource _travelCts;

        public TravelSystem(WorldMapSO worldMap, WorldState worldState, GameStateMachine stateMachine)
        {
            _worldMap     = worldMap;
            _worldState   = worldState;
            _stateMachine = stateMachine;

            // Стартовая локация
            CurrentLocation = _worldMap.startLocation;
            _worldState.Discover(CurrentLocation);
        }

        // ── Public API ───────────────────────────────────────────────────────────

        public bool CanTravelTo(LocationSO destination)
        {
            if (IsTravelling)                               return false;
            if (destination == CurrentLocation)             return false;
            if (!IsReachable(destination))                  return false;
            return true;
        }

        public void TravelTo(LocationSO destination)
        {
            if (!CanTravelTo(destination))
            {
                var reason = IsTravelling ? "Уже в пути" :
                             destination == CurrentLocation ? "Уже здесь" : "Недоступно";
                OnTravelBlocked?.Invoke(reason);
                return;
            }

            _travelCts = new CancellationTokenSource();
            DoTravelAsync(destination, _travelCts.Token).Forget();
        }

        public void CancelTravel()
        {
            if (!IsTravelling) return;
            _travelCts?.Cancel();
            TargetLocation  = null;
            TravelProgress  = 0f;
        }

        // ── Private ──────────────────────────────────────────────────────────────

        private async UniTaskVoid DoTravelAsync(LocationSO destination, CancellationToken ct)
        {
            TargetLocation = destination;
            TravelProgress = 0f;

            _stateMachine.TransitionTo(GameState.Travelling);
            OnDeparted?.Invoke(CurrentLocation);

            var duration = destination.travelTimeSeconds;
            var elapsed  = 0f;

            while (elapsed < duration)
            {
                if (ct.IsCancellationRequested) return;

                elapsed       += Time.deltaTime;
                TravelProgress = Mathf.Clamp01(elapsed / duration);
                OnProgressUpdated?.Invoke(TravelProgress);

                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }

            // Прибыли
            CurrentLocation = destination;
            TargetLocation  = null;
            TravelProgress  = 1f;

            // Открываем локацию если первый визит
            _worldState.Discover(destination);

            // Открываем соседей если они доступны по уровню
            foreach (var neighbour in _worldMap.GetConnections(destination))
                TryRevealNeighbour(neighbour);

            _stateMachine.TransitionTo(GameState.MainHub);
            OnArrived?.Invoke(CurrentLocation);
        }

        /// <summary>
        /// Локация достижима если она напрямую соединена с текущей
        /// и выполнены условия разблокировки
        /// </summary>
        private bool IsReachable(LocationSO destination)
        {
            if (!CurrentLocation.connections.Contains(destination)) return false;
            // TODO: проверка requiredPlayerLevel и requiredVisits через ProgressionService
            return true;
        }

        /// <summary>
        /// Показываем соседнюю локацию на карте (туман войны)
        /// но не открываем её полностью до посещения
        /// </summary>
        private void TryRevealNeighbour(LocationSO neighbour)
        {
            // Пока просто открываем — позже добавим "видно но не исследовано"
            if (!_worldState.IsDiscovered(neighbour))
                _worldState.Discover(neighbour);
        }
    }
}
