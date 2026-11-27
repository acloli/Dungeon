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
    }
}
