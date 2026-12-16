using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.InGame.Battle.Model;
using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// イベントダイアログ
    /// イベントの本文と選択肢を表示する
    /// </summary>
    public sealed class EventDialog : UIDialogBase<EventDialogResult>
    {
        [SerializeField] private TFTextUGUI _titleText;
        [SerializeField] private TFTextUGUI _bodyText;
        [SerializeField] private Transform _choicesContainer;
        [SerializeField] private Button _choiceButtonTemplate;

        [SerializeField] private RectTransform _titleRibbon;
        [SerializeField] private BattlePresentationCatalog _catalog;
        [SerializeField] private Image _illustration;
        [SerializeField] private ScrollRect _storyScroll;
        [SerializeField] private ScrollRect _choiceScroll;

        private readonly List<Button> _choiceButtons = new List<Button>();
        private BattleEventDialogParam _param;

        protected override UniTask OnPreOpenAsync(object param, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            _param = param as BattleEventDialogParam;
            BuildView();
            return UniTask.CompletedTask;
        }

        protected override void OnClosed()
        {
            ClearChoiceButtons();
        }

        private void BuildView()
        {
            RuntimeEvent evt = _param?.Snapshot?.CurrentEvent;
            if (evt == null) return;

            _titleText.text = Localize(evt.TitleKey, evt.EventName);
            _bodyText.text = Localize(evt.DescriptionKey, evt.DescriptionKey);
            FitTitleRibbon();
            ApplyIllustration(evt.ImageId);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_storyScroll.content);
            _storyScroll.verticalNormalizedPosition = 1;
            BuildChoiceButtons(evt.Choices);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_choiceScroll.content);
            _choiceScroll.verticalNormalizedPosition = 1;
        }

        private void FitTitleRibbon()
        {
            float width = Mathf.Clamp(_titleText.GetPreferredValues(_titleText.text, 10000, 10000).x + 100, 355, 922);
            float height = Mathf.Clamp(_titleText.GetPreferredValues(_titleText.text, width - 80, 10000).y + 25, 91, 325);
            _titleRibbon.sizeDelta = new Vector2(width, height);
        }

        private void ApplyIllustration(string imageId)
        {
            Sprite art = _catalog.FindArtwork(imageId);
            bool hasArt = art != null && art != _catalog.MissingArtwork;
            _illustration.sprite = art;
            _illustration.gameObject.SetActive(hasArt);
            var story = (RectTransform)_storyScroll.transform;
            story.anchoredPosition = new Vector2(hasArt ? 362 : 122, story.anchoredPosition.y);
            story.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, hasArt ? 604 : 836);
        }

        private void BuildChoiceButtons(IReadOnlyList<RuntimeEventChoice> choices)
        {
            ClearChoiceButtons();

            if (_choicesContainer == null || _choiceButtonTemplate == null || choices == null)
            {
                return;
            }

            _choiceButtonTemplate.gameObject.SetActive(false);

            for (int i = 0; i < choices.Count; i++)
            {
                RuntimeEventChoice choice = choices[i];
                if (choice == null)
                {
                    continue;
                }

                Button btn = Instantiate(_choiceButtonTemplate, _choicesContainer);
                btn.gameObject.SetActive(true);

                TFTextUGUI label = btn.GetComponentInChildren<TFTextUGUI>();
                if (label != null)
                {
                    label.richText = true;
                    label.text = FormatChoice(choice.LocalizationKey);
                    float height = label.GetPreferredValues(label.text, 810, 10000).y + 36;
                    btn.GetComponent<LayoutElement>().preferredHeight = Mathf.Max(105, height);
                }

                int capturedChoiceId = choice.ChoiceId;
                btn.onClick.AddListener(() => OnChoiceClicked(capturedChoiceId));
                _choiceButtons.Add(btn);
            }
        }

        private void ClearChoiceButtons()
        {
            for (int i = 0; i < _choiceButtons.Count; i++)
            {
                Button btn = _choiceButtons[i];
                if (btn == null)
                {
                    continue;
                }

                btn.onClick.RemoveAllListeners();
                btn.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(btn.gameObject);
                else DestroyImmediate(btn.gameObject);
            }

            _choiceButtons.Clear();
        }

        private string Localize(string key, string fallback)
        {
            var localization = _param.Localization;
            return localization != null && localization.HasKey(key) ? localization.Get(key) : fallback;
        }

        // 一つの選択肢の中で利得と代償を個別に強調する
        public static string FormatChoice(string value)
        {
            return (value ?? string.Empty).Replace("<gain>", "<color=#167267>")
                .Replace("<loss>", "<color=#973E55>").Replace("</gain>", "</color>").Replace("</loss>", "</color>");
        }

        private void OnChoiceClicked(int choiceId)
        {
            CloseWithResult(new EventDialogResult
            {
                Action = EventDialogActionType.SelectChoice,
                ChoiceId = choiceId
            });
        }
    }
}
