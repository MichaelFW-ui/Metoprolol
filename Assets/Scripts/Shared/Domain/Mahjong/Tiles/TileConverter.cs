using System.Collections.Generic;
using System.Linq;

public static class TileConverter
{
    // 手牌 -> 136 编码索引列表
    public static List<int> To136Indices(List<Tile> tiles)
    {
        Dictionary<int, int> counter = new(); // key = 34 index, value = 使用次数

        List<int> result = new();
        foreach (var tile in tiles)
        {
            int baseIndex = tile.To34Index() * 4;
            if (!counter.ContainsKey(tile.To34Index())) counter[tile.To34Index()] = 0;
            int offset = tile.IsRed ? 3 : counter[tile.To34Index()];
            result.Add(baseIndex + offset);
            if (!tile.IsRed) counter[tile.To34Index()]++;
        }
        return result;
    }

    // 136 索引列表 -> Tile 列表
    public static List<Tile> From136Indices(List<int> indices)
    {
        return indices.Select(Tile.From136Index).ToList();
    }

    // 手牌 -> 34数组（每一项是数量），红牌信息单独处理
    public static int[] To34Counts(List<Tile> tiles, out bool hasAkaMan, out bool hasAkaPin, out bool hasAkaSou)
    {
        int[] counts = new int[34];
        hasAkaMan = hasAkaPin = hasAkaSou = false;

        foreach (var tile in tiles)
        {
            counts[tile.To34Index()]++;
            if (tile.IsRed)
            {
                if (tile.Type == 'm') hasAkaMan = true;
                if (tile.Type == 'p') hasAkaPin = true;
                if (tile.Type == 's') hasAkaSou = true;
            }
        }
        return counts;
    }

    // 34数组 -> Tile 列表（不含红牌）
    public static List<Tile> From34Counts(int[] counts, bool hasAkaMan, bool hasAkaPin, bool hasAkaSou)
    {
        List<Tile> result = new();
        for (int i = 0; i < 34; i++)
        {
            char type = "mpsz"[i / 9];
            int number = (i % 9) + 1;
            for (int j = 0; j < counts[i]; j++)
            {
                bool isRed = false;
                if (number == 5)
                {
                    if (type == 'm' && hasAkaMan && !result.Any(t => t.Type == 'm' && t.Number == 5 && t.IsRed)) isRed = true;
                    if (type == 'p' && hasAkaPin && !result.Any(t => t.Type == 'p' && t.Number == 5 && t.IsRed)) isRed = true;
                    if (type == 's' && hasAkaSou && !result.Any(t => t.Type == 's' && t.Number == 5 && t.IsRed)) isRed = true;
                }
                result.Add(new Tile(type, number, isRed));
            }
        }
        return result;
    }
}
