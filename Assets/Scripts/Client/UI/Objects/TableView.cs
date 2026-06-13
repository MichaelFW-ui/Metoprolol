using UnityEngine;
using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.Events;
using System.Linq;

public class TableView : MonoBehaviour, ITableView
{
    [Header("山牌相关")]
    [SerializeField] private YamaView yamaView;

    [Header("玩家手牌 (4个玩家)")]
    [SerializeField] private PlayerTehaiView[] playerTehaiViews = new PlayerTehaiView[4];

    [Header("牌河 (4个玩家)")]
    [SerializeField] private KawaView[] kawaViews = new KawaView[4];

    [Header("副露区域 (4个玩家)")]
    [SerializeField] private MeldStripLayout3D[] meldStripLayouts = new MeldStripLayout3D[4];

    [Header("Others")]
    [SerializeField] private BoardHudRenderer boardHud;

    [SerializeField] public DahaiAnimController anim;   // 拖 AnimCoordinator


    [Header("事件")]
    [SerializeField] private UnityEvent<int> onPlayerTsumoAgariCompleted = new UnityEvent<int>();
    [SerializeField] private UnityEvent<int> onPlayerRonAgariCompleted = new UnityEvent<int>();
    [SerializeField] private UnityEvent<int> onPlayerRyukyokuCompleted = new UnityEvent<int>();

    private readonly Coroutine[] agariCoroutines = new Coroutine[4];
    private readonly Dictionary<Tile, int>[] ponFrom = new Dictionary<Tile, int>[4];
    private const float TsumoLayDownDelay = 0.5f;

    public UnityEvent<int> PlayerTsumoAgariCompleted => onPlayerTsumoAgariCompleted;
    public UnityEvent<int> PlayerRonAgariCompleted => onPlayerRonAgariCompleted;
    public UnityEvent<int> PlayerRyukyokuCompleted => onPlayerRyukyokuCompleted;

    public BoardHudRenderer BoardHud => boardHud;

    void Awake()
    {
        for (int i = 0; i < ponFrom.Length; i++)
        {
            ponFrom[i] = new Dictionary<Tile, int>();
        }
        // 验证所有组件都已设置
        if (yamaView == null)
            Debug.LogError("TableView: YamaView 未设置！");

        for (int i = 0; i < 4; i++)
        {
            if (playerTehaiViews[i] == null)
                Debug.LogError($"TableView: PlayerTehaiViews[{i}] 未设置！");

            if (kawaViews[i] == null)
                Debug.LogError($"TableView: KawaViews[{i}] 未设置！");

            if (meldStripLayouts[i] == null)
                Debug.LogError($"TableView: MeldStripLayouts[{i}] 未设置！");

            var rotator = playerTehaiViews[i]?.GetRotator();
            if (rotator == null)
                Debug.LogWarning($"TableView: PlayerTehaiViews[{i}] 未配置 TehaiRotator，摸牌/和牌演出将无法播放");
        }
    }

    public void YamaDrawInitialTiles(int dice)
    {
        yamaView.SimulateDiceAt(dice);
    }

    public void YamaDrawOneTile()
    {
        // 摸一张牌
        if (yamaView != null)
        {
            yamaView.DrawNormal();
        }
    }

    public void YamaDrawOneTileFromRinnshan()
    {
        // 岭上摸牌（杠后摸牌）
        if (yamaView != null)
        {
            yamaView.DrawFromRinnshan();
        }
    }

    public void RevealDoraIndicator(int idx, Tile tile)
    {
        // 翻开宝牌指示牌
        if (yamaView != null)
        {
            yamaView.SetDoraIndicator(idx, tile);
        }
    }

    /// <summary>
    /// 要求是3N+1的tehai长度。
    /// </summary>
    /// <param name="playerIdUIDomain"></param>
    /// <param name="tehai"></param>
    /// <param name="tile"></param>
    public void TsumoTile(int playerIdUIDomain, List<Tile> tehai, Tile tile)
    {
        if (playerIdUIDomain < 0 || playerIdUIDomain > 3)
        {
            Debug.LogError($"TsumoTile: playerId必须在0-3之间，当前值: {playerIdUIDomain}");
            return;
        }
        // 为指定玩家添加摸牌
        if (playerTehaiViews[playerIdUIDomain] != null)
        {
            var th2 = tehai.ToList();
            th2.Add(tile);
            playerTehaiViews[playerIdUIDomain].SetTehai(TehaiUIViewState.HasTsumo, th2, true);
            playerTehaiViews[playerIdUIDomain].ConformLast();

        }
    }

    // public void DahaiYama(int playerIdUIDomain, Tile tile, bool riichi)
    // {
    //     if (playerIdUIDomain < 0 || playerIdUIDomain > 3)
    //     {
    //         Debug.LogError($"Dahai: playerId必须在0-3之间，当前值: {playerIdUIDomain}");
    //         return;
    //     }

    //     var tv = kawaViews[playerIdUIDomain];
    //     tv.AddTile(tile, riichi);

    // }

    public void RemoveLastPai(int playerIdUIDomain)
    {
        if (playerIdUIDomain < 0 || playerIdUIDomain > 3)
        {
            Debug.LogError($"RemoveLastPai: playerId必须在0-3之间，当前值: {playerIdUIDomain}");
            return;
        }

        // 移除牌河中的最后一张牌（比如吃碰杠操作时）
        if (kawaViews[playerIdUIDomain] != null)
        {
            kawaViews[playerIdUIDomain].TakeLastTile();
        }
    }

