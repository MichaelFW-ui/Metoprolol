#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 负责手牌相关的UI状态与听牌提示。
/// </summary>
public sealed class MatchHandPresenter
{
    private readonly PlayerState playerState;
    private readonly MatchRiichiContext riichiContext;

    private PlayerTehaiUIView tehaiView;
    private PlayerTehaiTenpaiPresenter tenpaiPresenter;

    public MatchHandPresenter(PlayerState state, MatchRiichiContext context)
    {
        playerState = state ?? throw new ArgumentNullException(nameof(state));
        riichiContext = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void BindViews(PlayerTehaiUIView tehai, PlayerTehaiTenpaiPresenter tenpai)
    {
        tehaiView = tehai;
        tenpaiPresenter = tenpai;
    }

    public bool TryScheduleAfterAnimation(Action resume)
    {
        if (tehaiView == null || tehaiView.IsAnimationDone || resume == null)
        {
            return false;
        }

        tehaiView.RunAfterAnimation(resume);
        return true;
    }

/// <summary>
/// CRITICAL: 目前整套逻辑都是错的。需要重新考虑。 
/// </summary>
/// <param name="lastCans"></param>
/// <returns></returns>
    public IReadOnlyList<ButtonActionOption> BuildHandOptions(ActionCandidate lastCans)
    {
        if (lastCans == null)
        {
            return Array.Empty<ButtonActionOption>();
        }

        var results = new List<ButtonActionOption>();

        if (lastCans.canDiscard)
        {
            if (riichiContext.InRiichiState)
            {
                if (lastCans.canTsumoAgari)
                {
                    results.Add(new ButtonActionOption
                    {
                        type = ButtonType.Tsumo,
                        candidateTiles = new List<List<Tile>>()
                    });
                    SetHandInteraction(TileInteractable.InteractionState.HoverOnly);
                    ApplyTenpaiMapping(true);
                }
            }
            else
            {
                SetHandInteraction(TileInteractable.InteractionState.Active);
                if (playerState.shanten == 0 || (playerState.shanten == 1 && playerState.nextShantenDiscards.Any(x => x)))
                // if (playerState.shanten == 0 && playerState.nextShantenDiscards != null && playerState.nextShantenDiscards.Any())
                {
                    ApplyTenpaiMapping(false);
                }
            }
        }
        else
        {
            SetHandInteraction(TileInteractable.InteractionState.HoverOnly);
        }

        return results;
    }

    public void HandleRiichiButtonClicked()
    {
        ApplyTenpaiMapping(true, setRiichi: true);
    }

    public bool TryHandleCancelAfterRiichi()
    {
        if (playerState.shanten != 0)
        {
            return false;
        }

        if (playerState.nextShantenDiscards == null || !playerState.nextShantenDiscards.Any())
        {
            return false;
        }

        ApplyTenpaiMapping(false);
        return true;
    }

    public void ClearTenpaiInformation()
    {
        tenpaiPresenter?.ClearTenpaiInformation();
    }

    private void ApplyTenpaiMapping(bool riichi, bool setRiichi = false)
    {
        if (tenpaiPresenter == null)
        {
            return;
        }

        var mapping = BuildMenzenTenpaiInfo(playerState.nextShantenDiscards, riichi);
        tenpaiPresenter.SetTenpaiInformation(mapping);
        if (setRiichi)
        {
            tenpaiPresenter.SetRiichi();
        }
        else
        {
            tenpaiPresenter.UnsetRiichi();
        }
    }

    private Dictionary<Tile, PlayerTehaiTenpaiPresenter.TenpaiInfo> BuildMenzenTenpaiInfo(bool[] nextShantenDiscards, bool riichi)
    {
        var tenpaiMapping = new Dictionary<Tile, PlayerTehaiTenpaiPresenter.TenpaiInfo>();
        if (nextShantenDiscards == null)
        {
            return tenpaiMapping;
        }

        var shanten = new Shanten();
        for (int tid = 0; tid < Math.Min(nextShantenDiscards.Length, 34); ++tid)
        {
            if (!nextShantenDiscards[tid])
            {
                continue;
            }

            var baseTile = Tile.From34Index(tid);
            if (!baseTile.CanAka())
            {
                if (TryCreateTenpaiInfo(baseTile, tid, riichi, shanten, out var info))
                {
                    tenpaiMapping[baseTile] = info;
                }
            }
            else
            {
                if (playerState.tehai.Contains(baseTile))
                {
                    if (TryCreateTenpaiInfo(baseTile, tid, riichi, shanten, out var info))
                    {
                        tenpaiMapping[baseTile] = info;
                    }
                }

                var aka = baseTile.Akaize();
                if (playerState.tehai.Contains(aka))
                {
                    if (TryCreateTenpaiInfo(aka, tid, riichi, shanten, out var info))
                    {
                        tenpaiMapping[aka] = info;
                    }
                }
            }
        }

        return tenpaiMapping;
    }

    private bool TryCreateTenpaiInfo(Tile discardTile, int discard34Index, bool riichi, Shanten shanten, out PlayerTehaiTenpaiPresenter.TenpaiInfo info)
    {
        info = default;
        if (discardTile == null || shanten == null)
        {
            return false;
        }

        var newTehai = playerState.tehai - discardTile;
        // var tenpais = shanten.CalculateNextShantenNeeds(newTehai);
        var tenpais = AgariCalculator.CalculateWaitsYakuNashiOK(newTehai).Select(t => t.To34Index());
        if (tenpais == null)
        {
            return false;
        }

        var candidates = new List<TenpaiListView.TenpaiCandidate>();
        bool furiten = false;
        foreach (var waitIndex in tenpais)
        {
            var waitTile = Tile.From34Index(waitIndex);
            candidates.Add(new TenpaiListView.TenpaiCandidate(
                waitTile,
                4 - playerState.tilesSeen[waitIndex],
                riichi || playerState.CanDiscardAndHasYaku(discardTile, waitTile)));
            if (playerState.discardedTiles[waitIndex] || waitIndex == discard34Index)
            {
                furiten = true;
            }
        }

        info = new PlayerTehaiTenpaiPresenter.TenpaiInfo
        {
            candidates = candidates,
            furiten = furiten
        };
        return true;
    }

    private void SetHandInteraction(TileInteractable.InteractionState state)
    {
        tehaiView?.SetAllInteractableState(state);
    }
}
#endif
