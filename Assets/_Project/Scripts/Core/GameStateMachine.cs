using System;
using System.Collections.Generic;
using UnityEngine;
using VContainer.Unity;

namespace WanderingCrafter.Core
{
    public enum GameState
    {
        Loading,
        MainHub,
        Travelling,
        Hunting,
        Crafting,
        Paused
    }

    /// <summary>
    /// Central state machine for top-level game flow.
    /// Injected as IStartable via VContainer — auto-starts on boot.
    /// </summary>
    public class GameStateMachine : IStartable, IDisposable
    {
        public GameState Current { get; private set; } = GameState.Loading;
        public event Action<GameState, GameState> OnStateChanged; // (from, to)

        private readonly Dictionary<GameState, IGameStateHandler> _handlers = new();

        // Inject state handlers via VContainer
        public GameStateMachine(
            LoadingStateHandler loading,
            MainHubStateHandler mainHub,
            TravellingStateHandler travelling,
            HuntingStateHandler hunting)
        {
            _handlers[GameState.Loading]    = loading;
            _handlers[GameState.MainHub]    = mainHub;
            _handlers[GameState.Travelling] = travelling;
            _handlers[GameState.Hunting]    = hunting;
        }

        public void Start() => TransitionTo(GameState.Loading);

        public void TransitionTo(GameState next)
        {
            if (Current == next) return;

            _handlers.GetValueOrDefault(Current)?.OnExit();

            var prev = Current;
            Current = next;

            _handlers.GetValueOrDefault(Current)?.OnEnter();
            OnStateChanged?.Invoke(prev, Current);

            Debug.Log($"[GameState] {prev} → {Current}");
        }

        public void Dispose()
        {
            _handlers.GetValueOrDefault(Current)?.OnExit();
        }
    }

    public interface IGameStateHandler
    {
        void OnEnter();
        void OnExit();
    }
}
