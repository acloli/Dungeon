using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.Services;
using TFramework.Localization;
using TFramework.UI;
using UnityEngine;
using Cysharp.Threading.Tasks;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 補給メニューと選択画面の背面で共用する施設表示
    /// </summary>
    public sealed class BattleSupplyStationView : MonoBehaviour
    {
        [SerializeField] private Button _rest;
        [SerializeField] private Button _upgrade;
        [SerializeField] private Button _shop;
        [SerializeField] private Button _continue;
        [SerializeField] private GameObject _restCheck;
        [SerializeField] private GameObject _upgradeCheck;
        [SerializeField] private GameObject _restArrow;
        [SerializeField] private GameObject _upgradeArrow;
        [SerializeField] private TFTextUGUI _title;
        [SerializeField] private TFTextUGUI _restLabel;
        [SerializeField] private TFTextUGUI _upgradeLabel;
        [SerializeField] private TFTextUGUI _shopLabel;
        [SerializeField] private TFTextUGUI _continueLabel;
        [SerializeField] private TFTextUGUI _healPreview;
        [SerializeField] private Image _restArtwork;
        [SerializeField] private Image _upgradeArtwork;

        private static readonly Color RestColor = new Color32(243, 232, 213, 255);
        private static readonly Color UpgradeColor = new Color32(242, 235, 250, 255);
        private static readonly Color CompletedColor = new Color32(222, 214, 233, 255);
        private static readonly Color LabelColor = new Color32(50, 37, 79, 255);
        private static readonly Color CompletedLabelColor = new Color32(83, 73, 101, 255);

        public Button Rest => _rest;
        public Button Upgrade => _upgrade;
        public Button Shop => _shop;
        public Button Continue => _continue;

        public void Apply(BattleRestShopSnapshot snapshot, ILocalizationService localization)
        {
            _title.text = BattleIconViewModelFactory.Localize(localization, "restshop.title", "前線補給所");
            _restLabel.text = BattleIconViewModelFactory.Localize(localization, "restshop.rest_button", "休憩");
            _upgradeLabel.text = BattleIconViewModelFactory.Localize(localization, "restshop.upgrade_button", "強化");
            _shopLabel.text = BattleIconViewModelFactory.Localize(localization, "restshop.shop_button", "ショップ");
            _continueLabel.text = BattleIconViewModelFactory.Localize(localization, "restshop.continue_button", "先へ進む");

            bool rested = snapshot?.Rested == true;
            bool upgraded = snapshot?.Upgraded == true;
            int recovery = snapshot?.Recovery ?? 0;
            _healPreview.text = recovery > 0
                ? $"HP +{recovery}"
                : BattleIconViewModelFactory.Localize(localization, "restshop.full_hp", "満タン");
            _healPreview.gameObject.SetActive(!rested);
            _restArrow.SetActive(!rested);
            _upgradeArrow.SetActive(!upgraded);
            ShowCheck(_restCheck, rested);
            ShowCheck(_upgradeCheck, upgraded);
            ApplyTile(_rest, _restArtwork, _restLabel, rested, RestColor);
            ApplyTile(_upgrade, _upgradeArtwork, _upgradeLabel, upgraded, UpgradeColor);
            _rest.interactable = !rested && recovery > 0;
            _upgrade.interactable = !upgraded && snapshot?.HasUpgradeableCards == true;
            _shop.interactable = snapshot != null;
            _continue.interactable = snapshot?.IsRestShopContinueEnabled == true;
        }

        private void ShowCheck(GameObject check, bool completed)
        {
            bool changed = completed && !check.activeSelf;
            check.SetActive(completed);
            if (changed && Application.isPlaying && isActiveAndEnabled)
                RunTransition.PulseAsync(check.transform, destroyCancellationToken).Forget();
        }

        private static void ApplyTile(Button button, Image artwork, TFTextUGUI label, bool complete, Color normal)
        {
            button.image.color = complete ? CompletedColor : normal;
            artwork.color = new Color(1f, 1f, 1f, complete ? .66f : 1f);
            label.color = complete ? CompletedLabelColor : LabelColor;
        }
    }
}
