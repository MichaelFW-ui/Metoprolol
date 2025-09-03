using System.Collections.Generic;

public static class TileUtils
{
    public static List<Tile> CreateFullDeck()
    {
        List<Tile> deck = new();
        foreach (char type in new[] { 'm', 'p', 's' })
        {
            for (int n = 1; n <= 9; n++)
            {
                for (int i = 0; i < 4; i++)
                {
                    bool isRed = (n == 5 && i == 0); // 第0张是红
                    deck.Add(new Tile(type, n, isRed));
                }
            }
        }

        foreach (int z in new[] { 1, 2, 3, 4, 5, 6, 7 })
        {
            for (int i = 0; i < 4; i++)
            {
                deck.Add(new Tile('z', z));
            }
        }

        return deck;
    }

    public static void Shuffle<T>(List<T> list, System.Random rng)
    {
        int n = list.Count;
        while (n > 1)
        {
            int k = rng.Next(n--);
            (list[n], list[k]) = (list[k], list[n]);
        }
    }
}
