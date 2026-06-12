#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 负责渲染和牌结算面板。
/// </summary>
public sealed class SeisanPanelPresenter
{
    private SeisanPanelView view;
    private Action onConfirmCallback;

    public void BindView(SeisanPanelView target)
    {
        if (view != null)
        {
            view.Confirmed -= HandleConfirmed;
        }

        view = target;
        onConfirmCallback = null;

        if (view != null)
        {
            view.Hide();
            view.Confirmed += HandleConfirmed;
        }
    }

    public void Hide()
    {
        view?.Hide();
        onConfirmCallback = null;
    }

    public bool Show(RoundSettlementContext context, int horaIndex)
    {
        if (view == null || context == null)
        {
            return false;
        }

        var snapshots = context.HoraSnapshots;
        if (snapshots == null || horaIndex < 0 || horaIndex >= snapshots.Count)
        {
            return false;
        }

        var snapshot = snapshots[horaIndex];
        var hora = snapshot.Raw;
        if (hora == null)
        {
            return false;
        }

        var player = context.GetPlayer(snapshot.UiSeat);
        if (player == null)
        {
            return false;
        }

        var mainHandCodes = ExtractTehaiCodes(hora.tehai);
        var fuuroCodes = ExtractFuuroCodes(hora.fuuro);
        var winningTile = hora.winningTile;

        var doraList = new List<string>();
        if (!string.IsNullOrWhiteSpace(context.CurrentStartKyoku?.dora_marker))
        {
            doraList.Add(context.CurrentStartKyoku.dora_marker);
        }

        var uraDoraList = hora.ura_markers ?? new List<string>();

        var yakuResult = hora.yaku.Decompress();
        var yakuInfos = BuildYakuInfos(yakuResult);
        int points = CalculateHandPoints(hora, yakuResult, context);
        int fu = yakuResult?.Fu ?? 0;
        int han = yakuResult?.Han ?? 0;
        string slogan = BuildSlogan(points, han, yakuResult);

        view.Show(
            mainHandCodes,
            fuuroCodes,
            winningTile,
            doraList,
            uraDoraList,
            slogan,
            points,
            fu,
            han,
            yakuInfos);

        return true;
    }

    public void SetOnConfirmCallback(Action callback)
    {
        onConfirmCallback = callback;
    }

    public bool HasConfirmButton => view != null && view.HasConfirmButton;

    private void HandleConfirmed()
    {
        var callback = onConfirmCallback;
        onConfirmCallback = null;
        callback?.Invoke();
    }

    private static List<string> ExtractTehaiCodes(string tehai)
    {
        if (string.IsNullOrWhiteSpace(tehai))
        {
            return new List<string>();
        }

        var tiles = new Tehai(tehai).GetTiles();
        return tiles.Select(t => t.ToString()).ToList();
    }

    private static List<string> ExtractFuuroCodes(string fuuro)
    {
        if (string.IsNullOrWhiteSpace(fuuro))
        {
            return new List<string>();
        }

        var list = new List<string>();
        for (int i = 0; i + 1 < fuuro.Length; i += 2)
        {
            list.Add(fuuro.Substring(i, 2));
        }
        return list;
    }

    private static List<(string name, int hanValue, bool isYakuman)> BuildYakuInfos(AgariYakuAndDoraResult result)
    {
        var list = new List<(string name, int hanValue, bool isYakuman)>();
        if (result == null)
        {
            return list;
        }

        foreach (var (name, hanValue) in result.GetHanBreakdown())
        {
            bool isYakuman = hanValue >= 13;
            list.Add((name, hanValue, isYakuman));
        }

        return list;
    }

    private static int CalculateHandPoints(
        HoraEvent hora,
        AgariYakuAndDoraResult yakuResult,
        RoundSettlementContext context)
    {
        if (hora == null || yakuResult == null)
        {
            return 0;
        }

        bool isOya = context?.CurrentStartKyoku != null && hora.actor == context.CurrentStartKyoku.oya;
        bool isTsumo = hora.actor == hora.target;
        int yakumanCount = CountYakuman(yakuResult);

        AgariPoint point;
        if (yakumanCount > 0)
        {
            point = AgariPoint.Yakuman(isOya, yakumanCount);
        }
        else
        {
            try
            {
                point = AgariPoint.Calc(isOya, yakuResult.Fu, yakuResult.Han);
            }
            catch (ArgumentException)
            {
                return 0;
            }
        }

        return isTsumo ? point.TsumoTotal(isOya) : point.Ron;
    }

    private static int CountYakuman(AgariYakuAndDoraResult result)
    {
        if (result == null)
        {
            return 0;
        }

        int count = 0;
        if (result.Tenhou) count++;
        if (result.Chiihou) count++;
        if (result.Renhou) count++;
        if (result.Ryuuiisou) count++;
        if (result.Daisangen) count++;
        if (result.Suuankou) count++;
        if (result.Chinroutou) count++;
        if (result.KokushiMusou) count++;
        if (result.ChuurenPoutou) count++;
        if (result.Tsuiisou) count++;
        if (result.Shousuushii) count++;
        if (result.Suukantsu) count++;
        if (result.SuuankouTanki) count += 2;
        if (result.Daisuushii) count += 2;
        if (result.JunseiChuuren) count += 2;
        if (result.Kokushi13) count += 2;
        return count;
    }

    private static string BuildSlogan(int points, int han, AgariYakuAndDoraResult result)
    {
        if (result == null)
        {
            return string.Empty;
        }

        if (result.Daisuushii || result.SuuankouTanki || result.JunseiChuuren || result.Kokushi13)
        {
            return "双倍役满";
        }

        if (result.Daisangen || result.Suuankou || result.Tenhou ||
            result.Chiihou || result.Tsuiisou || result.Chinroutou || result.Ryuuiisou ||
            result.KokushiMusou || result.ChuurenPoutou || result.Suukantsu || result.Shousuushii)
        {
            return "役满";
        }

        if (han >= 11)
        {
            return "三倍满";
        }

        if (han >= 8)
        {
            return "倍满";
        }

        if (han >= 6)
        {
            return "跳满";
        }

        if (han >= 5)
        {
            return "满贯";
        }

        // 小牌不需要Slogan。你不要乱改。
        return "";
    }
}
#endif
