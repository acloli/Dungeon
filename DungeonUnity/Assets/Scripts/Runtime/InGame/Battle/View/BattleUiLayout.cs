using UnityEngine;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 基準座標内の敵群と手札の配置計算
    /// </summary>
    public static class BattleUiLayout
    {
        public static Vector2 EnemyPosition(int count, int index, bool isBoss)
        {
            if (count <= 1) return new Vector2(735, isBoss ? 960 : 900);
            if (count == 2) return new Vector2(595 + index * 280, 900);
            if (count == 3) return new Vector2(495 + index * 240, 900);
            if (count == 4) return new Vector2(480 + index * 170, 900);
            int rows = Mathf.CeilToInt(count / 4f);
            int row = index / 4;
            int rowCount = Mathf.Min(4, count - row * 4);
            float x = rowCount == 1 ? 735 : Mathf.Lerp(480, 990, (index % 4) / (float)(rowCount - 1));
            return new Vector2(x, Mathf.Lerp(650, 1000, row / (float)Mathf.Max(1, rows - 1)));
        }

        public static Vector2 HandPosition(int count, int index)
        {
            if (count <= 1) return new Vector2(540, 1565);
            float t = index / (float)(count - 1);
            return new Vector2(Mathf.Lerp(166, 915, t), 1565 + Mathf.Abs(t - .5f) * 50);
        }
    }
}
