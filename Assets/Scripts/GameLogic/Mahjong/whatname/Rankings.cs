using System;
using System.Linq;

public struct Rankings
{
    public byte[] playerByRank;
    public byte[] rankByPlayer;

    public Rankings(int[] scores)
    {
        playerByRank = new byte[] { 0, 1, 2, 3 };
        playerByRank = playerByRank.OrderBy(i => -scores[i]).ToArray();

        rankByPlayer = new byte[4];
        for (int rank = 0; rank < 4; rank++)
        {
            byte id = playerByRank[rank];
            rankByPlayer[id] = (byte)rank;
        }
    }
} // end of Rankings
