using Dungeon.Runtime.SceneFlow;
using System;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.Services;
using Dungeon.Runtime.InGame.Battle.View;
using Dungeon.Runtime.InGame.Domain;
using Dungeon.Runtime.InGame.Save.Model;
using Dungeon.Runtime.InGame.Save.Services;
using UnityEngine;

namespace Dungeon.Runtime.InGame.Battle
{
    /// <summary>
    /// BattleSceneの表示仲介クラス
    /// </summary>
    public sealed class BattleScenePresenter
    {
        private readonly IBattleSceneFlowService _flowService;
        private readonly IBattleSceneQueryService _queryService;
        private readonly BattlePagePresenter _battlePagePresenter;
        private readonly IBattleSceneUiCoordinator _uiCoordinator;
        private readonly IRunSaveService _runSaveService;
        private readonly CancellationTokenSource _presenterCts = new CancellationTokenSource();

        private IBattleSceneHostView _view;
        private BattleSceneSnapshot _lastSnapshot;
        private Action _onResultBackClicked;
        private Action _onSaveQuitClicked;
        private enum Overlay { None, Map, Menu, Deck }
        private Overlay _battleOverlayRequest;
        private bool _inspectingDeck;
        private bool _browsing;
        private Overlay _nextPreview;
        private bool _menuOpen;
        private bool _isRendering;
        private bool _renderRequested;

        public BattleScenePresenter(
            IBattleSceneFlowService flowService,
            IBattleSceneQueryService queryService,
            BattlePagePresenter battlePagePresenter,
            IBattleSceneUiCoordinator uiCoordinator,
            IRunSaveService runSaveService = null)
        {
            _flowService = flowService;
            _queryService = queryService;
            _battlePagePresenter = battlePagePresenter;
            _uiCoordinator = uiCoordinator;
            _runSaveService = runSaveService;
        }

        /// <summary>
        /// View接続初期化
        /// </summary>
        public async UniTask InitializeAsync(IBattleSceneHostView view, int runProfileId, Action onResultBackClicked, CancellationToken ct, Action onSaveQuitClicked = null,
            BattleRunStartMode startMode = BattleRunStartMode.Automatic)
        {
            _view = view;
            _onResultBackClicked = onResultBackClicked;
            _onSaveQuitClicked = onSaveQuitClicked;

            _battlePagePresenter.Initialize(_view.BattlePageView, OnHandCardClicked, OnEnemyTargetClicked, OnEndTurnClicked, OnDrawPileClicked, OnDiscardPileClicked, OnExhaustPileClicked, OnHandCardInspected, OnHandCardPlayRequested, OnHandCardSelectionCanceled, OnBattleMapClicked, OnBattleMenuClicked);
            _view.SetSaveQuitVisible(false);
            _view.WireSaveQuitButton(OnSaveQuitClicked);
            _view.WireHostBackgroundClick(OnHostBackgroundClicked);
            await _uiCoordinator.InitializeAsync(view, ct);

            if (startMode == BattleRunStartMode.NewAdventure)
            {
                // 新規初期化のチェックポイント保存で旧冒険を置き換える
                _flowService.Initialize(runProfileId);
            }
            else if (_runSaveService != null && (startMode == BattleRunStartMode.ContinueAdventure || _runSaveService.HasSavedRun()))
            {
                RunSaveData saveData = await _runSaveService.LoadCurrentRunAsync(ct);
                if (saveData != null && saveData.IsValid &&
                    (startMode != BattleRunStartMode.ContinueAdventure || saveData.RunProfileId == runProfileId))
                {
                    _flowService.InitializeFromSave(saveData);
                }
                else
                {
                    if (startMode == BattleRunStartMode.ContinueAdventure)
                        throw new InvalidOperationException("再開できる冒険が見つかりません");
                    _runSaveService.DeleteSavedRun();
                    _flowService.Initialize(runProfileId);
                }
            }
            else
            {
                if (startMode == BattleRunStartMode.ContinueAdventure)
                    throw new InvalidOperationException("再開できる冒険が見つかりません");
                _flowService.Initialize(runProfileId);
            }

            await RenderAsync(ct);
        }

        internal void CancelPendingTransitions() => _presenterCts.Cancel();

