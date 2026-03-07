using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;
using WanderingCrafter.UI.Presenters;
using WanderingCrafter.World;

namespace WanderingCrafter.UI.Views
{
    public class WorldMapView : ViewBase<WorldMapPresenter>
    {
        [Header("Map")]
        [SerializeField] private RectTransform _nodeParent;
        [SerializeField] private RectTransform _connectionParent;
        [SerializeField] private GameObject _nodePrefab;

        [Header("Road Style")]
        [SerializeField] private Color _roadColor = new Color(0.55f, 0.38f, 0.12f, 0.5f);
        [SerializeField] private float _roadWidth = 3f;
        [SerializeField] private float _roadBendAmount = 35f;
        [SerializeField][Range(6, 20)] private int _roadSegments = 10;

        [Header("Cart")]
        [SerializeField] private RectTransform _cartIcon;
        [SerializeField] private Slider _travelProgressBar;
        [SerializeField] private GameObject _travelUI;

        [Header("Location Panel")]
        [SerializeField] private GameObject _locationPanel;
        [SerializeField] private TextMeshProUGUI _locationNameText;
        [SerializeField] private TextMeshProUGUI _locationDescText;
        [SerializeField] private Image _locationBg;
        [SerializeField] private Button _closePanelButton;

        [Header("Event Popup (опционально)")]
        [SerializeField] private RectTransform _eventPopup;
        [SerializeField] private TextMeshProUGUI _eventPopupText;

        private readonly Dictionary<string, LocationNodeView> _nodeViews = new();
        private Tweener _cartTween;
        private Tweener _cartBounce;
        private Sequence _eventSeq;

        protected override void OnPresenterInjected()
        {
            Presenter.OnMapUpdated += HandleMapUpdated;
            Presenter.OnTravelStarted += HandleTravelStarted;
            Presenter.OnTravelProgress += HandleTravelProgress;
            Presenter.OnArrived += HandleArrived;
            Presenter.OnLocationPanelOpen += HandlePanelOpen;
            Presenter.OnLocationPanelClose += HandlePanelClose;
            Presenter.OnRandomEvent += HandleRandomEvent;

            if (_travelUI) _travelUI.SetActive(false);
            if (_locationPanel) _locationPanel.SetActive(false);
            if (_eventPopup) _eventPopup.gameObject.SetActive(false);
            if (_closePanelButton)
                _closePanelButton.onClick.AddListener(Presenter.OnLocationPanelClosePressed);

            Presenter.Show();
        }

        private void HandleMapUpdated(List<LocationNodeViewModel> nodes)
        {
            foreach (var vm in nodes)
            {
                if (!_nodeViews.TryGetValue(vm.Location.id, out var nodeView))
                {
                    var go = Instantiate(_nodePrefab, _nodeParent);
                    nodeView = go.GetComponent<LocationNodeView>();
                    nodeView.Init(vm.Location, () => Presenter.OnLocationNodeTapped(vm.Location));
                    _nodeViews[vm.Location.id] = nodeView;
                    go.GetComponent<RectTransform>().anchoredPosition = vm.Location.mapPosition;
                }
                nodeView.UpdateState(vm.IsDiscovered, vm.IsCurrent, vm.IsReachable);
            }
            RebuildRoads(nodes);
        }

        private void RebuildRoads(List<LocationNodeViewModel> nodes)
        {
            foreach (Transform child in _connectionParent)
                Destroy(child.gameObject);

            var drawn = new HashSet<string>();
            foreach (var vm in nodes)
            {
                if (!vm.IsDiscovered) continue;
                foreach (var conn in vm.Location.connections)
                {
                    if (!_nodeViews.ContainsKey(conn.id)) continue;
                    var key = string.CompareOrdinal(vm.Location.id, conn.id) < 0
                        ? $"{vm.Location.id}|{conn.id}"
                        : $"{conn.id}|{vm.Location.id}";
                    if (drawn.Contains(key)) continue;
                    drawn.Add(key);
                    DrawRoad(vm.Location.mapPosition, conn.mapPosition,
                             GetSeed(vm.Location.id, conn.id));
                }
            }
        }

        private void DrawRoad(Vector2 p0, Vector2 p2, int seed)
        {
            var ctrl = GetCtrl(p0, p2, seed);
            var prev = p0;
            for (int i = 1; i <= _roadSegments; i++)
            {
                var t = (float)i / _roadSegments;
                var next = Bezier(p0, ctrl, p2, t);
                CreateSegment(prev, next);
                prev = next;
            }
        }

