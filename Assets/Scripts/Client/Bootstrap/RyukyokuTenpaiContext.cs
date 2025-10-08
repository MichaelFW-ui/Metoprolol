#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Linq;

public sealed class RyukyokuTenpaiContext
{
    private readonly Tehai[] tehais = new Tehai[4];
    private readonly Tile[] tsumoTiles = new Tile[4];
    private readonly bool[][] waits = new bool[4][];

    public void Reset()
    {
        for (int i = 0; i < 4; i++)
        {
            tehais[i] = null;
            tsumoTiles[i] = null;
            waits[i] = null;
        }
    }

    public void UpdateSeat(int seat, IEnumerable<string> codes, string tsumoCode)
    {
        if (seat < 0 || seat >= tehais.Length)
        {
            return;
        }

        if (codes == null)
        {
            tehais[seat] = null;
            tsumoTiles[seat] = null;
            waits[seat] = null;
            return;
        }

        var tileList = codes.Select(code => new Tile(code)).ToList();
        Tile tsumo = null;
        if (!string.IsNullOrWhiteSpace(tsumoCode))
        {
            tsumo = new Tile(tsumoCode);
            int index = tileList.FindIndex(t => t.ToString() == tsumo.ToString());
            if (index >= 0)
            {
                tileList.RemoveAt(index);
            }
        }

        var baseTehai = new Tehai(tileList);
        tehais[seat] = baseTehai;
        tsumoTiles[seat] = tsumo;
        waits[seat] = ComputeWaits(baseTehai);
    }

    public Tehai GetTehaiClone(int seat)
    {
        if (seat < 0 || seat >= tehais.Length)
            return null;
        var source = tehais[seat];
        return source != null ? new Tehai(source.GetTiles()) : null;
    }

    public Tile GetTsumoTile(int seat)
    {
        if (seat < 0 || seat >= tsumoTiles.Length)
            return null;
        return tsumoTiles[seat];
    }

    public bool[] GetWaits(int seat)
    {
        if (seat < 0 || seat >= waits.Length)
            return null;
        var source = waits[seat];
        if (source == null)
            return null;
        var clone = new bool[source.Length];
        Array.Copy(source, clone, source.Length);
        return clone;
    }

    public bool ShouldLayForward(int seat)
    {
        if (seat < 0 || seat >= tehais.Length)
            return false;

        if (tsumoTiles[seat] != null)
            return true;

        var seatWaits = waits[seat];
        return seatWaits != null && seatWaits.Any(w => w);
    }

    private bool[] ComputeWaits(Tehai tehai)
    {
        var result = new bool[34];
        if (tehai == null)
            return result;

        var shanten = new Shanten().CalculateShanten(tehai);
        if (shanten != 0)
            return result;

        foreach (var tile in AgariCalculator.CalculateWaitsYakuNashiOK(tehai))
        {
            result[tile.To34Index()] = true;
        }
        return result;
    }
}
#endif