        /// <summary>
        /// View切り離し処理
        /// </summary>
        public void Dispose()
        {
            _battlePagePresenter.Dispose();
            CancelPendingTransitions();
            if (_view != null)
            {
                _view.ReleaseRunHud();
                _view.UnwireSaveQuitButton();
                _view.ClearOwnedRelics();
                _view.SetOwnedRelicHint(string.Empty, BattleSceneConstants.UnselectedCardIndex);
                _view.ClearOwnedPotions();
                _view.SetOwnedPotionHint(string.Empty, BattleSceneConstants.UnselectedCardIndex);
                _view.SetOwnedPotionUseVisible(false, null);
                _view.UnwireHostBackgroundClick();
            }
            _uiCoordinator.Dispose();
            _lastSnapshot = null;
            _view = null;
            _onResultBackClicked = null;
            _onSaveQuitClicked = null;
        }

        /// <summary>
        /// マップ選択通知
        /// </summary>
        public void OnMapNodeClicked(int index)
        {
            _flowService.SelectMapNode(index);
            RequestRender();
        }

        private void OnReturnToRewardClicked()
        {
            _flowService.ReturnToReward();
            RequestRender();
        }

        /// <summary>
        /// 手札選択通知
        /// </summary>
        public void OnHandCardClicked(int index)
        {
            if (_lastSnapshot != null && _lastSnapshot.Combat.SelectedCardIndex == index &&
                !_flowService.DoesSelectedCardRequireEnemyTarget())
            {
                OnHandCardPlayRequested(index, BattleSceneConstants.UnselectedCardIndex);
                return;
            }
            _flowService.SelectHandCard(index);
            RequestRender();
        }

        /// <summary>
        /// ドラッグ開始時は使用を伴わず選択だけを更新する
        /// </summary>
        public void OnHandCardInspected(int index)
        {
            _flowService.SelectHandCard(index);
            RequestRender();
        }

        /// <summary>
        /// ドラッグまたは確認操作による手札使用通知
        /// </summary>
        public bool OnHandCardPlayRequested(int handIndex, int enemyIndex)
        {
            bool played = _flowService.TryPlayHandCard(handIndex, enemyIndex);
            RequestRender();
            return played;
        }

        /// <summary>
        /// 手札選択の取消通知
        /// </summary>
        public void OnHandCardSelectionCanceled()
        {
            _flowService.CancelHandCardSelection();
            RequestRender();
        }

        /// <summary>
        /// 敵対象クリック通知
        /// </summary>
        public void OnEnemyTargetClicked(int index)
        {
            _flowService.SelectEnemyTarget(index);
            if (_lastSnapshot != null && _lastSnapshot.Combat.SelectedCardIndex >= 0 &&
                _flowService.DoesSelectedCardRequireEnemyTarget())
                _flowService.TryPlayHandCard(_lastSnapshot.Combat.SelectedCardIndex, index);
            RequestRender();
        }

        /// <summary>
        /// 所持レリッククリック通知
        /// </summary>
        public void OnOwnedRelicClicked(int index)
        {
            _flowService.InspectOwnedRelic(index);
            RequestRender();
        }

        /// <summary>
        /// 所持薬水クリック通知
        /// </summary>
        public void OnOwnedPotionClicked(int index)
        {
            _flowService.InspectOwnedPotion(index);
            RequestRender();
        }

        /// <summary>
        /// 薬水使用通知
        /// </summary>
        public void OnUsePotionClicked()
        {
            if (_lastSnapshot == null || _lastSnapshot.HostChrome.SelectedOwnedPotionIndex < 0)
            {
                return;
            }

            _flowService.UsePotion(_lastSnapshot.HostChrome.SelectedOwnedPotionIndex);
            RequestRender();
        }

        /// <summary>
        /// ターン終了通知
        /// </summary>
        public void OnEndTurnClicked()
        {
            _flowService.EndTurn();
            RequestRender();
        }

        /// <summary>
        /// 山札確認通知
        /// </summary>
        public void OnDrawPileClicked()
        {
            _flowService.OpenPileInspect(BattlePileType.Draw);
            RequestRender();
        }