    private void KakanTehai(int playerIdUIDomain, Tile tile)
    {
        if (playerIdUIDomain < 0 || playerIdUIDomain >= playerTehaiViews.Length)
        {
            Debug.LogWarning($"[TableView] KakanTehai 收到非法玩家索引 {playerIdUIDomain}");
            return;
        }

        if (tile == null)
        {
            Debug.LogWarning("[TableView] KakanTehai 收到空牌面");
            return;
        }

        var tehaiView = playerTehaiViews[playerIdUIDomain];
        if (tehaiView == null)
        {
            Debug.LogWarning($"[TableView] PlayerTehaiView[{playerIdUIDomain}] 未配置");
            return;
        }

        var ponView = FindPonContains(playerIdUIDomain, tile);
        if (ponView == null)
        {
            Debug.LogWarning($"[TableView] KakanTehai 未找到对应的碰面子 player={playerIdUIDomain}, tile={tile}");
            return;
        }

        var targetTileView = (ponView.MeldTiles.Count > 3) ? ponView.MeldTiles[3] : null;
        if (targetTileView == null)
        {
            Debug.LogWarning("[TableView] KakanTehai 未找到用于加杠的目标 TileView");
            return;
        }

        var handTileViews = tehaiView.GetTileViews();
        if (handTileViews == null || handTileViews.Count == 0)
        {
            Debug.LogWarning("[TableView] KakanTehai 当前手牌为空");
            return;
        }

        TileView consumed = null;
        string consumedCode = null;
        var targetKey = tile.Deaka();
        foreach (var tv in handTileViews)
        {
            if (tv == null)
                continue;

            var code = tv.GetCode();
            if (string.IsNullOrEmpty(code))
                continue;

            if (!TryParseTile(code, out var viewTile))
                continue;

            if (viewTile.Deaka().Equals(targetKey))
            {
                consumed = tv;
                consumedCode = code;
                break;
            }
        }

        if (consumed == null)
        {
            Debug.LogWarning($"[TableView] KakanTehai 未能在手牌中找到牌 {tile}");
            return;
        }

        var kanCode = consumedCode ?? tile.ToString();
        ponView.AddKan(kanCode);

        targetTileView.gameObject.SetActive(false);
        PlayTileAnimation(consumed, targetTileView.transform, () =>
        {
            targetTileView.gameObject.SetActive(true);
        });

        tehaiView.RemoveTileForFuuro(consumed);
        tehaiView.ConformLast();
    }

    /// <summary>
    /// 这里只接受暗杠
    /// </summary>
    /// <param name="playerIdUIDomain"></param>
    /// <param name="tile"></param>
    private void AnkanTehai(int playerIdUIDomain, Tile tile)
    {
        if (playerIdUIDomain < 0 || playerIdUIDomain >= playerTehaiViews.Length)
        {
            Debug.LogWarning($"[TableView] AnkanTehai 收到非法玩家索引 {playerIdUIDomain}");
            return;
        }

        if (tile == null)
        {
            Debug.LogWarning("[TableView] AnkanTehai 收到空牌面");
            return;
        }

        var tehaiView = playerTehaiViews[playerIdUIDomain];
        if (tehaiView == null)
        {
            Debug.LogWarning($"[TableView] PlayerTehaiView[{playerIdUIDomain}] 未配置");
            return;
        }

        var meldStrip = GetMeldStrip(playerIdUIDomain);
        if (meldStrip == null)
        {
            return;
        }

        var handTileViews = tehaiView.GetTileViews();
        if (handTileViews == null || handTileViews.Count == 0)
        {
            Debug.LogWarning("[TableView] AnkanTehai 当前手牌为空");
            return;
        }

        var targetKey = tile.Deaka();
        var consumedTiles = new List<TileView>(4);
        var consumedCodes = new List<string>(4);

        foreach (var tv in handTileViews)
        {
            if (tv == null)
                continue;

            var code = tv.GetCode();
            if (string.IsNullOrEmpty(code))
                continue;

            if (!TryParseTile(code, out var viewTile))
                continue;

            if (viewTile.Deaka().Equals(targetKey))
            {
                consumedTiles.Add(tv);
                consumedCodes.Add(code);
                if (consumedTiles.Count == 4)
                    break;
            }
        }

        if (consumedTiles.Count < 4)
        {
            Debug.LogWarning($"[TableView] AnkanTehai 未能在手牌中找到四张 {tile}");
            return;
        }

        string fuuroString = string.Concat(consumedCodes);
        var meldView = meldStrip.AddFuuro(FuuroType.Ankan, fuuroString);
        if (meldView == null)
        {
            Debug.LogWarning("[TableView] AnkanTehai 无法创建暗杠面子");
            return;
        }

        for (int i = 0; i < consumedTiles.Count && i < meldView.MeldTiles.Count; i++)
        {
            var from = consumedTiles[i];
            var to = meldView.MeldTiles[i];
            if (from == null || to == null)
                continue;

            to.SetCode(consumedCodes[i]);
            to.gameObject.SetActive(false);
            PlayTileAnimation(from, to.transform, () =>
            {
                to.gameObject.SetActive(true);
            });

            tehaiView.RemoveTileForFuuro(from);
        }

        tehaiView.ConformLast();
    }

