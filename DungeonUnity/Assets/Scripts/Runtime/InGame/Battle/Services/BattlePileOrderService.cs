using System;
using System.Collections.Generic;
using System.Linq;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Domain;

namespace Dungeon.Runtime.InGame.Battle.Services
{
    /// <summary>
    /// 戦闘中の札から閲覧用の並びを作る
    /// </summary>
    public sealed class BattlePileOrderService : IBattlePileOrderService
    {
        private readonly IReadOnlyList<IBattleRelicPileOrderRule> _relicRules;

        public BattlePileOrderService(IReadOnlyList<IBattleRelicPileOrderRule> relicRules = null)
        {
            _relicRules = relicRules ?? Array.Empty<IBattleRelicPileOrderRule>();
        }

        public IReadOnlyList<RuntimeCard> Order(BattlePileType pileType, IReadOnlyList<RuntimeCard> cards, BattleSceneState state)
        {
            if (cards == null || cards.Count == 0) return Array.Empty<RuntimeCard>();

            // 登録順で最初に適用できる効果を使い、同じキーの札は元の相対順を保つ
            var rule = _relicRules.FirstOrDefault(candidate => state != null && candidate.AppliesTo(pileType, state.OwnedRelics));
            return cards.Select((card, index) => (card, index))
                .Where(entry => entry.card != null)
                .OrderBy(entry => rule?.GetSortKey(entry.card, entry.index) ?? entry.card.Id)
                .Select(entry => entry.card)
                .ToArray();
        }
    }
}
