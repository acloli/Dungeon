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
            float offset = HandOffset(count, index);
            return new Vector2(540 + offset, 1565 + 27 * Mathf.Pow(offset / 360f, 2));
        }

        public static float HandAngle(int count, int index) => -5 * HandOffset(count, index) / 360f;

        private static float HandOffset(int count, int index)
        {
            if (count <= 1) return 0;
            float spacing = Mathf.Min(180, 748f / (count - 1));
            return (index - (count - 1) * .5f) * spacing;
        }
    }
}