    /// <summary>
    /// 不应该处理暗杠
    /// 这里只接受：吃、碰、大明杠
    /// </summary>
    /// <param name="playerIdUIDomain"></param>
    /// <param name="fuuroType"></param>
    /// <param name="tiles">应当是不包含consumedFrom的手牌内容</param>
    /// <param name="consumedFrom"></param>
    private void FuuroTehai(int playerIdUIDomain, FuuroType fuuroType, List<Tile> tiles, int consumedFrom)
    {
        if (playerIdUIDomain < 0 || playerIdUIDomain >= playerTehaiViews.Length)
        {
            Debug.LogWarning($"[TableView] FuuroTehai 收到非法玩家索引 {playerIdUIDomain}");
            return;
        }

        var tehaiView = playerTehaiViews[playerIdUIDomain];
        if (tehaiView == null)
        {
            Debug.LogWarning($"[TableView] PlayerTehaiView[{playerIdUIDomain}] 未配置");
            return;
        }

        var meldStrip = GetMeldStrip(playerIdUIDomain);
        if (meldStrip == null)
        {
            Debug.LogWarning($"[TableView] FuuroTehai 未找到 MeldStripLayout3D (player={playerIdUIDomain})");
            return;
        }

        if (tiles == null || tiles.Count == 0)
        {
            Debug.LogWarning("[TableView] FuuroTehai tiles 为空");
            return;
        }

        KawaView consumedKawa = null;
        TileView consumedSourceTile = null;
        string consumedCode = null;
        if (consumedFrom >= 0 && consumedFrom < kawaViews.Length)
        {
            consumedKawa = kawaViews[consumedFrom];
            consumedSourceTile = consumedKawa?.PeekLastTile();
            consumedKawa?.TakeLastTile();
            if (consumedSourceTile != null)
                consumedCode = consumedSourceTile.GetCode();
        }

        // 确保正确
        fuuroType = NormalizeFuuroType(fuuroType, playerIdUIDomain, consumedFrom);
        string fuuroString = BuildFuuroString(fuuroType, tiles, consumedCode);
        Debug.LogWarning($"{fuuroString}");
        if (string.IsNullOrEmpty(fuuroString))
        {
            Debug.LogWarning("[TableView] FuuroTehai 未能生成任何牌面信息");
            return;
        }
        Debug.Log($"{fuuroType}");
        var meldView = meldStrip.AddFuuro(fuuroType, fuuroString);
        if (meldView == null)
        {
            Debug.LogWarning("[TableView] FuuroTehai AddFuuro 失败");
            return;
        }

        var targetsByInd = new List<TileView>();
        var beginByInd = new List<TileView>();
        var handTileViews = tehaiView.GetTileViews();
        var strsToSearch = new List<string>(tiles.Select(t => t.ToString()));
        strsToSearch.Add(consumedCode);
        for (int i = 0; i < tiles.Count + 1; ++i)
        {
            var code = strsToSearch[i];
            foreach (var targetTile in meldView.MeldTiles)
            {
                // EQUAL : TileView.GetCode == TileView.GetCode
                if (targetTile.GetCode() == code && !targetsByInd.Contains(targetTile))
                {
                    targetsByInd.Add(targetTile);
                    break;
                }
            }
        }
        if (playerIdUIDomain == 0)
        {
            for (int i = 0; i < tiles.Count + 1; ++i)
            {
                var code = strsToSearch[i];
                if (i == tiles.Count)
                {

                    beginByInd.Add(consumedSourceTile);
                }
                else
                {
                    foreach (var beginTile in handTileViews)
                    {
                        if (beginTile.GetCode() == code && !beginByInd.Contains(beginTile))
                        {
                            beginByInd.Add(beginTile);
                            break;
                        }
                    }
                }
            }
        }
        else
        {
            var len = handTileViews.Count;
            int needed = tiles.Count;

            var randomIndices = Enumerable.Range(0, len + 1)
                        .OrderBy(_ => Guid.NewGuid())   // 打乱顺序
                        .Take(needed)
                        .ToList();
            for (int a = 0; a < randomIndices.Count; ++a)
            {
                beginByInd.Add(handTileViews[a]);
                handTileViews[a].SetCode(tiles[a].ToString());
            }
            beginByInd.Add(consumedSourceTile);
        }

        for (int i = 0; i < tiles.Count + 1; ++i)
        {
            var from = beginByInd[i];
            var to = targetsByInd[i];
            // to.SetCode();
            to.gameObject.SetActive(false);

            PlayTileAnimation(from, to.transform, () =>
            {
                to.gameObject.SetActive(true);
            });

            tehaiView.RemoveTileForFuuro(from);
        }


        tehaiView.ConformLast();
    }

    public void AddFuuro(int playerIdUIDomain, Fuuro fuuroTranslated)
    {
        if (playerIdUIDomain < 0 || playerIdUIDomain > 3)
        {
            Debug.LogError($"AddFuuro: playerId必须在0-3之间，当前值: {playerIdUIDomain}");
            return;
        }
        switch (fuuroTranslated)
        {
            case FuuroAnkan ankan:
                AnkanTehai(playerIdUIDomain, ankan.Tiles[0]);
                break;
            case FuuroChi chi:
                FuuroTehai(playerIdUIDomain, FuuroType.PonLeft, new List<Tile> { chi[1], chi[2] }, (playerIdUIDomain + 3) % 4);
                break;
            case FuuroPon pon:
                RecordPonSource(playerIdUIDomain, pon.CalledTile, pon.FromPlayerId);
                FuuroTehai(playerIdUIDomain, FuuroType.PonLeft, new List<Tile> { pon[1], pon[2] }, pon.FromPlayerId);
                break;
            case FuuroKan kan:
                if (kan.IsKakan)
                    KakanTehai(playerIdUIDomain, kan[3]);
                else
                    FuuroTehai(playerIdUIDomain, FuuroType.MinKanLeft, new List<Tile> { kan[1], kan[2], kan[3] }, kan.FromPlayerId);
                break;
            default:
                Debug.LogWarning("FUCK YOU");
                break;
        }
    }



