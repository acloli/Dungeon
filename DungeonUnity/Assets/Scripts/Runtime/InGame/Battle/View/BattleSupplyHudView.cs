using System;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.Services;
using TFramework.Localization;
using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// ラン中の階層・HP・所持金を表示
    /// </summary>
    public sealed class BattleSupplyHudView : MonoBehaviour
    {
        [SerializeField] private Image _travelShade;
        [SerializeField] private TFTextUGUI _floor;
        [SerializeField] private TFTextUGUI _totalFloors;
        [SerializeField] private TFTextUGUI _hp;
        [SerializeField] private TFTextUGUI _gold;
        [SerializeField] private TFTextUGUI _recovery;
        [SerializeField] private Image _healthFill;

        [SerializeField] private RunRouteGraphic _route;
        [SerializeField] private RectTransform _paw;
        [SerializeField] private Image _boss;
        [SerializeField] private Button _mapButton;
        [SerializeField] private Button _deckButton;
        [SerializeField] private Button _menuButton;
        [SerializeField] private RectTransform _deckIcon;
        [SerializeField] private GameObject _deckMarker;
        [SerializeField] private TFTextUGUI _deckCount;
        [SerializeField] private Image _next;
        private float _lift;
        private float _turn;
        private bool _mapSelected;
        private float _displayedFill;

        internal void SetTravelShade(float opacity)
        {
            _travelShade.enabled = opacity > 0;
            var color = BattleSceneView.TravelColor;
            color.a = opacity;
            _travelShade.color = color;
        }

        private void Awake()
        {
            var material = _hp.fontMaterial;
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", new Color(.24f, .06f, .22f, .5f));
            material.SetFloat("_UnderlayOffsetY", -.45f);
            material.SetFloat("_UnderlaySoftness", .25f);
            _hp.UpdateMeshPadding();
        }

        public void Bind(Action map, Action deck, Action menu, bool selected, bool mapSelected = false, bool showRoute = true)
        {
            BindButton(_mapButton, map);
            BindButton(_deckButton, deck);
            BindButton(_menuButton, menu);
            _deckMarker.SetActive(selected);
            _next.gameObject.SetActive(showRoute);
            _mapSelected = mapSelected;
            _route.SetHighlighted(mapSelected);
        }

        private static void BindButton(Button button, Action action)
        {
            button.onClick.RemoveAllListeners();
            button.interactable = action != null;
            if (button.targetGraphic != null) button.targetGraphic.raycastTarget = action != null;
            if (action != null) button.onClick.AddListener(action.Invoke);
        }

        private const float RecoveryDuration = 1.25f;
        private float _recoveryElapsed = RecoveryDuration;
        private Vector2 _recoveryHome;
        private bool _hasRecoveryHome;
        private float _fillStart;
        private float _fillTarget;

        public void Apply(BattleRunHudSnapshot hud, ILocalizationService localization = null, int recovery = 0)
        {
            if (!_hasRecoveryHome)
            {
                _recoveryHome = _recovery.rectTransform.anchoredPosition;
                _hasRecoveryHome = true;
            }

            _floor.text = hud.Floor.ToString();
            _totalFloors.text = string.Format(BattleIconViewModelFactory.Localize(localization, "restshop.floor_suffix", "/ {0} 階"), hud.TotalFloors).Replace(" ", string.Empty);
            _hp.text = $"{hud.Hp}/{hud.MaxHp}";
            _deckCount.text = hud.DeckCount.ToString();
            _route.SetFloor(hud.Floor, hud.TotalFloors);
            _paw.gameObject.SetActive(!_route.AtBoss);
            _paw.sizeDelta = Vector2.one * (_route.Count > 8 ? 48 : 55);
            _boss.rectTransform.sizeDelta = Vector2.one * (_route.Count > 8 ? 55 : 62);
            _boss.transform.localScale = Vector3.one * (_route.AtBoss ? 1.15f : 1);
            _route.rectTransform.offsetMin = new Vector2(hud.TotalFloors >= 10 ? 180 : 133, 0);
            _gold.text = hud.Gold.ToString();

            float target = hud.MaxHp > 0 ? Mathf.Clamp01((float)hud.Hp / hud.MaxHp) : 0f;
            if (recovery == 0 && target == _fillTarget && _recoveryElapsed < RecoveryDuration) return;

            _fillTarget = target;
            if (recovery <= 0)
            {
                SetHealthWidth(_fillTarget);
                _recoveryElapsed = RecoveryDuration;
                _recovery.gameObject.SetActive(false);
                _recovery.rectTransform.anchoredPosition = _recoveryHome;
                return;
            }

            _fillStart = _displayedFill;
            _recovery.text = $"HP +{recovery}";
            _recovery.rectTransform.anchoredPosition = _recoveryHome + Vector2.down * 13.5f;
            _recoveryElapsed = 0f;
            _recovery.alpha = .2f;
            _recovery.gameObject.SetActive(true);
        }

        private void SetHealthWidth(float fraction)
        {
            _displayedFill = fraction;
            var fill = _healthFill.rectTransform;
            float width = ((RectTransform)fill.parent).rect.width * fraction;
            _healthFill.enabled = width > 0;
            fill.sizeDelta = new Vector2(width, Mathf.Min(width, ((RectTransform)fill.parent).rect.height));
        }

        private void LateUpdate()
        {
            float phase = Time.unscaledTime % 4f;
            float step = phase < .48f ? Mathf.Sin(phase * Mathf.PI / .48f) : 0;
            _paw.anchoredPosition = _route.CurrentPoint + Vector2.up * (9 * step);
            _paw.localRotation = Quaternion.Euler(0, 0, 10 * step);
            float delta = Time.unscaledDeltaTime / .15f;
            _turn = Mathf.MoveTowards(_turn, _mapSelected ? 1 : 0, delta);
            _next.rectTransform.localRotation = Quaternion.Euler(0, 0, -90 * Ease(_turn));
            _next.color = Color.Lerp(Color.white, new Color32(72, 232, 221, 255), Ease(_turn));
            _lift = Mathf.MoveTowards(_lift, _deckMarker.activeSelf ? 1 : 0, delta);
            _deckIcon.anchoredPosition = new Vector2(-5, 3 + 9 * Ease(_lift));
            _deckIcon.localRotation = Quaternion.Euler(0, 0, 6 * Ease(_lift));
            if (_recoveryElapsed >= RecoveryDuration)
            {
                return;
            }

            _recoveryElapsed += Time.unscaledDeltaTime;
            float enter = Ease(Mathf.Clamp01(_recoveryElapsed / .2125f));
            float exit = Ease(Mathf.InverseLerp(.95f, RecoveryDuration, _recoveryElapsed));
            SetHealthWidth(Mathf.Lerp(_fillStart, _fillTarget, enter));
            _recovery.alpha = Mathf.Lerp(.2f, 1f, enter) * (1f - exit);
            _recovery.rectTransform.anchoredPosition = _recoveryHome + Vector2.up * (enter + exit - 1f) * 13.5f;
            if (_recoveryElapsed >= RecoveryDuration)
            {
                _recovery.gameObject.SetActive(false);
            }
        }

        private static float Ease(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
    }
}
