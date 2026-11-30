using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.InGame.Battle.Model;
using TFramework.UI;
using UnityEngine;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 補給所の入力と訪問中の表示更新
    /// </summary>
    public sealed class RestShopDialog : UIDialogBase<RestShopDialogAction>, IRestShopDialogView
    {
        [SerializeField] private BattleSupplyStationView _station;
        [SerializeField] private BattleSupplyHudView _hud;
        [SerializeField] private TFTextUGUI _restShopText;

        private BattleRestShopDialogParam _param;
        private BattleRestShopSnapshot _snapshot;

        public void WireButtons(Action onRestClicked, Action onUpgradeClicked, Action onShopClicked, Action onContinueClicked)
        {
            UnwireButtons();
            _station.Rest.onClick.AddListener(() => onRestClicked?.Invoke());
            _station.Upgrade.onClick.AddListener(() => onUpgradeClicked?.Invoke());
            _station.Shop.onClick.AddListener(() => onShopClicked?.Invoke());
            _station.Continue.onClick.AddListener(() => onContinueClicked?.Invoke());
        }

        public void UnwireButtons()
        {
            if (_station == null) return;

            _station.Rest.onClick.RemoveAllListeners();
            _station.Upgrade.onClick.RemoveAllListeners();
            _station.Shop.onClick.RemoveAllListeners();
            _station.Continue.onClick.RemoveAllListeners();
        }

        public void SetRestShopText(string message)
        {
            if (_restShopText == null) return;

            _restShopText.text = message ?? string.Empty;
            _restShopText.gameObject.SetActive(!string.IsNullOrEmpty(message));
        }

        public void SetRestShopContinueInteractable(bool interactable) => _station.Continue.interactable = interactable;

        protected override UniTask OnPreOpenAsync(object param, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            _param = param as BattleRestShopDialogParam;
            SetRestShopText(null);
            Refresh(_param?.Snapshot);
            WireButtons(OnRest, () => CloseWithResult(RestShopDialogAction.Upgrade),
                () => CloseWithResult(RestShopDialogAction.Shop), () => CloseWithResult(RestShopDialogAction.Continue));
            return UniTask.CompletedTask;
        }

        protected override void OnClosed()
        {
            UnwireButtons();
            _param = null;
            _snapshot = null;
        }

        private void OnRest()
        {
            if (_snapshot == null || _snapshot.Rested || !_station.Rest.interactable) return;

            if (_param.OnRest == null)
            {
                CloseWithResult(RestShopDialogAction.Rest);
                return;
            }

            BattleRestShopSnapshot updated = _param.OnRest();
            if (updated != null)
            {
                Refresh(updated, Mathf.Max(0, updated.Hud.Hp - _snapshot.Hud.Hp));
            }
        }

        private void Refresh(BattleRestShopSnapshot snapshot, int recovery = 0)
        {
            _snapshot = snapshot;
            _station.Apply(snapshot, _param?.Localization);
            _hud.Apply(snapshot?.Hud ?? default, _param?.Localization, recovery);
        }
    }
}