    public void AddFuuroOnlyMeld(int playerIdUIDomain, Fuuro fuuroTranslated)
    {
        if (playerIdUIDomain < 0 || playerIdUIDomain > 3)
        {
            Debug.LogError($"AddFuuro: playerId必须在0-3之间，当前值: {playerIdUIDomain}");
            return;
        }

        var layout = meldStripLayouts[playerIdUIDomain];
        if (layout != null)
        {
            int fuuroCount = 0;
            foreach (Transform child in layout.transform)
            {
                if (child.gameObject.activeSelf)
                {
                    fuuroCount++;
                }
            }

            if (fuuroCount >= 4)
            {
                Debug.LogWarning($"AddFuuro: 玩家{playerIdUIDomain}已拥有4个副露，忽略添加。");
                return;
            }

            // 将Fuuro转换为对应的类型和字符串表示
            FuuroType fuuroType = ConvertFuuroType(fuuroTranslated, playerIdUIDomain);
            string fuuroString = ConvertFuuroToString(fuuroTranslated, playerIdUIDomain);

            // 添加到副露区域
            layout.AddFuuro(fuuroType, fuuroString);

            if (fuuroTranslated is FuuroPon pon)
            {
                RecordPonSource(playerIdUIDomain, pon.CalledTile, pon.FromPlayerId);
            }
        }
    }

    private void RecordPonSource(int playerIdUIDomain, Tile calledTile, int fromPlayerId)
    {
        if (playerIdUIDomain < 0 || playerIdUIDomain >= ponFrom.Length)
        {
            Debug.LogWarning($"[TableView] RecordPonSource 收到非法玩家索引 {playerIdUIDomain}");
            return;
        }

        if (calledTile == null)
        {
            Debug.LogWarning("[TableView] RecordPonSource 收到空牌面");
            return;
        }

        var key = calledTile.Deaka();
        ponFrom[playerIdUIDomain][key] = fromPlayerId;
    }

    private FuuroType NormalizeFuuroType(FuuroType type, int selfSeat, int consumedFrom)
    {
        bool isPonGroup = type == FuuroType.PonLeft || type == FuuroType.PonMiddle || type == FuuroType.PonRight;
        bool isMinKanGroup = type == FuuroType.MinKanLeft || type == FuuroType.MinKanMiddle || type == FuuroType.MinKanRight;

        if ((!isPonGroup && !isMinKanGroup) || consumedFrom < 0)
            return type;

        int relative = (consumedFrom - selfSeat + 4) % 4;


        FuuroType MapRelative(FuuroType left, FuuroType mid, FuuroType right)
        {
            return relative switch
            {
                3 => left,
                2 => mid,
                1 => right,
                _ => mid
            };
        }

        if (isPonGroup)
        {
            return MapRelative(FuuroType.PonLeft, FuuroType.PonMiddle, FuuroType.PonRight);
        }

        return MapRelative(FuuroType.MinKanLeft, FuuroType.MinKanMiddle, FuuroType.MinKanRight);
    }
    private string BuildFuuroString(FuuroType type, List<Tile> handTiles, string consumedCode)
    {
        var strs = handTiles.Select(s => s.ToString()).ToArray();
        switch (type)
        {
            case FuuroType.PonLeft:
                return consumedCode + strs[0] + strs[1];
            case FuuroType.PonMiddle:
                return strs[0] + consumedCode + strs[1];
            case FuuroType.PonRight:
                return strs[0] + strs[1] + consumedCode;
            case FuuroType.MinKanLeft:
                return consumedCode + strs[0] + strs[1] + strs[2];
            case FuuroType.MinKanMiddle:
                return strs[0] + consumedCode + strs[1] + strs[2];
            case FuuroType.MinKanRight:
                return strs[0] + strs[1] + strs[2] + consumedCode;
            case FuuroType.Ankan:
                return strs[0] + strs[1] + strs[2] + strs[3];
            default:
                return "FUCK YOU";
        }
    }


    private void PlayTileAnimation(TileView startTile, Transform targetTransform, System.Action onComplete)
    {
        if (startTile == null || targetTransform == null)
        {
            startTile?.SetActive(false);
            onComplete?.Invoke();
            return;
        }

        if (anim != null)
        {
            anim.Play(startTile, targetTransform, onComplete);
        }
        else
        {
            startTile.SetActive(false);
            onComplete?.Invoke();
        }
    }

