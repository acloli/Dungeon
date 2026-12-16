using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.InGame.Battle.Model;
using TFramework.Localization;
using TFramework.UI;
using UnityEngine;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 補給所とショップの内容を保持するページ
    /// </summary>
    public sealed class BattleSupplyPage : UIPageBase
    {
        [SerializeField] private BattleSupplyStationView _station;
        [SerializeField] private BattleShopView _shop;
        [SerializeField] private BattleSupplyBackdrop _backdrop;

        private UniTaskCompletionSource<RestShopDialogAction> _stationInput;
        private UniTaskCompletionSource<(ShopDialogResult, BattleShopItemViewModel)> _shopInput;
        private Func<BattleRestShopSnapshot> _onRest;
        private ILocalizationService _localization;

        protected override UniTask OnPreOpenAsync(object param, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            ((Action<BattleSupplyPage>)param)(this);
            return UniTask.CompletedTask;
        }

        public async UniTask SwitchContentAsync(Action<BattleSupplyPage> apply, CancellationToken ct)
        {
            bool wasShop = _shop.gameObject.activeSelf;
            apply(this);
            if (wasShop == _shop.gameObject.activeSelf || !Application.isPlaying) return;

            var station = _station.GetComponent<CanvasGroup>();
            var shop = _shop.GetComponent<CanvasGroup>();
            var from = wasShop ? shop : station;
            var to = wasShop ? station : shop;
            CanvasGroup.interactable = false;
            from.gameObject.SetActive(true);
            try
            {
                await RunTransition.SwitchAsync(from, to, wasShop ? -1 : 1, ct);
            }
            finally
            {
                if (this != null) CanvasGroup.interactable = true;
            }
        }

        public void ShowStation(BattleRestShopSnapshot snapshot, ILocalizationService localization)
        {
            _station.gameObject.SetActive(true);
            _shop.gameObject.SetActive(false);
            _backdrop.ShowShop(false);
            _station.Apply(snapshot, localization);
        }

        public void ShowShop(BattleShopSnapshot snapshot, ILocalizationService localization, int purchasedSlot = -1)
        {
            bool keepScroll = _shop.gameObject.activeSelf;
            _station.gameObject.SetActive(false);
            _shop.gameObject.SetActive(true);
            _backdrop.ShowShop(true);
            _shop.Apply(snapshot, localization, keepScroll, purchasedSlot);
        }

        public async UniTask<RestShopDialogAction> WaitForStationAsync(
            Func<BattleRestShopSnapshot> onRest, ILocalizationService localization, CancellationToken ct)
        {
            _onRest = onRest;
            _localization = localization;
            _stationInput = new UniTaskCompletionSource<RestShopDialogAction>();
            _station.Rest.onClick.AddListener(Rest);
            _station.Upgrade.onClick.AddListener(Upgrade);
            _station.Shop.onClick.AddListener(OpenShop);
            _station.Continue.onClick.AddListener(Continue);
            try
            {
                return await _stationInput.Task.AttachExternalCancellation(ct);
            }
            finally
            {
                _station.Rest.onClick.RemoveListener(Rest);
                _station.Upgrade.onClick.RemoveListener(Upgrade);
                _station.Shop.onClick.RemoveListener(OpenShop);
                _station.Continue.onClick.RemoveListener(Continue);
                _stationInput = null;
                _onRest = null;
                _localization = null;
            }
        }

        public async UniTask<(ShopDialogResult Result, BattleShopItemViewModel Item)> WaitForShopAsync(CancellationToken ct)
        {
            _shopInput = new UniTaskCompletionSource<(ShopDialogResult, BattleShopItemViewModel)>();
            _shop.WireActions(SubmitShopAction);
            try
            {
                return await _shopInput.Task.AttachExternalCancellation(ct);
            }
            finally
            {
                _shop.WireActions(null);
                _shopInput = null;
            }
        }

        // 背景と共通ヘッダーを残し、詳細画面と一覧の文字が重ならないようにする
        public async UniTask<TResult> WithContentHiddenAsync<TResult>(
            Func<UniTask<TResult>> show, CancellationToken ct)
        {
            var content = _shop.gameObject.activeSelf
                ? _shop.GetComponent<CanvasGroup>()
                : _station.GetComponent<CanvasGroup>();
            float original = content.alpha;
            try
            {
                await RunTransition.AnimateAsync(.09f, t => content.alpha = original * (1 - t), ct);
                var result = await show();
                await RunTransition.AnimateAsync(.1f, t => content.alpha = original * t, ct);
                return result;
            }
            finally
            {
                if (content != null) content.alpha = original;
            }
        }

        public void SetInputEnabled(bool enabled)
        {
            if (!enabled && _shop.gameObject.activeSelf) _shop.StopScrolling();
            CanvasGroup.interactable = enabled;
            CanvasGroup.blocksRaycasts = enabled;
        }

        private void Rest()
        {
            if (!_station.Rest.interactable || !CanvasGroup.interactable) return;

            if (_onRest == null)
            {
                _stationInput.TrySetResult(RestShopDialogAction.Rest);
                return;
            }

            BattleRestShopSnapshot updated = _onRest();
            if (updated != null) _station.Apply(updated, _localization);
        }

        private void Upgrade() => SubmitStationAction(RestShopDialogAction.Upgrade);
        private void OpenShop() => SubmitStationAction(RestShopDialogAction.Shop);
        private void Continue() => SubmitStationAction(RestShopDialogAction.Continue);

        private void SubmitStationAction(RestShopDialogAction action)
        {
            if (CanvasGroup.interactable) _stationInput?.TrySetResult(action);
        }

        private void SubmitShopAction(ShopDialogResult result, BattleShopItemViewModel item)
        {
            if (CanvasGroup.interactable) _shopInput?.TrySetResult((result, item));
        }
    }
}
