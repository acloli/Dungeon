using System.Collections.Generic;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Domain;

namespace Dungeon.Runtime.InGame.Battle.Services
{
    /// <summary>
    /// 所持レリックの効果による札の表示順を定義する
    /// </summary>
    public interface IBattleRelicPileOrderRule
    {
        bool AppliesTo(BattlePileType pileType, IReadOnlyList<RuntimeRelic> ownedRelics);
        int GetSortKey(RuntimeCard card, int sourceIndex);
    }
}