    // 辅助方法：将Fuuro转换为FuuroType
    private FuuroType ConvertFuuroType(Fuuro fuuroTranslated, int currentPlayerIdUIDomain)
    {
        // 根据Fuuro的具体类型来转换
        if (fuuroTranslated is FuuroChi chi)
        {
            // 根据吃的位置确定类型
            return chi.ChiKind switch
            {
                ChiType.ChiLow => FuuroType.PonLeft,   // 吃低：左边
                ChiType.ChiMiddle => FuuroType.PonMiddle, // 吃中：中间
                ChiType.ChiHigh => FuuroType.PonRight,  // 吃高：右边
                _ => FuuroType.PonMiddle
            };
        }
        else if (fuuroTranslated is FuuroPon pon)
        {
            // 根据来的玩家确定碰的位置
            var relativePosition = (pon.FromPlayerId - currentPlayerIdUIDomain + 4) % 4;
            return relativePosition switch
            {
                1 => FuuroType.PonLeft,   // 下家：左边
                2 => FuuroType.PonMiddle, // 对家：中间
                3 => FuuroType.PonRight,  // 上家：右边
                _ => FuuroType.PonMiddle
            };
        }
        else if (fuuroTranslated is FuuroKan kan)
        {
            // 根据来的玩家确定杠的位置
            var relativePosition = (kan.FromPlayerId - currentPlayerIdUIDomain + 4) % 4;
            return relativePosition switch
            {
                1 => FuuroType.MinKanLeft,   // 下家：左边
                2 => FuuroType.MinKanMiddle, // 对家：中间
                3 => FuuroType.MinKanRight,  // 上家：右边
                _ => FuuroType.MinKanMiddle
            };
        }
        else if (fuuroTranslated is FuuroAnkan)
        {
            // 暗杠
            return FuuroType.Ankan;
        }
        else
        {
            Debug.LogWarning($"未知的Fuuro类型: {fuuroTranslated.GetType().Name}");
            return FuuroType.PonMiddle;
        }
    }

    // 辅助方法：将Fuuro转换为字符串表示
    private string ConvertFuuroToString(Fuuro fuuro, int currentPlayerId)
    {
        // 根据Fuuro的具体类型转换为字符串表示
        if (fuuro is FuuroChi chi)
        {
            return chi.ToViewString();
        }
        else if (fuuro is FuuroPon pon)
        {
            // 传入当前玩家ID，计算相对位置
            return pon.ToViewString(currentPlayerId);
        }
        else if (fuuro is FuuroKan kan)
        {
            // 传入当前玩家ID，计算相对位置
            return kan.ToViewString(currentPlayerId);
        }
        else if (fuuro is FuuroAnkan ankan)
        {
            return ankan.ToViewString();
        }
        else
        {
            // 默认处理：直接拼接所有牌
            return string.Join("", fuuro.Tiles);
        }
    }

    // 便捷方法：清空所有视图
    public void ClearAllViews()
    {
        for (int i = 0; i < agariCoroutines.Length; i++)
        {
            if (agariCoroutines[i] != null)
            {
                StopCoroutine(agariCoroutines[i]);
                agariCoroutines[i] = null;
            }
        }

        // 清空所有玩家的手牌
        foreach (var tehaiView in playerTehaiViews)
        {
            if (tehaiView != null)
                tehaiView.ResetAll();
        }

        // 清空所有牌河
        foreach (var kawaView in kawaViews)
        {
            if (kawaView != null)
                kawaView.ClearAll();
        }

        // 清空所有副露区域
        foreach (var meldStrip in meldStripLayouts)
        {
            if (meldStrip != null)
                meldStrip.ClearAll();
        }

        yamaView?.ResetAll();

        foreach (var mapping in ponFrom)
        {
            mapping?.Clear();
        }
    }


    public PlayerTehaiView GetPlayerTehaiView(int playerIdUIDomain)
    {
        if (playerIdUIDomain < 0 || playerIdUIDomain >= playerTehaiViews.Length)
        {
            Debug.LogWarning($"[TableView] GetPlayerTehaiView 收到非法玩家索引 {playerIdUIDomain}");
            return null;
        }

        var view = playerTehaiViews[playerIdUIDomain];
        if (view == null)
            Debug.LogWarning($"[TableView] PlayerTehaiViews[{playerIdUIDomain}] 未配置");
        return view;
    }

    public KawaView GetKawaView(int playerIdUIDomain)
    {
        if (playerIdUIDomain < 0 || playerIdUIDomain >= kawaViews.Length)
        {
            Debug.LogWarning($"[TableView] GetKawaView 收到非法玩家索引 {playerIdUIDomain}");
            return null;
        }

        var view = kawaViews[playerIdUIDomain];
        if (view == null)
            Debug.LogWarning($"[TableView] KawaViews[{playerIdUIDomain}] 未配置");
        return view;
    }

    public void ClearMelds(int playerIdUIDomain)
    {
        var strip = GetMeldStrip(playerIdUIDomain);
        if (strip == null) return;
        strip.ClearAll();
        if (playerIdUIDomain >= 0 && playerIdUIDomain < ponFrom.Length)
        {
            ponFrom[playerIdUIDomain].Clear();
        }
    }

    public MeldStripLayout3D GetMeldStrip(int playerIdUIDomain)
    {
        if (playerIdUIDomain < 0 || playerIdUIDomain >= meldStripLayouts.Length)
        {
            Debug.LogWarning($"[TableView] GetMeldStrip 收到非法玩家索引 {playerIdUIDomain}");
            return null;
        }

        var strip = meldStripLayouts[playerIdUIDomain];
        if (strip == null)
            Debug.LogWarning($"[TableView] MeldStripLayouts[{playerIdUIDomain}] 未配置");
        return strip;
    }

