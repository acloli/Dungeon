using System;
using Dungeon.Runtime.Common.UI.MultiIcon;
using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    [RequireComponent(typeof(Button))]
    public sealed class BattleOptionButtonView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private TFTextUGUI _labelText;
        [SerializeField] private Image _icon;
        [SerializeField] private Image _iconFrame;
        [SerializeField] private GameObject _iconWell;
        [SerializeField] private MultiIconView _itemIcon;
        [SerializeField] private Image _rim;
        [SerializeField] private Image _surface;
        [SerializeField] private Image _arrow;

        public void Configure(string label, Action onClick)
        {
            SetLabel(label);
            SetOnClick(onClick);
        }

        public void SetLabel(string label)
        {
            if (_labelText != null)
            {
                _labelText.text = label;
            }
        }

        public void SetIcon(Sprite icon)
        {
            if (_icon == null)
            {
                return;
            }

            _icon.sprite = icon;
            _icon.gameObject.SetActive(icon != null);
            if (_itemIcon != null) _itemIcon.gameObject.SetActive(false);
            if (_iconFrame != null) _iconFrame.gameObject.SetActive(true);
            if (_iconWell != null) _iconWell.SetActive(true);
        }

        public void SetItemIcon(MultiIconViewModel model, Sprite sprite)
        {
            if (_itemIcon == null)
            {
                SetIcon(sprite);
                return;
            }

            if (_icon != null) _icon.gameObject.SetActive(false);
            if (_iconFrame != null) _iconFrame.gameObject.SetActive(false);
            if (_iconWell != null) _iconWell.SetActive(false);
            _itemIcon.Bind(model, null);
            _itemIcon.SetCompactLayout(true);
            _itemIcon.SetArtSprite(sprite);
            _itemIcon.gameObject.SetActive(true);
        }

        public void SetDecoration(Color border, Color surface, Color iconFrame, bool showsArrow)
        {
            if (_rim != null)
            {
                _rim.color = border;
            }
            if (_surface != null)
            {
                _surface.color = surface;
            }
            if (_iconFrame != null)
            {
                _iconFrame.color = iconFrame;
            }
            if (_arrow != null)
            {
                _arrow.gameObject.SetActive(showsArrow);
            }
        }

        public void SetInteractable(bool interactable)
        {
            if (_button != null)
            {
                _button.interactable = interactable;
            }
        }

        public void Clear()
        {
            if (_button != null)
            {
                _button.onClick.RemoveAllListeners();
            }
        }

        private void SetOnClick(Action onClick)
        {
            if (_button == null)
            {
                return;
            }

            _button.onClick.RemoveAllListeners();
            if (onClick != null)
            {
                _button.onClick.AddListener(() => onClick());
            }
        }
    }
}
