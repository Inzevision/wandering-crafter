using UnityEngine;
using VContainer;
using VContainer.Unity;
using WanderingCrafter.Data;
using WanderingCrafter.Systems;
using WanderingCrafter.Services;

namespace WanderingCrafter.Core
{
    /// <summary>
    /// Entry point of the game. Loaded first via Bootstrap.scene.
    /// Registers all services in VContainer and persists across scenes.
    /// </summary>
    public class GameBootstrap : LifetimeScope
    {
        [SerializeField] private GameConfigSO _gameConfig;

        protected override void Configure(IContainerBuilder builder)
        {
            // --- Core Services ---
            builder.Register<SaveManager>(Lifetime.Singleton);
            builder.Register<AudioService>(Lifetime.Singleton);
            builder.Register<AnalyticsService>(Lifetime.Singleton);
            builder.Register<RemoteConfigService>(Lifetime.Singleton);

            // --- Game Systems ---
            builder.Register<InventorySystem>(Lifetime.Singleton);
            builder.Register<CraftingSystem>(Lifetime.Singleton);
            builder.Register<UpgradeSystem>(Lifetime.Singleton);
            builder.Register<TravelSystem>(Lifetime.Singleton);
            builder.Register<CompanionManager>(Lifetime.Singleton);
            builder.Register<HuntingSystem>(Lifetime.Singleton);

            // --- State Machine ---
            builder.RegisterEntryPoint<GameStateMachine>(Lifetime.Singleton);

            // --- Config ---
            builder.RegisterInstance(_gameConfig);
        }
    }
}
