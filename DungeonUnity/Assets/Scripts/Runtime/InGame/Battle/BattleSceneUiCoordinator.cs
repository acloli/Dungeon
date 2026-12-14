using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.View;
using TFramework.UI;
using TFramework.Localization;
using Dungeon.Runtime.Common.UI.Binding;
using Dungeon.Runtime.Common.UI.Dialog;

namespace Dungeon.Runtime.InGame.Battle
{
    /// <summary>
    /// BattleScene UI遷移調整クラス
    /// </summary>
    public sealed class BattleSceneUiCoordinator : IBattleSceneUiCoordinator
    {
        private readonly IUIService _uiService;
        private readonly ILocalizationService _localization;
        private IBattleSceneHostView _hostView;
        private float _deckPosition = 1f;
        private bool _resumeDeck;

        public BattleSceneUiCoordinator(IUIService uiService, ILocalizationService localization = null)
        {
            _uiService = uiService;
            _localization = localization;
        }

        /// <summary>
        /// 基底View接続初期化
        /// </summary>
        public async UniTask InitializeAsync(IBattleSceneHostView hostView, CancellationToken ct)
        {
            _hostView = hostView;
            _hostView.SetBattleVisible(false);
            _hostView.SetHostChromeInteractable(true);
            await _uiService.ClearStackAsync(ct);
        }

        /// <summary>
        /// マップページ表示
        /// </summary>
        public async UniTask ShowMapAsync(BattleMapSnapshot snapshot, Action<int> onMapNodeClicked, CancellationToken ct,
            Action onSaveQuit = null, Action onReturnToReward = null)
        {
            if (_hostView == null)
            {
                return;
            }

            _hostView.SetBattleVisible(false);

            BattleMapPageParam param = new BattleMapPageParam(snapshot, onMapNodeClicked, onReturnToReward, onSaveQuit,
                canTravelWithReturn: true, localization: _localization);
            if (_uiService.CurrentPage is MapPage currentMapPage)
            {
                currentMapPage.Apply(param);
                return;
            }

            await _uiService.ShowPageAsync<MapPage>(param, ct);
        }

        /// <summary>
        /// 戦闘状態を変更せず現在のマップを閲覧する
        /// </summary>
        public async UniTask ShowBattleMapAsync(BattleMapSnapshot snapshot, CancellationToken ct)
        {
            var returned = new UniTaskCompletionSource();
            bool switchingToDeck = false;
            _hostView.SetHostChromeInteractable(false);
            _hostView.SetBattleVisible(false);
            try
            {
                await _uiService.ShowPageAsync<MapPage>(new BattleMapPageParam(snapshot, null,
                    () => returned.TrySetResult(), localization: _localization), ct);
                _hostView.BindHudOverlay(() => returned.TrySetResult(), () =>
                {
                    switchingToDeck = true;
                    returned.TrySetResult();
                }, true, false);
                await returned.Task.AttachExternalCancellation(ct);
            }
            finally
            {
                if (!ct.IsCancellationRequested)
                {
                    if (!switchingToDeck) _resumeDeck = false;
                    await _uiService.ClearStackAsync(ct);
                    _hostView.SetBattleVisible(true);
                    _hostView.SetHostChromeInteractable(true);
                }
            }
        }

        /// <summary>
        /// 最終チェックポイントへ戻ることを説明して中断を確認する
        /// </summary>
        public async UniTask<bool> ShowBattleMenuAsync(CancellationToken ct)
        {
            bool confirmed = false;
            _hostView.SetHostChromeInteractable(false);
            using var binding = new ScreenBinding<CommonConfirmDialog>(dialog =>
            {
                dialog.ApplyText(_localization?.Get("battle.menu.checkpoint_warning")?.Replace("\\n", "\n") ??
                    "冒険を中断しますか？\n戦闘中の進行は保存されません\n最後のチェックポイントから再開します",
                    _localization?.Get("battle.menu.resume") ?? "戦闘に戻る",
                    _localization?.Get("battle.menu.quit") ?? "中断してホームへ");
                var controls = new ScreenInputBindings();
                controls.Add(dialog.CancelButton, dialog.Close);
                controls.Add(dialog.ConfirmButton, () => { confirmed = true; dialog.Close(); });
                return controls;
            });
            try
            {
                await _uiService.ShowDialogAsync<CommonConfirmDialog>(new UIDialogOpenParam(binding, false), ct);
                return confirmed;
            }
            finally
            {
                if (!ct.IsCancellationRequested) _hostView.SetHostChromeInteractable(true);
            }
        }

