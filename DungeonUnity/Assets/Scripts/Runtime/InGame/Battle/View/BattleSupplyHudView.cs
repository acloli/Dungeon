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
        [SerializeField] private TFTextUGUI _floor;
        [SerializeField] private TFTextUGUI _totalFloors;
        [SerializeField] private TFTextUGUI _hp;
        [SerializeField] private TFTextUGUI _gold;
        [SerializeField] private TFTextUGUI _recovery;
        [SerializeField] private Image _healthFill;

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
            _totalFloors.text = string.Format(BattleIconViewModelFactory.Localize(localization, "restshop.floor_suffix", "/ {0} 階"), hud.TotalFloors);
            _hp.text = $"{hud.Hp} / {hud.MaxHp}";
            _gold.text = hud.Gold.ToString();

            float target = hud.MaxHp > 0 ? Mathf.Clamp01((float)hud.Hp / hud.MaxHp) : 0f;
            if (recovery == 0 && target == _fillTarget && _recoveryElapsed < RecoveryDuration) return;

            _fillTarget = target;
            if (recovery <= 0)
            {
                _healthFill.fillAmount = _fillTarget;
                _recoveryElapsed = RecoveryDuration;
                _recovery.gameObject.SetActive(false);
                _recovery.rectTransform.anchoredPosition = _recoveryHome;
                return;
            }

            _fillStart = _healthFill.fillAmount;
            _recovery.text = $"HP +{recovery}";
            _recovery.rectTransform.anchoredPosition = _recoveryHome + Vector2.down * 13.5f;
            _recoveryElapsed = 0f;
            _recovery.alpha = .2f;
            _recovery.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (_recoveryElapsed >= RecoveryDuration)
            {
                return;
            }

            _recoveryElapsed += Time.unscaledDeltaTime;
            float enter = Ease(Mathf.Clamp01(_recoveryElapsed / .2125f));
            float exit = Ease(Mathf.InverseLerp(.95f, RecoveryDuration, _recoveryElapsed));
            _healthFill.fillAmount = Mathf.Lerp(_fillStart, _fillTarget, enter);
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