        /// <summary>
        /// 捨て札確認通知
        /// </summary>
        public void OnDiscardPileClicked()
        {
            _flowService.OpenPileInspect(BattlePileType.Discard);
            RequestRender();
        }

        /// <summary>
        /// 廃棄札確認通知
        /// </summary>
        public void OnExhaustPileClicked()
        {
            _flowService.OpenPileInspect(BattlePileType.Exhaust);
            RequestRender();
        }

        public void OnBattleMapClicked() => RequestBattleOverlay(Overlay.Map);
        public void OnBattleMenuClicked() => RequestBattleOverlay(Overlay.Menu);

        private void OnDeckClicked()
        {
            if (_lastSnapshot?.CurrentPage == BattleScenePage.Battle)
                RequestBattleOverlay(Overlay.Deck);
            else
                RequestPreview(Overlay.Deck);
        }

        private void OnSupplyMapClicked() => RequestPreview(Overlay.Map);

        // 補給ページの入力待ちを維持し、閉じてから次の閲覧画面へ切り替える
        private void RequestPreview(Overlay overlay)
        {
            if (_menuOpen || _lastSnapshot == null) return;
            _nextPreview = overlay;
            if (!_browsing) BrowseAsync(_presenterCts.Token).Forget();
        }

        private async UniTask BrowseAsync(CancellationToken ct)
        {
            _browsing = true;
            try
            {
                while (_nextPreview != Overlay.None)
                {
                    ct.ThrowIfCancellationRequested();
                    var next = _nextPreview;
                    _nextPreview = Overlay.None;
                    if (next == Overlay.Map) await _uiCoordinator.ShowBattleMapAsync(_lastSnapshot.Map, ct);
                    else await InspectDeckAsync(ct);
                }
            }
            finally
            {
                _browsing = false;
            }
        }

        private async UniTask InspectDeckAsync(CancellationToken ct)
        {
            _inspectingDeck = true;
            try
            {
                var cards = _flowService.GetDeckCards().ToArray();
                await _uiCoordinator.ShowPileInspectAsync(new BattlePileInspectSnapshot(BattlePileType.Deck, cards, true), ct);
            }
            finally
            {
                _inspectingDeck = false;
            }
        }

        private void RequestBattleOverlay(Overlay overlay)
        {
            if (_menuOpen || _lastSnapshot?.CurrentPage != BattleScenePage.Battle || _battleOverlayRequest != Overlay.None) return;
            _flowService.CancelHandCardSelection();
            _battleOverlayRequest = overlay;
            RequestRender();
        }

        /// <summary>
        /// 中断ボタン通知
        /// </summary>
        public void OnSaveQuitClicked()
        {
            if (_menuOpen || _browsing || _inspectingDeck || _lastSnapshot == null || _lastSnapshot.Map.CanReturnToReward) return;
            var page = _lastSnapshot.CurrentPage;
            if (page == BattleScenePage.Map || page == BattleScenePage.RestShop || page == BattleScenePage.Shop)
                OpenMenuAsync(_presenterCts.Token).Forget();
        }

        private async UniTask<bool> OpenMenuAsync(CancellationToken ct)
        {
            _menuOpen = true;
            try
            {
                var action = await _uiCoordinator.ShowBattleMenuAsync(ct);
                if (action == RunMenuAction.Resume) return false;
                await _flowService.ExitRunAsync(action, ct);
                _onSaveQuitClicked?.Invoke();
                return true;
            }
            finally
            {
                _menuOpen = false;
            }
        }

        /// <summary>
        /// Host空き領域クリック通知
        /// </summary>
        public void OnHostBackgroundClicked()
        {
            _flowService.ClearOwnedInspections();
            _flowService.CancelHandCardSelection();
            RequestRender();
        }

        private void RequestRender()
        {
            _renderRequested = true;
            if (_isRendering)
            {
                return;
            }

            RunRenderLoopAsync(_presenterCts.Token).Forget(Debug.LogException);
        }

