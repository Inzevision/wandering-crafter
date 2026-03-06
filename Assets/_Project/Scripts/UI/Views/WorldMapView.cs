using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using WanderingCrafter.UI.Presenters;
using WanderingCrafter.World;

namespace WanderingCrafter.UI.Views
{
    /// <summary>
    /// MonoBehaviour карты мира.
    /// Только визуал и биндинг — никакой логики.
    ///
    /// Настройка в Inspector:
    ///   - nodeParent: RectTransform куда спавнятся узлы
    ///   - connectionParent: RectTransform для линий связей
    ///   - cartIcon: иконка кареты
    ///   - travelProgressBar: слайдер прогресса поездки
    ///   - locationPanel: панель действий текущей локации
    ///   - nodePrefab: префаб узла карты
    /// </summary>
    public class WorldMapView : ViewBase<WorldMapPresenter>
    {
        [Header("Map")]
        [SerializeField] private RectTransform _nodeParent;
        [SerializeField] private RectTransform _connectionParent;
        [SerializeField] private GameObject    _nodePrefab;       // LocationNodeView

        [Header("Cart")]
        [SerializeField] private RectTransform _cartIcon;
        [SerializeField] private Slider        _travelProgressBar;
        [SerializeField] private GameObject    _travelUI;         // прогресс-бар контейнер

        [Header("Location Panel")]
        [SerializeField] private GameObject    _locationPanel;
        [SerializeField] private TMPro.TextMeshProUGUI _locationNameText;
        [SerializeField] private TMPro.TextMeshProUGUI _locationDescText;
        [SerializeField] private Image         _locationBg;
        [SerializeField] private Button        _closePanelButton;

        // кеш узлов locationId → объект на сцене
        private readonly Dictionary<string, LocationNodeView> _nodeViews = new();

        protected override void OnPresenterInjected()
        {
            Presenter.OnMapUpdated          += HandleMapUpdated;
            Presenter.OnTravelStarted       += HandleTravelStarted;
            Presenter.OnTravelProgress      += HandleTravelProgress;
            Presenter.OnArrived             += HandleArrived;
            Presenter.OnLocationPanelOpen   += HandlePanelOpen;
            Presenter.OnLocationPanelClose  += HandlePanelClose;

            _closePanelButton.onClick.AddListener(Presenter.OnLocationPanelClosePressed);

            _travelUI.SetActive(false);
            _locationPanel.SetActive(false);

            Presenter.Show();
        }

        // ── Map ──────────────────────────────────────────────────────────────────

        private void HandleMapUpdated(List<LocationNodeViewModel> nodes)
        {
            // Создаём или обновляем узлы
            foreach (var vm in nodes)
            {
                if (!_nodeViews.TryGetValue(vm.Location.id, out var nodeView))
                {
                    var go = Instantiate(_nodePrefab, _nodeParent);
                    nodeView = go.GetComponent<LocationNodeView>();
                    nodeView.Init(vm.Location, () => Presenter.OnLocationNodeTapped(vm.Location));
                    _nodeViews[vm.Location.id] = nodeView;

                    // Позиция на карте
                    go.GetComponent<RectTransform>().anchoredPosition = vm.Location.mapPosition;
                }

                nodeView.UpdateState(vm.IsDiscovered, vm.IsCurrent, vm.IsReachable);
            }
        }

        // ── Travel ───────────────────────────────────────────────────────────────

        private void HandleTravelStarted(LocationSO from, LocationSO to)
        {
            _travelUI.SetActive(true);
            _travelProgressBar.value = 0f;

            // Анимация кареты от одного узла к другому
            if (_nodeViews.TryGetValue(from.id, out var fromNode) &&
                _nodeViews.TryGetValue(to.id,   out var toNode))
            {
                var fromPos = fromNode.GetComponent<RectTransform>().anchoredPosition;
                var toPos   = toNode.GetComponent<RectTransform>().anchoredPosition;

                _cartIcon.anchoredPosition = fromPos;
                _cartIcon.DOAnchorPos(toPos, to.travelTimeSeconds).SetEase(Ease.InOutSine);
            }
        }

        private void HandleTravelProgress(float progress)
        {
            _travelProgressBar.value = progress;
        }

        private void HandleArrived(LocationSO location)
        {
            _travelUI.SetActive(false);

            // Переместить иконку кареты сразу на узел
            if (_nodeViews.TryGetValue(location.id, out var nodeView))
                _cartIcon.anchoredPosition = nodeView.GetComponent<RectTransform>().anchoredPosition;
        }

        // ── Location Panel ───────────────────────────────────────────────────────

        private void HandlePanelOpen(LocationPanelViewModel vm)
        {
            _locationPanel.SetActive(true);
            _locationNameText.text = vm.Location.displayName;
            _locationDescText.text = vm.Location.description;

            if (vm.Location.background != null)
                _locationBg.sprite = vm.Location.background;

            // Анимация появления
            _locationPanel.transform.localScale = Vector3.zero;
            _locationPanel.transform.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack);
        }

        private void HandlePanelClose()
        {
            _locationPanel.transform.DOScale(Vector3.zero, 0.15f)
                .SetEase(Ease.InBack)
                .OnComplete(() => _locationPanel.SetActive(false));
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _closePanelButton.onClick.RemoveAllListeners();
        }
    }
}
