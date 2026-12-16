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
        private static readonly Color OwnedPotionColor = new Color32(206, 195, 231, 255);
        private static readonly Color SelectedPotionColor = new Color32(63, 55, 120, 255);
        private static readonly Color SelectedPotionBorder = new Color32(115, 221, 235, 255);
        private static readonly Color OfferedPotionColor = new Color32(221, 214, 238, 255);
        private static readonly Color InspectedOfferColor = new Color32(236, 231, 251, 255);

        [SerializeField] private Transform _ownedPotionRoot;
        [SerializeField] private MultiIconView _ownedPotionTemplate;
        [SerializeField] private MultiIconView _offeredPotionView;
        [SerializeField] private BattlePresentationCatalog _presentationCatalog;
        [SerializeField] private ScrollRect _ownedPotionScroll;
        [SerializeField] private GameObject _detailPanel;
        [SerializeField] private TFTextUGUI _detailText;
        [SerializeField] private Button _cancelButton;
        [SerializeField] private Button _confirmButton;

        private readonly List<MultiIconView> _ownedPotionViews = new List<MultiIconView>();
        private MultiIconViewModel _offeredPotion;
        private MultiIconView _selectedPotionView;
        private int _selectedPotionIndex;

        protected override UniTask OnPreOpenAsync(object param, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var snapshot = (param as BattlePotionReplaceDialogParam)?.Snapshot;
            _offeredPotion = BattleIconViewModelFactory.CreatePotion(snapshot?.PendingPotionOffer?.Potion);
            ResetSelection();
            BuildOwnedPotions(snapshot?.OwnedPotions);
            BindOfferedPotion();
            WireButtons();
            return UniTask.CompletedTask;
        }

        protected override void OnClosed()
        {
            UnwireButtons();
            ClearOwnedPotions();
            _offeredPotionView?.Clear();
            _offeredPotion = null;
            ResetSelection();
        }

        protected override void OnBackgroundClicked()
        {
            OnCancelClicked();
        }

        private void BuildOwnedPotions(IReadOnlyList<MultiIconViewModel> potions)
        {
            ClearOwnedPotions();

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
                potionView.Bind(potion, () => SelectOwnedPotion(potionIndex, potion, potionView));
                potionView.SetCompactLayout(true);
                potionView.SetArtSprite(_presentationCatalog?.FindItemArtwork(potion));
                SetOwnedPotionSelected(potionView, false);
                _ownedPotionViews.Add(potionView);
            }

            if (_ownedPotionScroll != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_ownedPotionScroll.content);
                _ownedPotionScroll.StopMovement();
                _ownedPotionScroll.horizontalNormalizedPosition = 0f;
            }
        }

        private void BindOfferedPotion()
        {
            if (_offeredPotionView == null)
            {
                return;
            }

            _offeredPotionView.Bind(_offeredPotion, InspectOfferedPotion);
            _offeredPotionView.SetCompactLayout(true);
            _offeredPotionView.SetArtSprite(_presentationCatalog?.FindItemArtwork(_offeredPotion));
            _offeredPotionView.SetFrameColor(OfferedPotionColor);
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
            _cancelButton?.onClick.AddListener(OnCancelClicked);
            _confirmButton?.onClick.AddListener(OnConfirmClicked);
        }

        private void UnwireButtons()
        {
            _cancelButton?.onClick.RemoveListener(OnCancelClicked);
            _confirmButton?.onClick.RemoveListener(OnConfirmClicked);
        }

        private void ResetSelection()
        {
            _selectedPotionView = null;
            _selectedPotionIndex = BattleSceneConstants.UnselectedCardIndex;
            _detailPanel?.SetActive(false);
            _detailText?.SetTextContent(string.Empty);
            if (_confirmButton != null)
            {
                _confirmButton.interactable = false;
            }
        }

        private void InspectOfferedPotion()
        {
            if (_offeredPotion == null)
            {
                return;
            }

            _offeredPotionView.SetFrameColor(InspectedOfferColor);
            ShowDetails(_offeredPotion);
        }

        private void SelectOwnedPotion(int index, MultiIconViewModel potion, MultiIconView view)
        {
            if (_selectedPotionView != null)
            {
                SetOwnedPotionSelected(_selectedPotionView, false);
            }

            _selectedPotionView = view;
            _selectedPotionIndex = index;
            SetOwnedPotionSelected(view, true);
            _offeredPotionView?.SetFrameColor(OfferedPotionColor);
            ShowDetails(potion);
            if (_confirmButton != null)
            {
                _confirmButton.interactable = _offeredPotion != null;
            }
        }

        private static void SetOwnedPotionSelected(MultiIconView view, bool selected)
        {
            if (view.TryGetComponent(out Image border))
            {
                border.color = selected ? SelectedPotionBorder : OwnedPotionColor;
            }

            view.SetFrameColor(selected ? SelectedPotionColor : OwnedPotionColor);
        }

        private float _detailTime;

        private void ShowDetails(MultiIconViewModel potion)
        {
            string name = $"<size=31><color=#403967>{potion.DisplayName}</color></size>";
            _detailText?.SetTextContent(string.IsNullOrEmpty(potion.Description) ? name : $"{name}  {potion.Description}");
            if (_detailPanel == null) return;
            _detailPanel.SetActive(true);
            _detailTime = 0;
            UpdateDetail();
        }

        private void Update()
        {
            if (_detailPanel == null || !_detailPanel.activeSelf || _detailTime >= .14f) return;
            _detailTime += Time.unscaledDeltaTime * RunTransition.Speed;
            UpdateDetail();
        }

        private void UpdateDetail()
        {
            if (!Application.isPlaying || RunTransition.Speed <= 0) _detailTime = .14f;
            float t = Mathf.Clamp01(_detailTime / .14f);
            _detailPanel.GetComponent<CanvasGroup>().alpha = 1 - (1 - t) * (1 - t);
        }

        private void OnConfirmClicked()
        {
            if (_selectedPotionView == null || _offeredPotion == null)
            {
                return;
            }

            CloseWithResult(new PotionReplaceDialogResult
            {
                IsCanceled = false,
                SelectedPotionIndex = _selectedPotionIndex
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