    public PonView FindPonContains(int playerIdUIDomain, Tile tile)
    {
        if (tile == null)
        {
            Debug.LogWarning("[TableView] FindPonContains 收到空 Tile");
            return null;
        }

        var strip = GetMeldStrip(playerIdUIDomain);
        if (strip == null)
        {
            return null;
        }

        var target = tile.Deaka();
        foreach (Transform child in strip.transform)
        {
            if (child == null || !child.gameObject.activeSelf)
            {
                continue;
            }

            var ponView = child.GetComponent<PonView>();
            if (ponView == null)
            {
                continue;
            }

            if (IsPonMatchingTile(ponView, target))
            {
                return ponView;
            }
        }

        return null;
    }

    private bool IsPonMatchingTile(PonView ponView, Tile target)
    {
        if (ponView == null || target == null)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(ponView.TileType) && TryParseTile(ponView.TileType, out var ponTile))
        {
            if (ponTile.Deaka().Equals(target))
            {
                return true;
            }
        }

        foreach (var tileView in ponView.MeldTiles)
        {
            if (tileView == null)
            {
                continue;
            }

            var code = tileView.GetCode();
            if (string.IsNullOrEmpty(code))
            {
                continue;
            }

            if (!TryParseTile(code, out var viewTile))
            {
                continue;
            }

            if (viewTile.Deaka().Equals(target))
            {
                return true;
            }
        }