        /// <summary>
        /// 戦闘基底表示
        /// </summary>
        public async UniTask ShowBattleAsync(CancellationToken ct)
        {
            if (_hostView == null)
            {
                return;
            }

            await _uiService.ClearStackAsync(ct);
            _hostView.SetBattleVisible(true);
        }

        /// <summary>
        /// 報酬ダイアログ表示
        /// </summary>
        public async UniTask<RewardDialogResult> ShowRewardAsync(BattleRewardSnapshot snapshot, CancellationToken ct, Func<RewardDialogActionType, BattleRewardSnapshot> onRewardClaimed = null)
        {
            await _uiService.ClearStackAsync(ct);
            _hostView?.ShowRewardBackdrop();

            return await ShowHostChromeModalAsync(
                () => _uiService.ShowDialogAsync<RewardDialog, RewardDialogResult>(
                    BattleDialogOpenParams.Cached(new BattleRewardDialogParam(snapshot, _localization, onRewardClaimed)), ct));
        }

        /// <summary>
        /// 補給所を表示して操作を待つ
        /// </summary>
        public async UniTask<RestShopDialogAction> ShowRestShopAsync(
            BattleRestShopSnapshot snapshot, CancellationToken ct, Func<BattleRestShopSnapshot> onRest = null)
        {
            BattleSupplyPage page = await ShowSupplyPageAsync(view => view.ShowStation(snapshot, _localization), ct);
            return await page.WaitForStationAsync(onRest, _localization, ct);
        }

        /// <summary>
        /// 結果ダイアログ表示
        /// </summary>
        public async UniTask ShowResultAsync(BattleResultSnapshot snapshot, CancellationToken ct)
        {
            await _uiService.ClearStackAsync(ct);
            if (_hostView != null)
            {
                _hostView.SetBattleVisible(false);
                _hostView.SetHostChromeInteractable(false);
                _hostView.ReleaseRunHud();
            }

            await _uiService.ShowDialogAsync<ResultDialog>(
                BattleDialogOpenParams.SingleUse(new BattleResultDialogParam(snapshot, _localization)),
                ct);
        }

        /// <summary>
        /// ショップの画面を保ったまま購入内容を確認する
        /// </summary>
        public async UniTask<ShopDialogResult> ShowShopAsync(
            BattleShopSnapshot snapshot, CancellationToken ct, Func<int, BattleShopSnapshot> onPurchase = null)
        {
            BattleSupplyPage page = await ShowSupplyPageAsync(view => view.ShowShop(snapshot, _localization), ct);
            while (true)
            {
                (ShopDialogResult result, BattleShopItemViewModel item) = await page.WaitForShopAsync(ct);
                if (item == null) return result;

                var param = new BattleShopDialogParam(item, snapshot.Gold, _localization);
                bool confirmed = await ShowHostChromeModalAsync(
                    () => _uiService.ShowDialogAsync<ShopDialog, bool>(BattleDialogOpenParams.SingleUse(param), ct));
                if (!confirmed) continue;
                if (onPurchase == null) return result;

                snapshot = onPurchase(item.SlotIndex);
                if (snapshot == null)
                {
                    result.PurchaseAlreadyApplied = true;
                    return result;
                }

                page.ShowShop(snapshot, _localization);
            }
        }

        /// <summary>
        /// 現在の補給所またはショップにカード選択を重ねる
        /// </summary>
        public async UniTask<CardSelectDialogResult> ShowCardSelectAsync(
            BattleCardSelectDialogParam param, CancellationToken ct, BattleSceneSnapshot snapshot = null)
        {
            if (_uiService.CurrentPage is not BattleSupplyPage && snapshot != null)
            {
                await ShowSupplyPageAsync(view =>
                {
                    if (param.Mode == CardSelectMode.Upgrade) view.ShowStation(snapshot.RestShop, _localization);
                    else view.ShowShop(snapshot.Shop, _localization);
                }, ct);
            }

            param.UseLocalization(_localization);
            return await ShowHostChromeModalAsync(
                () => _uiService.ShowDialogAsync<CardSelectDialog, CardSelectDialogResult>(
                    BattleDialogOpenParams.Cached(param), ct));
        }

