using System;
using UnityEngine;

namespace WanderingCrafter.UI
{
    /// <summary>
    /// Base class for all UI Presenters (MVP pattern).
    ///
    /// - Presenter owns the logic, View owns only the visuals.
    /// - Presenter is injected via VContainer into MonoBehaviour views
    ///   via [Inject] attribute on Awake.
    /// - Use UniTask for async ops (animations, loading).
    ///
    /// Lifecycle:
    ///   Show() → OnShow() → [user interaction] → Hide() → OnHide()
    /// </summary>
    public abstract class PresenterBase : IDisposable
    {
        public bool IsVisible { get; private set; }

        public void Show()
        {
            if (IsVisible) return;
            IsVisible = true;
            OnShow();
        }

        public void Hide()
        {
            if (!IsVisible) return;
            IsVisible = false;
            OnHide();
        }

        protected virtual void OnShow() { }
        protected virtual void OnHide() { }
        public virtual void Dispose()   { }
    }

    /// <summary>
    /// Base MonoBehaviour for all UI Views.
    /// Binds to its Presenter via VContainer injection.
    ///
    /// Example:
    ///   public class CraftingView : ViewBase<CraftingPresenter> { ... }
    /// </summary>
    public abstract class ViewBase<TPresenter> : MonoBehaviour
        where TPresenter : PresenterBase
    {
        protected TPresenter Presenter { get; private set; }

        [VContainer.Inject]
        public void Construct(TPresenter presenter)
        {
            Presenter = presenter;
            OnPresenterInjected();
        }

        protected virtual void OnPresenterInjected() { }

        protected virtual void OnDestroy() => Presenter?.Dispose();
    }
}
