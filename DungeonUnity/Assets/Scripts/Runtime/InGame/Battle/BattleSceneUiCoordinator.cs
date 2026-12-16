using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.View;
using TFramework.UI;
using TFramework.Localization;
using Dungeon.Runtime.Common.UI.Controls;

namespace Dungeon.Runtime.InGame.Battle
{
    /// <summary>
    /// BattleScene UI遷移調整クラス
    /// </summary>
    public sealed class BattleSceneUiCoordinator : IBattleSceneUiCoordinator
    {
        private readonly IUIService _uiService;
        private readonly IAudioToggleService _audio;
        private readonly RunOverlayHost _overlays;
        private readonly ILocalizationService _localization;
        private IBattleSceneHostView _hostView;
        private float _deckPosition = 1f;
        private bool _resumeDeck;

        public BattleSceneUiCoordinator(IUIService uiService, ILocalizationService localization = null, IAudioToggleService audio = null,
            RunOverlayHost overlays = null)
        {
            _uiService = uiService;
            _audio = audio;
            _overlays = overlays;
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

            // 冒険中のメニューは共通ヘッダーから開き、ページ内の入口は重複させない
            BattleMapPageParam param = new BattleMapPageParam(snapshot, onMapNodeClicked, onReturnToReward,
                canTravelWithReturn: true, localization: _localization);
            if (_uiService.CurrentPage is MapPage currentMapPage)
            {
                currentMapPage.Apply(param);
                return;
            }

            var host = _hostView;
            if (_uiService.CurrentPage is BattleSupplyPage)
                await LeavePageAsync(ct);

            host.SetHostChromeInteractable(false);
            try
            {
                // イベントは既に暗転済みなので、戦闘背景が残る場合だけ暗幕を重ねる
                if (host.IsBattleVisible) await CoverTravelAsync(null, ct);
                host.SetBattleVisible(false);
                host.SetTravelShade(0);
                await _uiService.ShowPageAsync<MapPage>(param, ct);
            }
            finally
            {
                host.SetTravelShade(0);
                host.SetHostChromeInteractable(true);
            }
        }

        /// <summary>
        /// 戦闘状態を変更せず現在のマップを閲覧する
        /// </summary>
        public async UniTask ShowBattleMapAsync(BattleMapSnapshot snapshot, CancellationToken ct)
        {
            var supply = _uiService.CurrentPage as BattleSupplyPage;
            var host = _hostView;
            bool switchingToDeck = false;
            host.SetHostChromeInteractable(false);
            if (supply != null) supply.SetInputEnabled(false);
            try
            {
                switchingToDeck = await _overlays.WithOverlayAsync<MapPage, bool>(BattleUiAddressCatalog.MapPage,
                    async (page, group, shield, token) =>
                    {
                        var returned = new UniTaskCompletionSource<bool>();
                        IUIPageLifecycle lifecycle = page;
                        await lifecycle.OnInitializeAsync(token);
                        await lifecycle.OnPreOpenAsync(new BattleMapPageParam(snapshot, null,
                            () => returned.TrySetResult(false), localization: _localization), token);
                        var motion = page.CreatePreviewTransition();
                        host.BindHudOverlay(null, null, true, false);
                        await motion.PlayShowAsync(group, token);
                        lifecycle.OnOpened();
                        if (shield != null) shield.enabled = false;
                        if (supply == null) host.SetBattleVisible(false);
                        host.BindHudOverlay(() => returned.TrySetResult(false), () => returned.TrySetResult(true), true, false);
                        bool deck = await returned.Task.AttachExternalCancellation(token);
                        host.SetHostChromeInteractable(false);
                        if (shield != null) shield.enabled = true;
                        if (supply == null) host.SetBattleVisible(true);
                        await lifecycle.OnPreCloseAsync(token);
                        await motion.PlayHideAsync(group, token);
                        lifecycle.OnClosed();
                        return deck;
                    }, page => ((IUIPageLifecycle)page).OnTerminate(), ct);
            }
            finally
            {
                if (!switchingToDeck) _resumeDeck = false;
                if (supply != null) supply.SetInputEnabled(true);
                if (!ct.IsCancellationRequested && _hostView != null)
                    host.SetHostChromeInteractable(true);
            }
        }

