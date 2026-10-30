using Dungeon.Runtime.Common.UI.MultiIcon;
using UnityEngine;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 戦闘手札用の共通CardIcon参照
    /// </summary>
    public sealed partial class BattleHandCard : MonoBehaviour
    {
        [SerializeField] private CardIconView _icon;
        public CardIconView Icon => _icon;
    }
}
