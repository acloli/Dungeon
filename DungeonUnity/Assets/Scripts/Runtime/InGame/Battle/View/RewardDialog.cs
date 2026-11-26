using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.InGame.Battle.Model;
using Game.MasterData.Generated;
using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 報酬ダイアログクラス
    /// </summary>
    public sealed class RewardDialog : UIDialogBase<RewardDialogResult>
    {
        [SerializeField] private RectTransform _rewardRoot;
        [SerializeField] private BattleOptionButtonView _rewardButtonTemplate;
        [SerializeField] private Button _continueButton;
        [SerializeField] private TFTextUGUI _heading;
        [SerializeField] private TFTextUGUI _continueLabel;
        [SerializeField] private Sprite _skipSprite;
        [SerializeField] private Sprite _nextSprite;
        [SerializeField] private Sprite _goldIcon;
        [SerializeField] private Sprite _cardIcon;
        [SerializeField] private Sprite _potionIcon;
        [SerializeField] private Sprite _prismIcon;
        [SerializeField] private BattlePresentationCatalog _presentationCatalog;
        [SerializeField] private ScrollRect _rewardScroll;

        private const string TitleLocalizationKey = "battle.reward.title";
        private const string GoldLocalizationKey = "battle.reward.gold";
        private const string CardLocalizationKey = "battle.reward.card";
        private const string SkipLocalizationKey = "battle.reward.skip";
        private const string NextLocalizationKey = "battle.reward.next";
        private const string PrismBlastPotionKey = "potion_prism_blast";
        private const string DefaultTitleLabel = "Battle Rewards";
        private const string DefaultSkipLabel = "Skip Rewards";
        private const string DefaultNextLabel = "Proceed";
        private const float TopScrollNormalizedPosition = 1f;

        private static readonly Color DefaultIconRim = new Color32(99, 87, 165, 255);
        private static readonly Color CardIconRim = new Color32(124, 105, 198, 255);
        private static readonly Color UncommonIconRim = new Color32(145, 200, 255, 255);
        private static readonly Color RareIconRim = new Color32(241, 207, 125, 255);
        private static readonly Color DefaultRowRim = new Color32(202, 191, 233, 255);
        private static readonly Color SelectionRowRim = new Color32(216, 197, 243, 255);
        private static readonly Color DefaultRowSurface = new Color32(242, 237, 250, 255);
        private static readonly Color SelectionRowSurface = new Color32(245, 238, 253, 255);
        private readonly List<BattleOptionButtonView> _rows = new();
        private BattleRewardDialogParam _param;
        private BattleRewardSnapshot _snapshot;
        private bool _submitted;

        protected override UniTask OnPreOpenAsync(object param, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            _param = param as BattleRewardDialogParam;
            _submitted = false;
            Refresh(_param?.Snapshot);
            WireButtons();
            return UniTask.CompletedTask;
        }

        protected override void OnClosed()
        {
            UnwireButtons();
            ClearRows();
            _snapshot = null;
        }

        private void Refresh(BattleRewardSnapshot snapshot)
        {
            _snapshot = snapshot;
            BuildRows();
            ApplyHeaderAndFooter();
            ResetRewardScroll();
        }

        private void BuildRows()
        {
            ClearRows();

            BattleRewardSnapshot snapshot = _snapshot;
            if (snapshot == null || _rewardRoot == null || _rewardButtonTemplate == null)
            {
                return;
            }

            _rewardButtonTemplate.gameObject.SetActive(false);

            if (snapshot.CanClaimGold)
            {
                string format = Localize(GoldLocalizationKey, BattleSceneConstants.RewardGoldFormat);
                AddRow(string.Format(format, snapshot.BattleGoldReward), RewardDialogActionType.ClaimGold, _goldIcon, DefaultIconRim);
            }
            if (snapshot.CanPickCard)
            {
                AddRow(Localize(CardLocalizationKey, BattleSceneConstants.PickCardLabel), RewardDialogActionType.PickCard, _cardIcon, CardIconRim);
            }
            if (snapshot.CanClaimPotion)
            {
                RuntimePotion potion = snapshot.PendingPotionReward;
                Sprite icon = _presentationCatalog?.FindArtwork(potion.ImageId);
                if (icon == null || icon == _presentationCatalog.MissingArtwork)
                {
                    icon = potion.Key == PrismBlastPotionKey ? _prismIcon : _potionIcon;
                }
                AddRow(potion.DisplayName, RewardDialogActionType.ClaimPotion, icon, RarityRim(potion.Rarity));
            }
            if (snapshot.CanClaimRelic)
            {
                RuntimeRelic relic = snapshot.PendingRelicReward;
                AddRow(relic.DisplayName, RewardDialogActionType.ClaimRelic,
                    _presentationCatalog?.FindArtwork(relic.ImageId), RarityRim(relic.Rarity));
            }
        }

        private void AddRow(string label, RewardDialogActionType action, Sprite icon, Color iconFrame)
        {
            BattleOptionButtonView row = Instantiate(_rewardButtonTemplate, _rewardRoot);
            bool opensSelection = action == RewardDialogActionType.PickCard;
            row.Configure(label, () => OnRowClicked(action));
            row.SetIcon(icon);
            row.SetDecoration(
                opensSelection ? SelectionRowRim : DefaultRowRim,
                opensSelection ? SelectionRowSurface : DefaultRowSurface,
                iconFrame, opensSelection);
            row.gameObject.SetActive(true);
            _rows.Add(row);
        }

        private void ApplyHeaderAndFooter()
        {
            bool hasRewards = _rows.Count > 0;
            if (_heading != null)
            {
                _heading.text = Localize(TitleLocalizationKey, DefaultTitleLabel);
            }
            if (_continueLabel != null)
            {
                _continueLabel.text = hasRewards
                    ? Localize(SkipLocalizationKey, DefaultSkipLabel)
                    : Localize(NextLocalizationKey, DefaultNextLabel);
            }
            if (_continueButton != null && _continueButton.targetGraphic is Image buttonImage)
            {
                buttonImage.sprite = hasRewards ? _skipSprite : _nextSprite;
            }
        }

        private void ResetRewardScroll()
        {
            if (_rewardScroll == null)
            {
                return;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_rewardRoot);
            bool overflows = _rewardRoot.rect.height > _rewardScroll.viewport.rect.height;
            _rewardScroll.StopMovement();
            _rewardRoot.anchoredPosition = Vector2.zero;
            _rewardScroll.enabled = overflows;
            _rewardScroll.verticalScrollbar.gameObject.SetActive(overflows);
            if (overflows)
            {
                _rewardScroll.verticalNormalizedPosition = TopScrollNormalizedPosition;
            }
        }

        private string Localize(string key, string fallback)
        {
            string value = _param?.Localization?.Get(key);
            return string.IsNullOrEmpty(value) || value == key ? fallback : value;
        }

        private static Color RarityRim(CardRarity rarity) => rarity switch
        {
            CardRarity.Uncommon => UncommonIconRim,
            CardRarity.Rare => RareIconRim,
            _ => DefaultIconRim
        };

        private void ClearRows()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                BattleOptionButtonView row = _rows[i];
                if (row == null) continue;
                row.Clear();
                row.gameObject.SetActive(false);
                if (Application.isPlaying)
                {
                    Destroy(row.gameObject);
                }
                else
                {
                    DestroyImmediate(row.gameObject);
                }
            }
            _rows.Clear();
        }

        private void WireButtons()
        {
            UnwireButtons();
            if (_continueButton != null)
                _continueButton.onClick.AddListener(OnContinueClicked);
        }

        private void UnwireButtons()
        {
            if (_continueButton != null)
                _continueButton.onClick.RemoveAllListeners();
        }

        private void OnRowClicked(RewardDialogActionType action)
        {
            if (_submitted)
            {
                return;
            }

            if (action != RewardDialogActionType.PickCard
                && action != RewardDialogActionType.Continue
                && _param?.OnRewardClaimed != null)
            {
                BattleRewardSnapshot refreshedSnapshot = _param.OnRewardClaimed.Invoke(action);
                if (refreshedSnapshot != null)
                {
                    Refresh(refreshedSnapshot);
                    return;
                }
            }

            Submit(action);
        }

        private void OnContinueClicked()
        {
            Submit(RewardDialogActionType.Continue);
        }

        private void Submit(RewardDialogActionType action)
        {
            if (_submitted)
            {
                return;
            }

            _submitted = true;
            CloseWithResult(new RewardDialogResult { Action = action });
        }
    }
}