        private async UniTask<BattleSupplyPage> ShowSupplyPageAsync(Action<BattleSupplyPage> apply, CancellationToken ct)
        {
            if (_uiService.CurrentPage is BattleSupplyPage current)
            {
                apply(current);
                return current;
            }

            _hostView?.SetBattleVisible(false);
            await _uiService.ClearStackAsync(ct);
            await _uiService.ShowPageAsync<BattleSupplyPage>(apply, ct);
            return _uiService.CurrentPage as BattleSupplyPage
                ?? throw new InvalidOperationException("補給ページを表示できませんでした");
        }

        /// <summary>
        /// イベントダイアログ表示
        /// </summary>
        public async UniTask<EventDialogResult> ShowEventAsync(BattleEventSnapshot snapshot, CancellationToken ct)
        {
            await _uiService.ClearStackAsync(ct);
            if (_hostView != null)
            {
                _hostView.SetBattleVisible(false);
            }

            return await _uiService.ShowDialogAsync<EventDialog, EventDialogResult>(
                BattleDialogOpenParams.SingleUse(new BattleEventDialogParam(snapshot, _localization)),
                ct);
        }

        /// <summary>
        /// カード選択ダイアログ表示
        /// </summary>
        public async UniTask<RuntimeRewardEntry> ShowCardPickAsync(BattleRewardSnapshot snapshot, CancellationToken ct)
        {
            return await ShowHostChromeModalAsync(
                () => _uiService.ShowDialogAsync<CardPickDialog, RuntimeRewardEntry>(
                    BattleDialogOpenParams.SingleUse(new BattleCardPickDialogParam(snapshot, _localization)),
                    ct));
        }

        /// <summary>
        /// 薬水交換ダイアログ表示
        /// </summary>
        public async UniTask<PotionReplaceDialogResult> ShowPotionReplaceAsync(BattlePotionReplaceSnapshot snapshot, CancellationToken ct)
        {
            return await ShowHostChromeModalAsync(
                () => _uiService.ShowDialogAsync<PotionReplaceDialog, PotionReplaceDialogResult>(
                    BattleDialogOpenParams.SingleUse(new BattlePotionReplaceDialogParam(snapshot)),
                    ct));
        }

        /// <summary>
        /// パイル確認ダイアログ表示
        /// </summary>
        public async UniTask ShowPileInspectAsync(BattlePileInspectSnapshot snapshot, CancellationToken ct)
        {
            if (_hostView != null)
            {
                _hostView.SetHostChromeInteractable(false);
                _hostView.SetRunHudBehindDialog(true);
            }

            try
            {
                bool deck = snapshot.PileType == Domain.BattlePileType.Deck;
                var param = new BattlePileInspectDialogParam(snapshot, _localization,
                    close => _hostView?.BindHudOverlay(close, () =>
                    {
                        _resumeDeck = deck;
                        close();
                    }, false, deck))
                {
                    ScrollPosition = deck && _resumeDeck ? _deckPosition : 1f
                };
                _resumeDeck = false;
                await _uiService.ShowDialogAsync<PileInspectDialog>(BattleDialogOpenParams.SingleUse(param), ct);
                _deckPosition = deck ? param.ScrollPosition : 1f;
            }
            finally
            {
                if (_hostView != null)
                {
                    _hostView.SetRunHudBehindDialog(false);
                    _hostView.SetHostChromeInteractable(true);
                }
            }
        }

        /// <summary>
        /// UI切り離し処理
        /// </summary>
        public void Dispose()
        {
            if (_hostView != null)
            {
                _hostView.SetBattleVisible(false);
                _hostView.SetHostChromeInteractable(true);
            }

            _hostView = null;
        }

        private async UniTask<TResult> ShowHostChromeModalAsync<TResult>(Func<UniTask<TResult>> showDialogAsync)
        {
            var supplyPage = _uiService.CurrentPage as BattleSupplyPage;
            supplyPage?.SetInputEnabled(false);
            if (_hostView != null)
            {
                _hostView.SetHostChromeInteractable(false);
            }

            try
            {
                return await showDialogAsync();
            }
            finally
            {
                if (supplyPage != null) supplyPage.SetInputEnabled(true);
                if (_hostView != null)
                {
                    _hostView.SetHostChromeInteractable(true);
                }
            }
        }
    }
}