        private void CreateSegment(Vector2 from, Vector2 to)
        {
            var go = new GameObject("Road", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(_connectionParent, false);
            var img = go.GetComponent<Image>();
            img.color = _roadColor;
            var dir = to - from;
            var len = dir.magnitude;
            if (len < 0.01f) { Destroy(go); return; }
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(len, _roadWidth);
            rt.anchoredPosition = (from + to) * 0.5f;
            rt.localRotation = Quaternion.FromToRotation(Vector3.right, (Vector3)dir.normalized);
        }

        private void HandleTravelStarted(LocationSO from, LocationSO to)
        {
            if (to == null) return;
            if (_travelUI) _travelUI.SetActive(true);
            if (_travelProgressBar) _travelProgressBar.value = 0f;
            AnimateCart(from, to);
        }

        private void AnimateCart(LocationSO from, LocationSO to)
        {
            _cartTween?.Kill();
            _cartBounce?.Kill();

            var p0 = from.mapPosition;
            var p2 = to.mapPosition;
            var ctrl = GetCtrl(p0, p2, GetSeed(from.id, to.id));

            _cartIcon.anchoredPosition = p0;
            SetFlip(p2.x < p0.x);

            _cartBounce = _cartIcon
                .DOLocalMoveY(_cartIcon.localPosition.y + 5f, 0.28f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine);

            var waypoints = BuildPath(p0, ctrl, p2, 12);
            var prevPos = p0;

            _cartTween = _cartIcon
                .DOPath(waypoints, to.travelTimeSeconds, PathType.CatmullRom)
                .SetEase(Ease.InOutSine)
                .OnUpdate(() =>
                {
                    var cur = (Vector2)_cartIcon.anchoredPosition;
                    if ((cur - prevPos).sqrMagnitude > 0.5f)
                        SetFlip(cur.x < prevPos.x);
                    prevPos = cur;
                })
                .OnComplete(OnCartArrived);
        }

        private void OnCartArrived()
        {
            _cartBounce?.Kill();
            SetFlip(false);
        }

        private void SetFlip(bool left)
        {
            if (!_cartIcon) return;
            var s = _cartIcon.localScale;
            s.x = left ? -1f : 1f;
            _cartIcon.localScale = s;
        }

        private void HandleTravelProgress(float p)
        {
            if (_travelProgressBar) _travelProgressBar.value = p;
        }

        private void HandleArrived(LocationSO location)
        {
            if (_travelUI) _travelUI.SetActive(false);
            _cartTween?.Kill();
            OnCartArrived();
            _cartIcon.anchoredPosition = location.mapPosition;
        }

        private void HandleRandomEvent(string text)
        {
            if (!_eventPopup) return;
            _eventPopupText.text = text;
            _eventPopup.anchoredPosition = (Vector2)_cartIcon.anchoredPosition + Vector2.up * 70f;
            _eventPopup.gameObject.SetActive(true);
            _eventPopup.localScale = Vector3.zero;
            _eventSeq?.Kill();
            _eventSeq = DOTween.Sequence()
                .Append(_eventPopup.DOScale(1f, 0.2f).SetEase(Ease.OutBack))
                .AppendInterval(2.8f)
                .Append(_eventPopup.DOScale(0f, 0.15f).SetEase(Ease.InBack))
                .OnComplete(() => _eventPopup.gameObject.SetActive(false));
        }

        private void HandlePanelOpen(LocationPanelViewModel vm)
        {
            if (!_locationPanel) return;
            _locationPanel.SetActive(true);
            if (_locationNameText) _locationNameText.text = vm.Location.displayName;
            if (_locationDescText) _locationDescText.text = vm.Location.description;
            if (_locationBg && vm.Location.background != null)
                _locationBg.sprite = vm.Location.background;
            _locationPanel.transform.localScale = Vector3.zero;
            _locationPanel.transform.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack);
        }

        private void HandlePanelClose()
        {
            if (!_locationPanel) return;
            _locationPanel.transform.DOScale(Vector3.zero, 0.15f)
                .SetEase(Ease.InBack)
                .OnComplete(() => _locationPanel.SetActive(false));
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _cartTween?.Kill();
            _cartBounce?.Kill();
            _eventSeq?.Kill();
            if (_closePanelButton)
                _closePanelButton.onClick.RemoveAllListeners();
        }

        private Vector2 GetCtrl(Vector2 p0, Vector2 p2, int seed)
        {
            var mid = (p0 + p2) * 0.5f;
            var perp = Vector2.Perpendicular((p2 - p0).normalized);
            var bend = (seed % 60 - 30) / 30f * _roadBendAmount;
            return mid + perp * bend;
        }

        private static Vector3[] BuildPath(Vector2 p0, Vector2 ctrl, Vector2 p2, int steps)
        {
            var pts = new Vector3[steps];
            for (int i = 0; i < steps; i++)
            {
                var t = (float)(i + 1) / (steps + 1);
                var pos = Bezier(p0, ctrl, p2, t);
                pts[i] = new Vector3(pos.x, pos.y, 0f);
            }
            return pts;
        }

        private static Vector2 Bezier(Vector2 p0, Vector2 p1, Vector2 p2, float t)
        {
            var mt = 1f - t;
            return mt * mt * p0 + 2f * mt * t * p1 + t * t * p2;
        }

        private static int GetSeed(string a, string b)
        {
            var key = string.CompareOrdinal(a, b) < 0 ? a + b : b + a;
            var h = 0;
            foreach (var c in key) h = h * 31 + c;
            return Mathf.Abs(h);
        }
    }
}