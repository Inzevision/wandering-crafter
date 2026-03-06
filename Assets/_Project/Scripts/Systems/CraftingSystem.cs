using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks; // UniTask
using UnityEngine;
using WanderingCrafter.Data;

namespace WanderingCrafter.Systems
{
    /// <summary>
    /// Handles recipe validation, queue, and async craft timing via UniTask.
    /// Emits events that UI Presenters subscribe to — no direct UI coupling.
    /// </summary>
    public class CraftingSystem
    {
        private readonly InventorySystem _inventory;
        private readonly GameConfigSO    _config;

        public event Action<RecipeSO>        OnCraftStarted;
        public event Action<RecipeSO>        OnCraftCompleted;
        public event Action<RecipeSO, string> OnCraftFailed; // (recipe, reason)

        private CancellationTokenSource _craftCts;
        public  RecipeSO CurrentRecipe { get; private set; }
        public  bool     IsCrafting    => CurrentRecipe != null;

        public CraftingSystem(InventorySystem inventory, GameConfigSO config)
        {
            _inventory = inventory;
            _config    = config;
        }

        // ── Public API ───────────────────────────────────────────────────────────

        public bool CanCraft(RecipeSO recipe) => _inventory.HasAll(recipe.inputs);

        public void StartCraft(RecipeSO recipe)
        {
            if (IsCrafting)
            {
                OnCraftFailed?.Invoke(recipe, "Already crafting");
                return;
            }
            if (!CanCraft(recipe))
            {
                OnCraftFailed?.Invoke(recipe, "Missing ingredients");
                return;
            }

            _inventory.TryRemoveAll(recipe.inputs);
            CurrentRecipe = recipe;
            OnCraftStarted?.Invoke(recipe);

            _craftCts = new CancellationTokenSource();
            DoCraftAsync(recipe, _craftCts.Token).Forget();
        }

        public void CancelCraft()
        {
            if (!IsCrafting) return;
            _craftCts?.Cancel();
            // Optionally return inputs to inventory here
            CurrentRecipe = null;
        }

        public List<RecipeSO> GetAvailableRecipes()
        {
            var available = new List<RecipeSO>();
            foreach (var r in _config.allRecipes)
                if (IsUnlocked(r)) available.Add(r);
            return available;
        }

        // ── Private ──────────────────────────────────────────────────────────────

        private async UniTaskVoid DoCraftAsync(RecipeSO recipe, CancellationToken ct)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(recipe.craftTime), cancellationToken: ct);

            if (ct.IsCancellationRequested) return;

            foreach (var output in recipe.outputs)
                _inventory.TryAdd(output.item, output.amount);

            CurrentRecipe = null;
            OnCraftCompleted?.Invoke(recipe);
        }

        private bool IsUnlocked(RecipeSO recipe)
        {
            // TODO: wire into ProgressionService for unlock condition evaluation
            return recipe.unlockCondition == null;
        }
    }
}