        return false;
    }

    public int GetPonFrom(int playerIdUIDomain, Tile tile)
    {
        if (tile == null)
        {
            throw new ArgumentNullException(nameof(tile));
        }

        if (playerIdUIDomain < 0 || playerIdUIDomain >= ponFrom.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(playerIdUIDomain));
        }

        var key = tile.Deaka();
        if (ponFrom[playerIdUIDomain].TryGetValue(key, out var fromPlayerId))
        {
            return fromPlayerId;
        }

        throw new KeyNotFoundException($"[TableView] 未找到玩家 {playerIdUIDomain} 对 {key} 的碰来源");
    }

    private bool TryParseTile(string code, out Tile tile)
    {
        tile = null;
        try
        {
            tile = new Tile(code);
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[TableView] FindPonContains 无法解析牌面 {code}: {ex.Message}");
            return false;
        }
    }

    private static void ResetRotatorPivot(TehaiRotator rotator)
    {
        if (rotator == null) return;
        rotator.CancelAndRestore();
    }

    private IEnumerator CoPlayerTsumoAgari(int playerIdUIDomain, TehaiRotator rotator, int tsumoIndex)
    {
        if (rotator == null) yield break;

        var tehaiView = playerIdUIDomain >= 0 && playerIdUIDomain < playerTehaiViews.Length
            ? playerTehaiViews[playerIdUIDomain]
            : null;
        if (tehaiView != null)
        {
            yield return tehaiView.WaitForAdjustments();
        }

        float rotateDuration = Mathf.Max(0f, rotator.rotateDuration);
        if (tsumoIndex < 0) tsumoIndex = 0;

        ResetRotatorPivot(rotator);
        rotator.RotateRange(tsumoIndex, tsumoIndex, LayDownDirection.Forward);
        if (rotateDuration > 0f)
            yield return new WaitForSeconds(rotateDuration);
        else
            yield return null;

        yield return new WaitForSeconds(TsumoLayDownDelay);

        if (tsumoIndex > 0)
        {
            ResetRotatorPivot(rotator);
            rotator.RotateRange(0, tsumoIndex - 1, LayDownDirection.Forward);
            if (rotateDuration > 0f)
                yield return new WaitForSeconds(rotateDuration);
            else
                yield return null;
        }

        onPlayerTsumoAgariCompleted?.Invoke(playerIdUIDomain);
        agariCoroutines[playerIdUIDomain] = null;
    }

    private IEnumerator CoPlayerRonAgari(int playerIdUIDomain, TehaiRotator rotator, int startIndex, int endIndex)
    {
        if (rotator == null) yield break;
        if (startIndex > endIndex)
        {
            onPlayerRonAgariCompleted?.Invoke(playerIdUIDomain);
            agariCoroutines[playerIdUIDomain] = null;
            yield break;
        }

        ResetRotatorPivot(rotator);
        rotator.RotateRange(startIndex, endIndex, LayDownDirection.Forward);

        float rotateDuration = Mathf.Max(0f, rotator.rotateDuration);
        if (rotateDuration > 0f)
            yield return new WaitForSeconds(rotateDuration);
        else
            yield return null;

        onPlayerRonAgariCompleted?.Invoke(playerIdUIDomain);
        agariCoroutines[playerIdUIDomain] = null;
    }

    private IEnumerator CoPlayerRyukyoku(int playerIdUIDomain, PlayerTehaiView tehaiView, TehaiRotator rotator, int tileCount, bool layForward)
    {
        if (rotator == null)
        {
            onPlayerRyukyokuCompleted?.Invoke(playerIdUIDomain);
            agariCoroutines[playerIdUIDomain] = null;
            yield break;
        }

        if (tehaiView != null)
        {
            yield return tehaiView.WaitForAdjustments();
        }

        int endIndex = Mathf.Max(0, tileCount - 1);
        if (endIndex < 0)
        {
            onPlayerRyukyokuCompleted?.Invoke(playerIdUIDomain);
            agariCoroutines[playerIdUIDomain] = null;
            yield break;
        }

        ResetRotatorPivot(rotator);

        var direction = LayDownDirection.Forward;
        bool hasTsumo = tileCount % 3 == 2;
        if (!hasTsumo && !layForward)
        {
            direction = LayDownDirection.Backward;
        }

        rotator.RotateRange(0, endIndex, direction);

        float rotateDuration = Mathf.Max(0f, rotator.rotateDuration);
        if (rotateDuration > 0f)
            yield return new WaitForSeconds(rotateDuration);
        else
            yield return null;

        onPlayerRyukyokuCompleted?.Invoke(playerIdUIDomain);
        agariCoroutines[playerIdUIDomain] = null;
    }


    public void SetTehaiOnTable(int playerIdUIDomain, List<Tile> tehai)
    {
        if (playerIdUIDomain < 0 || playerIdUIDomain >= playerTehaiViews.Length)
        {
            Debug.LogWarning($"[TableView] SetTehai 收到非法玩家索引 {playerIdUIDomain}");
            return;
        }

        var tehaiView = playerTehaiViews[playerIdUIDomain];
        if (tehaiView == null)
        {
            Debug.LogWarning($"[TableView] PlayerTehaiView[{playerIdUIDomain}] 未配置");
            return;
        }

        tehaiView.SetTehai(TehaiUIViewState.Normal, tehai, false);
        tehaiView.ConformLast();
    }

    public void DahaiTehai(int playerIdUIDomain, int idx, bool tsumoGiri, bool riichi, Tile actualTile)
    {
        if (playerIdUIDomain < 0 || playerIdUIDomain >= playerTehaiViews.Length)
        {
            Debug.LogWarning($"[TableView] DahaiTehai 收到非法玩家索引 {playerIdUIDomain}");
            return;
        }

        var tehaiView = playerTehaiViews[playerIdUIDomain];
        if (tehaiView == null)
        {
            Debug.LogWarning($"[TableView] PlayerTehaiView[{playerIdUIDomain}] 未配置");
            return;
        }

        var handTiles = tehaiView.GetTileViews();
        if (tsumoGiri)
        {
            idx = tehaiView.actualTileCount - 1;
        }
        if (handTiles == null || idx < 0 || idx >= handTiles.Count)
        {
            Debug.LogWarning($"[TableView] DahaiTehai idx 越界 (idx={idx})");
            return;
        }

        var startTile = handTiles[idx];
        if (startTile == null)
        {
            Debug.LogWarning($"[TableView] DahaiTehai 找不到手牌 TileView (idx={idx})");
            return;
        }

        string tileCode = startTile.GetCode();
        Tile tile = null;
        if (!string.IsNullOrEmpty(tileCode))
        {
            try
            {
                tile = new Tile(tileCode);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[TableView] 无法解析手牌牌面 {tileCode}: {ex.Message}");
            }
        }
        else
        {
            Debug.LogWarning($"[TableView] 起始 TileView 缺少牌面编码，跳过牌河展示");
        }

        if (actualTile != null && tileCode != actualTile.ToString())
        {
            tileCode = actualTile.ToString();
            Debug.Log("THIS");
        }
        startTile.SetCode(tileCode);


        KawaView kawaView = (playerIdUIDomain >= 0 && playerIdUIDomain < kawaViews.Length) ? kawaViews[playerIdUIDomain] : null;
        TileView kawaTile = null;
        if (kawaView == null)
        {
            Debug.LogWarning($"[TableView] KawaView[{playerIdUIDomain}] 未配置");
        }
        else if (tile != null)
        {
            kawaTile = kawaView.AddTile(tile, riichi);
            if (kawaTile != null)
            {
                kawaTile.gameObject.SetActive(false);
            }
            else
            {
                Debug.LogWarning($"[TableView] 牌河已满或返回空 TileView，无法播放动画");
            }
        }
        kawaTile.SetCode(tileCode);

        void CompleteAnimation()
        {
            if (kawaTile != null)
                kawaTile.gameObject.SetActive(true);
            tehaiView.ConformLast();
        }

        if (anim != null && kawaTile != null)
        {
            anim.Play(startTile, kawaTile.transform, CompleteAnimation);
            tehaiView.DahaiTehaiIdx(idx);
        }
        else
        {
            if (anim == null)
                Debug.LogWarning("[TableView] DahaiAnimController 未配置，直接更新状态");
            tehaiView.DahaiTehaiIdx(idx);
            startTile.SetActive(false);
            CompleteAnimation();
        }
    }

    public void PlayerTsumoAgari(int playerIdUIDomain, Tehai tehai, Tile tile)
    {
        if (playerIdUIDomain < 0 || playerIdUIDomain >= playerTehaiViews.Length)
        {
            Debug.LogWarning($"[TableView] PlayerTsumoAgari 收到非法玩家索引 {playerIdUIDomain}");
            return;
        }

        var tehaiView = playerTehaiViews[playerIdUIDomain];
        if (tehaiView == null)
        {
            Debug.LogWarning($"[TableView] PlayerTehaiView[{playerIdUIDomain}] 未配置");
            return;
        }

        Tehai baseTehai = tehai ?? new Tehai();
        if (tile == null)
        {
            Debug.LogWarning("[TableView] PlayerTsumoAgari 缺少 tsumo Tile，错误");
            // tehaiView.SetTehai(TehaiUIViewState.Normal, baseTehai, false);
            // tehaiView.ConformLast();
            // onPlayerTsumoAgariCompleted?.Invoke(playerIdUIDomain);
            return;
        }

        Tehai tehaiWithTsumo = baseTehai + tile;
        var l2 = baseTehai.GetTiles().ToList();
        l2.Add(tile);

        tehaiView.SetTehai(TehaiUIViewState.HasTsumo, l2, true);
        tehaiView.ConformLast();

        var tileViews = tehaiView.GetTileViews();
        if (tileViews == null || tileViews.Count == 0)
        {
            Debug.LogWarning("[TableView] PlayerTsumoAgari 无可用 TileView");
            onPlayerTsumoAgariCompleted?.Invoke(playerIdUIDomain);
            return;
        }

        int tsumoIndex = baseTehai.GetTiles().Count;
        tsumoIndex = Mathf.Clamp(tsumoIndex, 0, tileViews.Count - 1);

        TehaiRotator rotator = tehaiView.GetRotator();
        if (rotator == null)
        {
            Debug.LogWarning($"[TableView] Player {playerIdUIDomain} 缺少 TehaiRotator，无法播放和牌动画");
            onPlayerTsumoAgariCompleted?.Invoke(playerIdUIDomain);
            return;
        }

        if (agariCoroutines[playerIdUIDomain] != null)
        {
            StopCoroutine(agariCoroutines[playerIdUIDomain]);
            agariCoroutines[playerIdUIDomain] = null;
        }

        agariCoroutines[playerIdUIDomain] = StartCoroutine(CoPlayerTsumoAgari(playerIdUIDomain, rotator, tsumoIndex));
    }

    public void PlayerRonAgari(int playerIdUIDomain, Tehai tehai)
    {
        if (playerIdUIDomain < 0 || playerIdUIDomain >= playerTehaiViews.Length)
        {
            Debug.LogWarning($"[TableView] PlayerRonAgari 收到非法玩家索引 {playerIdUIDomain}");
            return;
        }

        var tehaiView = playerTehaiViews[playerIdUIDomain];
        if (tehaiView == null)
        {
            Debug.LogWarning($"[TableView] PlayerTehaiView[{playerIdUIDomain}] 未配置");
            return;
        }

        Tehai finalTehai = tehai ?? new Tehai();
        tehaiView.SetTehai(TehaiUIViewState.Normal, finalTehai.GetTiles(), false);
        tehaiView.ConformLast();

        var tileViews = tehaiView.GetTileViews();
        if (tileViews == null || tileViews.Count == 0)
        {
            onPlayerRonAgariCompleted?.Invoke(playerIdUIDomain);
            return;
        }

        int handCount = finalTehai.GetTiles().Count;
        handCount = Mathf.Clamp(handCount, 0, tileViews.Count);
        int endIndex = handCount > 0 ? handCount - 1 : -1;
        // Debug.Log($"END {endIndex}");

        var rotator = tehaiView.GetRotator();
        if (rotator == null)
        {
            Debug.LogWarning($"[TableView] Player {playerIdUIDomain} 缺少 TehaiRotator，无法播放荣和动画");
            onPlayerRonAgariCompleted?.Invoke(playerIdUIDomain);
            return;
        }

        if (agariCoroutines[playerIdUIDomain] != null)
        {
            StopCoroutine(agariCoroutines[playerIdUIDomain]);
            agariCoroutines[playerIdUIDomain] = null;
        }

        if (endIndex < 0)
        {
            onPlayerRonAgariCompleted?.Invoke(playerIdUIDomain);
            return;
        }

        agariCoroutines[playerIdUIDomain] = StartCoroutine(CoPlayerRonAgari(playerIdUIDomain, rotator, 0, endIndex));
    }

    public void PlayerRyukyoku(int playerIdUIDomain, Tehai tehai, bool layForward)
    {
        if (playerIdUIDomain < 0 || playerIdUIDomain >= playerTehaiViews.Length)
        {
            Debug.LogWarning($"[TableView] PlayerRyukyoku 收到非法玩家索引 {playerIdUIDomain}");
            onPlayerRyukyokuCompleted?.Invoke(playerIdUIDomain);
            return;
        }

        var tehaiView = playerTehaiViews[playerIdUIDomain];
        if (tehaiView == null)
        {
            Debug.LogWarning($"[TableView] PlayerTehaiView[{playerIdUIDomain}] 未配置");
            onPlayerRyukyokuCompleted?.Invoke(playerIdUIDomain);
            return;
        }

        Tehai finalTehai = tehai;
        bool hasTsumo = finalTehai.GetTiles().Count % 3 == 2;
        var targetState = hasTsumo ? TehaiUIViewState.HasTsumo : TehaiUIViewState.Normal;

        tehaiView.SetTehai(targetState, finalTehai.GetTiles(), hasTsumo);
        tehaiView.ConformLast();

        var rotator = tehaiView.GetRotator();
        if (rotator == null)
        {
            Debug.LogWarning($"[TableView] Player {playerIdUIDomain} 缺少 TehaiRotator，无法播放流局动画");
            onPlayerRyukyokuCompleted?.Invoke(playerIdUIDomain);
            return;
        }

        if (agariCoroutines[playerIdUIDomain] != null)
        {
            StopCoroutine(agariCoroutines[playerIdUIDomain]);
            agariCoroutines[playerIdUIDomain] = null;
        }

        int tileCount = tehaiView.actualTileCount;
        agariCoroutines[playerIdUIDomain] = StartCoroutine(CoPlayerRyukyoku(playerIdUIDomain, tehaiView, rotator, tileCount, layForward));
    }
}
