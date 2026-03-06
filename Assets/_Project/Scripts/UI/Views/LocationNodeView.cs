using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using WanderingCrafter.World;

namespace WanderingCrafter.UI.Views
{
    /// <summary>
    /// Один узел на карте мира.
    /// Визуально показывает состояние локации:
    ///   - Закрыта (туман войны) → серый, иконка "?"
    ///   - Открыта, доступна    → цветная, иконка типа локации
    ///   - Текущая              → подсветка, пульсация
    ///   - Недоступна (не связана) → приглушённая
    /// </summary>
    public class LocationNodeView : MonoBehaviour
    {
        [SerializeField] private Button    _button;
        [SerializeField] private Image     _icon;
        [SerializeField] private Image     _glow;          // подсветка текущей
        [SerializeField] private GameObject _fogOverlay;   // туман войны
        [SerializeField] private TMPro.TextMeshProUGUI _nameLabel;

        private LocationSO _location;
        private System.Action _onTap;

        private static readonly Color ColorReachable   = Color.white;
        private static readonly Color ColorUnreachable = new Color(0.5f, 0.5f, 0.5f, 0.8f);

        public void Init(LocationSO location, System.Action onTap)
        {
            _location = location;
            _onTap    = onTap;

            _nameLabel.text = location.displayName;
            if (location.icon != null) _icon.sprite = location.icon;

            _button.onClick.AddListener(() => _onTap?.Invoke());
        }

        public void UpdateState(bool isDiscovered, bool isCurrent, bool isReachable)
        {
            _fogOverlay.SetActive(!isDiscovered);
            _nameLabel.gameObject.SetActive(isDiscovered);

            _icon.color = isReachable ? ColorReachable : ColorUnreachable;

            // Пульсация для текущей локации
            _glow.gameObject.SetActive(isCurrent);
            if (isCurrent)
            {
                _glow.DOFade(0.3f, 0.8f)
                     .SetLoops(-1, LoopType.Yoyo)
                     .SetEase(Ease.InOutSine);
            }
            else
            {
                _glow.DOKill();
            }

            _button.interactable = isDiscovered && (isCurrent || isReachable);
        }

        private void OnDestroy()
        {
            _button.onClick.RemoveAllListeners();
            _glow.DOKill();
        }
    }
}
