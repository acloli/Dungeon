using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// ボタンの押下中だけ基準サイズから縮小する
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RunButtonPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Selectable _button;
        private Vector3 _rest;
        private bool _pressed;
        private float _amount;

        private void Awake()
        {
            _button = GetComponent<Selectable>();
            _rest = transform.localScale;
        }

        public void OnPointerDown(PointerEventData e) => _pressed = _button.IsInteractable() && e.button == PointerEventData.InputButton.Left;
        public void OnPointerUp(PointerEventData e) => _pressed = false;
        public void OnPointerExit(PointerEventData e) => _pressed = false;

        private void Update()
        {
            if (!_pressed && _amount == 0) return;
            _amount = Mathf.MoveTowards(_amount, _pressed ? 1 : 0, Time.unscaledDeltaTime / (_pressed ? .08f : .1f));
            transform.localScale = _rest * (1 - .04f * _amount);
        }

        private void OnDisable()
        {
            _pressed = false;
            _amount = 0;
            transform.localScale = _rest;
        }
    }
}
