using TFramework.UI;
using UnityEngine;

namespace Dungeon.Runtime.Common.UI.MultiIcon
{
    /// <summary>
    /// カード用語の短い説明表示
    /// </summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "Dungeon.Runtime.OutGame.CardDetail.UI", "Dungeon.Runtime.OutGame.CardDetail", "KeywordTooltip")]
    public sealed class KeywordTooltip : MonoBehaviour
    {
        [SerializeField] private TFTextUGUI _titleText;
        [SerializeField] private TFTextUGUI _descriptionText;

        public TFTextUGUI TitleText => _titleText;
        public TFTextUGUI DescriptionText => _descriptionText;

        public void Bind(string title, string description, Color titleColor)
        {
            _titleText.text = title;
            _descriptionText.text = description;
            _titleText.color = titleColor;

            RectTransform titleRect = _titleText.rectTransform;
            RectTransform descriptionRect = _descriptionText.rectTransform;
            float extraWidth = Mathf.Clamp(_titleText.GetPreferredValues(title).x + 8f - titleRect.rect.width, 0f, 112f);
            titleRect.sizeDelta += Vector2.right * extraWidth;
            descriptionRect.anchoredPosition += Vector2.right * extraWidth;
            descriptionRect.sizeDelta -= Vector2.right * extraWidth;
        }
    }
}
