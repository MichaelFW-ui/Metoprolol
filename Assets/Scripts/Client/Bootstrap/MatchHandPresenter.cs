#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine.Playables;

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
            // 3N+2状态
            if (riichiContext.InRiichiState)
            {
                // 立直后不需要听牌
                SetHandInteraction(TileInteractable.InteractionState.HoverOnly);
                if (lastCans.canTsumoAgari)
                {
                    results.Add(new ButtonActionOption
                    {
                        type = ButtonType.Tsumo,
                        candidateTiles = new List<List<Tile>>()
                    });
                    ApplyTenpaiMapping(true, false);
                } else
                {
                    // 什么都不用做。等待自然打牌
                }
            }
            else
            {
                SetHandInteraction(TileInteractable.InteractionState.Active);
                // PlayerState的向听在3N+2的时候不具有可靠性。它自洽但是不稳定。需要自己计算
                // 因此需要两个判断, 听牌状态下摸牌，就是shanten == 0；一向听摸到听牌进张，就是shanten == 1而且打出手牌听牌。
                if (playerState.shanten == 0 || (playerState.shanten == 1 && playerState.nextShantenDiscards.Any(x => x)))
                // if (playerState.shanten == 0 && playerState.nextShantenDiscards != null && playerState.nextShantenDiscards.Any())
                {
                    ApplyTenpaiMapping(false, false);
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
        ApplyTenpaiMapping(true, true);
    }

    public bool TryHandleCancelAfterRiichi()
    {
        if (!(playerState.shanten == 0 || (playerState.shanten == 1 && playerState.nextShantenDiscards.Any(x => x))))
        {
            // 就不应该来这里啊？？？？？
            return false;
        }

// PlayerState的向听在3N+2的时候不具有可靠性。它自洽但是不稳定。需要自己计算
                // TODO
        // if (playerState.nextShantenDiscards == null || !playerState.nextShantenDiscards.Any())
        // {
        //     return false;
        // }

        ApplyTenpaiMapping(false, false);
        return true;
    }

    public void ClearTenpaiInformation()
    {
        tenpaiPresenter?.ClearTenpaiInformation();
    }

    private void ApplyTenpaiMapping(bool hasYakuRiichi, bool setTenpaiPresenterRiichi)
    {
        if (tenpaiPresenter == null)
        {
            return;
        }

        var mapping = BuildMenzenTenpaiInfo(playerState.tehai, hasYakuRiichi);
        tenpaiPresenter.SetTenpaiInformation(mapping);
        if (setTenpaiPresenterRiichi)
        {
            tenpaiPresenter.SetRiichi();
        }
        else
        {
            tenpaiPresenter.UnsetRiichi();
        }
    }

    private Dictionary<Tile, PlayerTehaiTenpaiPresenter.TenpaiInfo> BuildMenzenTenpaiInfo(Tehai tehai, bool riichi)
    {
        var tenpaiMapping = new Dictionary<Tile, PlayerTehaiTenpaiPresenter.TenpaiInfo>();
        var shanten = new Shanten();
        // 找出进向听的方法。这里和playerstate不同的是，CalculateShantenAll计算了所有切牌之后的向听。
        var nextShantenDiscards = shanten.CalculateShantenAll(tehai).Select((v, i) => (v, i))
                        .Where(t => t.v == 0).Select(t => tehai.GetTiles()[t.i].To34Index()).ToList();
        if (nextShantenDiscards.Count == 0)
        {
            return tenpaiMapping;
        }

        for (int i = 0; i < nextShantenDiscards.Count; ++i)
        {
            var tid = nextShantenDiscards[i];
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
                riichi || playerState.CanDiscardAndRonWaitTileWhileHasYaku(discardTile, waitTile)));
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
