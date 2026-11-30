using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.Services;
using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 薬水交換ダイアログクラス
    /// </summary>
    public sealed class PotionReplaceDialog : UIDialogBase<PotionReplaceDialogResult>
    {
        [SerializeField] private Transform _ownedPotionRoot;
        [SerializeField] private MultiIconView _ownedPotionTemplate;
        [SerializeField] private MultiIconView _offeredPotionView;
        [SerializeField] private BattlePresentationCatalog _presentationCatalog;
        [SerializeField] private Button _cancelButton;

        private readonly List<MultiIconView> _ownedPotionViews = new List<MultiIconView>();
        private BattlePotionReplaceDialogParam _param;

        protected override UniTask OnPreOpenAsync(object param, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            _param = param as BattlePotionReplaceDialogParam;
            WireButtons();
            BuildOwnedPotions();
            BindOfferedPotion();
            return UniTask.CompletedTask;
        }

        protected override void OnClosed()
        {
            UnwireButtons();
            ClearOwnedPotions();
            if (_offeredPotionView != null)
            {
                _offeredPotionView.Clear();
            }
        }

        private void BuildOwnedPotions()
        {
            ClearOwnedPotions();

            IReadOnlyList<MultiIconViewModel> potions = _param?.Snapshot?.OwnedPotions;
            if (_ownedPotionRoot == null || _ownedPotionTemplate == null || potions == null)
            {
                return;
            }

            _ownedPotionTemplate.gameObject.SetActive(false);
            for (int i = 0; i < potions.Count; i++)
            {
                MultiIconViewModel potion = potions[i];
                if (potion == null)
                {
                    continue;
                }

                int potionIndex = i;
                MultiIconView potionView = Instantiate(_ownedPotionTemplate, _ownedPotionRoot);
                potionView.gameObject.SetActive(true);
                potionView.Bind(potion, () => OnPotionClicked(potionIndex));
                potionView.SetArtSprite(_presentationCatalog?.FindItemArtwork(potion));
                _ownedPotionViews.Add(potionView);
            }
        }

        private void BindOfferedPotion()
        {
            MultiIconViewModel offeredPotion = _param?.Snapshot?.PendingPotionOffer?.Potion == null
                ? null
                : BattleIconViewModelFactory.CreatePotion(_param.Snapshot.PendingPotionOffer.Potion);
            _offeredPotionView?.Bind(offeredPotion, null);
            _offeredPotionView?.SetArtSprite(_presentationCatalog?.FindItemArtwork(offeredPotion));
        }

        private void ClearOwnedPotions()
        {
            for (int i = 0; i < _ownedPotionViews.Count; i++)
            {
                MultiIconView potionView = _ownedPotionViews[i];
                if (potionView == null)
                {
                    continue;
                }

                potionView.Clear();
                potionView.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(potionView.gameObject);
                else DestroyImmediate(potionView.gameObject);
            }

            _ownedPotionViews.Clear();
        }

        private void WireButtons()
        {
            UnwireButtons();
            if (_cancelButton != null)
            {
                _cancelButton.onClick.AddListener(OnCancelClicked);
            }
        }

        private void UnwireButtons()
        {
            if (_cancelButton != null)
            {
                _cancelButton.onClick.RemoveAllListeners();
            }
        }

        private void OnPotionClicked(int potionIndex)
        {
            CloseWithResult(new PotionReplaceDialogResult
            {
                IsCanceled = false,
                SelectedPotionIndex = potionIndex
            });
        }

        private void OnCancelClicked()
        {
            CloseWithResult(new PotionReplaceDialogResult
            {
                IsCanceled = true,
                SelectedPotionIndex = BattleSceneConstants.UnselectedCardIndex
            });
        }
    }
}