        private async UniTask RunRenderLoopAsync(CancellationToken ct)
        {
            while (_renderRequested && !ct.IsCancellationRequested)
            {
                _renderRequested = false;
                _isRendering = true;
                try
                {
                    await RenderAsync(ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }
                finally
                {
                    _isRendering = false;
                }
            }
        }

        /// <summary>
        /// スナップショット反映処理
        /// </summary>
        private async UniTask RenderAsync(CancellationToken ct)
        {
            if (_view == null)
            {
                return;
            }

            BattleSceneSnapshot snapshot = _queryService.CreateSnapshot();
            _lastSnapshot = snapshot;
            if (snapshot.CurrentPage != BattleScenePage.Battle) _battlePagePresenter.Clear();
            RenderHostChrome(snapshot);

            if (await TryResolvePotionOfferAsync(snapshot, ct))
            {
                await RenderAsync(ct);
                return;
            }

            switch (snapshot.CurrentPage)
            {
                case BattleScenePage.Map:
                    Action onReturnToReward = snapshot.Map.CanReturnToReward ? OnReturnToRewardClicked : null;
                    await _uiCoordinator.ShowMapAsync(snapshot.Map, OnMapNodeClicked, ct, OnSaveQuitClicked, onReturnToReward);
                    break;
                case BattleScenePage.Battle:
                    await _uiCoordinator.ShowBattleAsync(ct);
                    _battlePagePresenter.Render(snapshot.Combat);
                    if (_battleOverlayRequest != Overlay.None)
                    {
                        var overlay = _battleOverlayRequest;
                        _battleOverlayRequest = Overlay.None;
                        if (overlay == Overlay.Deck) await InspectDeckAsync(ct);
                        else if (overlay == Overlay.Map) await _uiCoordinator.ShowBattleMapAsync(snapshot.Map, ct);
                        else if (await OpenMenuAsync(ct)) return;
                        _renderRequested = true;
                        break;
                    }

                    if (snapshot.PileInspect.IsOpen)
                    {
                        await _uiCoordinator.ShowPileInspectAsync(snapshot.PileInspect, ct);
                        _flowService.ClosePileInspect();
                        await RenderAsync(ct);
                        return;
                    }
                    break;
                case BattleScenePage.Reward:
                    await RenderRewardsAsync(snapshot, ct);
                    await RenderAsync(ct);
                    break;
                case BattleScenePage.RestShop:
                    RestShopDialogAction action = await _uiCoordinator.ShowRestShopAsync(snapshot.RestShop, ct, OnRestApplied);
                    ApplyRestShopAction(action);
                    await RenderAsync(ct);
                    break;
                case BattleScenePage.Shop:
                    ShopDialogResult shopResult = await _uiCoordinator.ShowShopAsync(snapshot.Shop, ct, OnShopItemPurchased);
                    ApplyShopAction(shopResult);
                    await RenderAsync(ct);
                    break;
                case BattleScenePage.CardSelect:
                    CardSelectMode cardSelectMode = _queryService.GetCardSelectMode();
                    BattleCardSelectDialogParam cardSelectParam = CreateCardSelectDialogParam(snapshot, cardSelectMode);
                    CardSelectDialogResult cardSelectResult = await _uiCoordinator.ShowCardSelectAsync(cardSelectParam, ct, snapshot);
                    if (cardSelectResult.IsCanceled)
                    {
                        _flowService.CancelCardSelect();
                    }
                    else if (!cardSelectResult.UpgradeAlreadyApplied)
                    {
                        _flowService.ConfirmCardSelect(cardSelectResult.SelectedCard);
                    }
                    await RenderAsync(ct);
                    break;
                case BattleScenePage.Treasure:
                    bool open = await _uiCoordinator.ShowTreasureAsync(ct);
                    _flowService.ResolveTreasure(open);
                    await RenderAsync(ct);
                    break;
                case BattleScenePage.Event:
                    EventDialogResult eventResult = await _uiCoordinator.ShowEventAsync(snapshot.Event, ct);
                    _flowService.SelectEventChoice(eventResult.ChoiceId);
                    await RenderAsync(ct);
                    break;
                case BattleScenePage.Result:
                    await _uiCoordinator.ShowResultAsync(snapshot.Result, ct);
                    _onResultBackClicked?.Invoke();
                    break;
            }
        }

        private async UniTask RenderRewardsAsync(BattleSceneSnapshot snapshot, CancellationToken ct)
        {
            while (snapshot.CurrentPage == BattleScenePage.Reward)
            {
                ct.ThrowIfCancellationRequested();
                RenderRewardBackdrop(snapshot);
                BattleRewardSnapshot reward = snapshot.Reward;
                RewardDialogResult result = await _uiCoordinator.ShowRewardAsync(reward, ct, OnRewardClaimed);
                switch (result.Action)
                {
                    case RewardDialogActionType.ClaimGold:
                    case RewardDialogActionType.ClaimRelic:
                        TryClaimReward(result.Action);
                        break;
                    case RewardDialogActionType.ClaimPotion:
                        if (_queryService.CreateSnapshot().PotionReplace.PendingPotionOffer == null)
                        {
                            TryClaimReward(result.Action);
                        }
                        break;
                    case RewardDialogActionType.PickCard:
                        RuntimeRewardEntry card = await _uiCoordinator.ShowCardPickAsync(
                            _queryService.CreateSnapshot().Reward, ct);
                        if (card != null)
                        {
                            _flowService.SelectReward(card);
                        }
                        break;
                    case RewardDialogActionType.Continue:
                        BattleRewardSnapshot latestReward = _queryService.CreateSnapshot().Reward;
                        if (latestReward.HasPendingRewards)
                        {
                            _flowService.OpenRewardMap();
                        }
                        else
                        {
                            _flowService.ContinueFromReward();
                        }
                        return;
                }

                snapshot = _queryService.CreateSnapshot();
                if (await TryResolvePotionOfferAsync(snapshot, ct))
                {
                    snapshot = _queryService.CreateSnapshot();
                }
            }
        }

        private BattleRewardSnapshot OnRewardClaimed(RewardDialogActionType action)
        {
            if (!TryClaimReward(action))
            {
                return null;
            }

            BattleSceneSnapshot snapshot = _queryService.CreateSnapshot();
            if (action == RewardDialogActionType.ClaimPotion && snapshot.PotionReplace.PendingPotionOffer != null)
            {
                return null;
            }

            RenderRewardBackdrop(snapshot);
            return snapshot.Reward;
        }

        private bool TryClaimReward(RewardDialogActionType action)
        {
            switch (action)
            {
                case RewardDialogActionType.ClaimGold:
                    _flowService.ClaimGold();
                    return true;
                case RewardDialogActionType.ClaimPotion:
                    _flowService.ClaimPotion();
                    return true;
                case RewardDialogActionType.ClaimRelic:
                    _flowService.ClaimRelic();
                    return true;
                default:
                    return false;
            }
        }

        private void RenderRewardBackdrop(BattleSceneSnapshot snapshot)
        {
            _lastSnapshot = snapshot;
            RenderHostChrome(snapshot);
            _battlePagePresenter.RenderBackdrop(snapshot.Combat);
        }

        private BattleRestShopSnapshot OnRestApplied()
        {
            int previousHp = _lastSnapshot.RunHud.Hp;
            _flowService.ApplyRest();
            BattleSceneSnapshot updated = _queryService.CreateSnapshot();
            _lastSnapshot = updated;
            _view.RenderRunHud(updated.RunHud, Math.Max(0, updated.RunHud.Hp - previousHp));
            return updated.RestShop;
        }

        private BattleShopSnapshot OnShopItemPurchased(int slotIndex)
        {
            _flowService.PurchaseShopItem(slotIndex);
            BattleSceneSnapshot updated = _queryService.CreateSnapshot();
            if (updated.PotionReplace.PendingPotionOffer != null)
            {
                return null;
            }

            _lastSnapshot = updated;
            RenderHostChrome(updated);
            return updated.Shop;
        }

        private BattleCardSelectDialogRefreshData OnUpgradeCardConfirmed(RuntimeCard card)
        {
            _flowService.ConfirmCardSelect(card);
            BattleSceneSnapshot snapshot = _queryService.CreateSnapshot();
            _lastSnapshot = snapshot;
            _view.RenderRunHud(snapshot.RunHud, 0);
            return new BattleCardSelectDialogRefreshData(
                _queryService.GetCardSelectCards(),
                _queryService.GetCardSelectPrices(),
                _queryService.GetCardSelectUpgradedCards(),
                snapshot.Shop.Gold,
                _queryService.GetCardSelectMessage(),
                snapshot.CurrentPage == BattleScenePage.RestShop && snapshot.RestShop.Upgraded);
        }

        private BattleCardSelectDialogParam CreateCardSelectDialogParam(BattleSceneSnapshot snapshot, CardSelectMode cardSelectMode)
        {
            return new BattleCardSelectDialogParam(
                snapshot.Shop.Gold,
                _queryService.GetCardSelectCards(),
                cardSelectMode,
                cardSelectMode == CardSelectMode.Upgrade,
                _queryService.GetCardSelectPrices(),
                _queryService.GetCardSelectUpgradedCards(),
                _queryService.GetCardSelectMessage(),
                cardSelectMode == CardSelectMode.Upgrade ? OnUpgradeCardConfirmed : null,
                snapshot.Shop.CardRemovalPrice);
        }

        private void RenderHostChrome(BattleSceneSnapshot snapshot)
        {
            _view.RenderRunHud(snapshot.RunHud, 0);
            bool battle = snapshot.CurrentPage == BattleScenePage.Battle;
            bool canInspect = battle || snapshot.CurrentPage == BattleScenePage.Map ||
                snapshot.CurrentPage == BattleScenePage.RestShop || snapshot.CurrentPage == BattleScenePage.Shop;
            bool supply = snapshot.CurrentPage == BattleScenePage.RestShop || snapshot.CurrentPage == BattleScenePage.Shop;
            _view.BindRunHud(battle ? OnBattleMapClicked : supply ? OnSupplyMapClicked : null, canInspect ? OnDeckClicked : null,
                battle ? OnBattleMenuClicked : canInspect && !snapshot.Map.CanReturnToReward ? OnSaveQuitClicked : null);
            BattleHostChromeSnapshot hostChrome = snapshot.HostChrome;
            _view.BuildOwnedRelics(hostChrome.OwnedRelics, OnOwnedRelicClicked);
            _view.SetOwnedRelicHint(hostChrome.OwnedRelicHintMessage, hostChrome.SelectedOwnedRelicIndex);

            _view.BuildOwnedPotions(hostChrome.OwnedPotions, hostChrome.PotionCapacity, OnOwnedPotionClicked);
            _view.SetOwnedPotionHint(hostChrome.OwnedPotionHintMessage, hostChrome.SelectedOwnedPotionIndex);
            _view.SetOwnedPotionUseVisible(hostChrome.CanUseSelectedPotion, OnUsePotionClicked);
        }

        private async UniTask<bool> TryResolvePotionOfferAsync(BattleSceneSnapshot snapshot, CancellationToken ct)
        {
            if (snapshot.PotionReplace.PendingPotionOffer != null)
            {
                PotionReplaceDialogResult result = await _uiCoordinator.ShowPotionReplaceAsync(snapshot.PotionReplace, ct);
                if (result.IsCanceled)
                {
                    _flowService.CancelPendingPotionReplace();
                }
                else
                {
                    _flowService.ReplaceOwnedPotion(result.SelectedPotionIndex);
                }

                return true;
            }

            return false;
        }

        /// <summary>
        /// ショップダイアログ結果適用
        /// </summary>
        private void ApplyShopAction(ShopDialogResult result)
        {
            switch (result.Action)
            {
                case ShopDialogActionType.Leave:
                    _flowService.LeaveShop();
                    break;
                case ShopDialogActionType.PurchaseItem:
                    if (!result.PurchaseAlreadyApplied)
                    {
                        _flowService.PurchaseShopItem(result.SlotIndex);
                    }
                    break;
                case ShopDialogActionType.PurchaseCardRemoval:
                    _flowService.OpenCardRemoval();
                    break;
            }
        }

        /// <summary>
        /// 補給ダイアログ結果適用
        /// </summary>
        private void ApplyRestShopAction(RestShopDialogAction action)
        {
            switch (action)
            {
                case RestShopDialogAction.Rest:
                    _flowService.ApplyRest();
                    break;
                case RestShopDialogAction.Upgrade:
                    _flowService.ApplyUpgrade();
                    break;
                case RestShopDialogAction.Shop:
                    _flowService.OpenShop();
                    break;
                case RestShopDialogAction.Continue:
                    _flowService.ContinueFromRestShop();
                    break;
            }
        }
    }
}
