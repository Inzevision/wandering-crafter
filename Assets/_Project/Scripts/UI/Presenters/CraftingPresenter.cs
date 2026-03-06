using System.Collections.Generic;
using UnityEngine;
using WanderingCrafter.Data;
using WanderingCrafter.Systems;
using WanderingCrafter.Services;

namespace WanderingCrafter.UI.Presenters
{
    /// <summary>
    /// Crafting screen presenter.
    /// Injected into CraftingView by VContainer.
    ///
    /// View calls: presenter.OnRecipeSelected(recipe), presenter.OnCraftPressed()
    /// Presenter fires: OnRecipesUpdated, OnCraftStateChanged for View to render
    /// </summary>
    public class CraftingPresenter : PresenterBase
    {
        private readonly CraftingSystem   _crafting;
        private readonly InventorySystem  _inventory;
        private readonly AnalyticsService _analytics;

        public event System.Action<List<RecipeSO>> OnRecipesUpdated;
        public event System.Action<RecipeSO, bool> OnCraftStateChanged; // (recipe, canCraft)
        public event System.Action<RecipeSO>       OnCraftCompleted;

        private RecipeSO _selectedRecipe;

        public CraftingPresenter(
            CraftingSystem crafting,
            InventorySystem inventory,
            AnalyticsService analytics)
        {
            _crafting  = crafting;
            _inventory = inventory;
            _analytics = analytics;

            _crafting.OnCraftCompleted += HandleCraftCompleted;
            _inventory.OnInventoryChanged += RefreshRecipes;
        }

        // ── View → Presenter ─────────────────────────────────────────────────────

        public void OnRecipeSelected(RecipeSO recipe)
        {
            _selectedRecipe = recipe;
            OnCraftStateChanged?.Invoke(recipe, _crafting.CanCraft(recipe));
        }

        public void OnCraftPressed()
        {
            if (_selectedRecipe == null) return;
            _crafting.StartCraft(_selectedRecipe);
        }

        // ── Presenter → View ─────────────────────────────────────────────────────

        protected override void OnShow()
        {
            RefreshRecipes();
        }

        private void RefreshRecipes()
        {
            var recipes = _crafting.GetAvailableRecipes();
            OnRecipesUpdated?.Invoke(recipes);

            if (_selectedRecipe != null)
                OnCraftStateChanged?.Invoke(_selectedRecipe, _crafting.CanCraft(_selectedRecipe));
        }

        private void HandleCraftCompleted(RecipeSO recipe)
        {
            _analytics.LogCraftComplete(recipe.id, recipe.craftTime);
            OnCraftCompleted?.Invoke(recipe);
            RefreshRecipes();
        }

        public override void Dispose()
        {
            _crafting.OnCraftCompleted    -= HandleCraftCompleted;
            _inventory.OnInventoryChanged -= RefreshRecipes;
        }
    }
}