        /// <summary>
        /// 元のページを保持したまま冒険メニューを開く
        /// </summary>
        public async UniTask<RunMenuAction> ShowBattleMenuAsync(CancellationToken ct)
        {
            _hostView.SetRunHudBehindDialog(true, false);
            try
            {
                var param = new RunMenuParam(_localization, _audio.MusicEnabled, _audio.SoundEnabled,
                    _audio.SetMusic, _audio.SetSound);
                return await ShowHostChromeModalAsync(() => _overlays.ShowDialogAsync<RunMenuDialog, RunMenuAction>(
                    BattleUiAddressCatalog.RunMenuDialog, param, dialog => dialog.CreateTransition(),
                    (dialog, token) => dialog.WaitForResultAsync(token), ct));
            }
            finally
            {
                _hostView?.SetRunHudBehindDialog(false);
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

            bool entering = _uiService.CurrentPage is MapPage;
            await LeavePageAsync(ct);
            _hostView.SetBattleVisible(true);
            if (entering && _hostView.BattlePageView is BattlePageView battle)
                battle.PlayEntrance();
        }

        /// <summary>
        /// 報酬ダイアログ表示
        /// </summary>
        public async UniTask<RewardDialogResult> ShowRewardAsync(BattleRewardSnapshot snapshot, CancellationToken ct, Func<RewardDialogActionType, BattleRewardSnapshot> onRewardClaimed = null)
        {
            await LeavePageAsync(ct);
            if (snapshot.IsTreasure) _hostView?.SetBattleVisible(false);
            else _hostView?.ShowRewardBackdrop();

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
            await LeavePageAsync(ct);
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
                    () => _uiService.ShowDialogAsync<ShopDialog, bool>(BattleDialogOpenParams.SingleUse(param), ct), ct);
                if (!confirmed) continue;
                if (onPurchase == null) return result;

                snapshot = onPurchase(item.SlotIndex);
                if (snapshot == null)
                {
                    result.PurchaseAlreadyApplied = true;
                    return result;
                }

                page.ShowShop(snapshot, _localization, item.SlotIndex);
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
                    BattleDialogOpenParams.Cached(param), ct), ct);
        }

        private async UniTask LeavePageAsync(CancellationToken ct)
        {
            var page = _uiService.CurrentPage;
            if (!UnityEngine.Application.isPlaying || (page is not MapPage && page is not BattleSupplyPage))
            {
                await _uiService.ClearStackAsync(ct);
                return;
            }

            var destination = (page as MapPage)?.TakeDestination();
            var group = page.CanvasGroup;
            bool wasInteractive = group.interactable;
            group.interactable = false;
            _hostView?.SetHostChromeInteractable(false);
            try
            {
                await CoverTravelAsync(destination, ct);
                // 暗幕と同じ色の背景に引き継ぎ、次の画面が準備できるまで維持する
                _hostView?.SetBattleVisible(false);
                await _uiService.ClearStackAsync(ct);
            }
            finally
            {
                if (destination != null) destination.HighlightDestination(0);
                if (group != null && group.gameObject.activeInHierarchy) group.interactable = wasInteractive;
                _hostView?.SetTravelShade(0);
                _hostView?.SetHostChromeInteractable(true);
            }
        }

        private UniTask CoverTravelAsync(MapNodeMarker destination, CancellationToken ct)
        {
            float delay = destination != null ? .08f : 0;
            float duration = delay + .15f;
            return RunTransition.AnimateAsync(duration, progress =>
            {
                float elapsed = progress * duration;
                if (destination != null)
                    destination.HighlightDestination(UnityEngine.Mathf.SmoothStep(0, 1, elapsed / .1f));
                _hostView?.SetTravelShade(UnityEngine.Mathf.SmoothStep(0, 1, (elapsed - delay) / .15f));
            }, ct);
        }

        private async UniTask<BattleSupplyPage> ShowSupplyPageAsync(Action<BattleSupplyPage> apply, CancellationToken ct)
        {
            if (_uiService.CurrentPage is BattleSupplyPage current)
            {
                _hostView?.SetHostChromeInteractable(false);
                try
                {
                    await current.SwitchContentAsync(apply, ct);
                    return current;
                }
                finally
                {
                    if (!ct.IsCancellationRequested) _hostView?.SetHostChromeInteractable(true);
                }
            }

            _hostView?.SetBattleVisible(false);
            await LeavePageAsync(ct);
            await _uiService.ShowPageAsync<BattleSupplyPage>(apply, ct);
            return _uiService.CurrentPage as BattleSupplyPage
                ?? throw new InvalidOperationException("補給ページを表示できませんでした");
        }

        /// <summary>
        /// 宝箱ダイアログ表示
        /// </summary>
        public async UniTask<bool> ShowTreasureAsync(CancellationToken ct)
        {
            await LeavePageAsync(ct);
            _hostView?.SetBattleVisible(false);
            return await ShowHostChromeModalAsync(
                () => _uiService.ShowDialogAsync<TreasureDialog, bool>(
                    BattleDialogOpenParams.SingleUse(_localization), ct), ct);
        }

        /// <summary>
        /// イベントダイアログ表示
        /// </summary>
        public async UniTask<EventDialogResult> ShowEventAsync(BattleEventSnapshot snapshot, CancellationToken ct)
        {
            await LeavePageAsync(ct);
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
                await _overlays.ShowDialogAsync<PileInspectDialog, bool>(BattleUiAddressCatalog.PileInspectDialog,
                    param, dialog =>
                    {
                        _hostView?.BindHudOverlay(null, null, false, deck);
                        return dialog.CreateTransition();
                    }, async (dialog, token) =>
                    {
                        await dialog.WaitUntilClosedAsync(token);
                        _hostView?.SetHostChromeInteractable(false);
                        return true;
                    }, ct);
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

        private async UniTask<TResult> ShowHostChromeModalAsync<TResult>(
            Func<UniTask<TResult>> showDialogAsync, CancellationToken? hideSupplyContent = null)
        {
            var supplyPage = _uiService.CurrentPage as BattleSupplyPage;
            supplyPage?.SetInputEnabled(false);
            if (_hostView != null)
            {
                _hostView.SetHostChromeInteractable(false);
            }

            try
            {
                if (supplyPage != null && hideSupplyContent.HasValue)
                    return await supplyPage.WithContentHiddenAsync(showDialogAsync, hideSupplyContent.Value);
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
