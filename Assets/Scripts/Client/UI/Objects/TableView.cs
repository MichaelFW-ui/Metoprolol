using UnityEngine;
using System.Collections.Generic;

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
    
    private int currentOya = 0;  // 庄家位置
    private int currentDice = 0; // 骰子点数
    
    void Awake()
    {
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
        }
    }
    
    public void SetOya(int oya)
    {
        if (oya < 0 || oya > 3)
        {
            Debug.LogError($"SetOya: oya必须在0-3之间，当前值: {oya}");
            return;
        }
        
        currentOya = oya;
        // 可以在这里添加UI更新逻辑，比如标记庄家位置
    }
    
    public void SetDice(int dice)
    {
        if (dice < 2 || dice > 12)
        {
            Debug.LogError($"SetDice: dice必须在2-12之间，当前值: {dice}");
            return;
        }
        
        currentDice = dice;
        
        // 调用YamaView来初始化山牌布局
        if (yamaView != null)
        {
            // 假设YamaView有一个方法可以设置当前庄家位置
            // 这里可能需要修改YamaView来支持设置庄家
            yamaView.SendMessage("SimulateDiceAt", dice);
        }
    }
    
    public void DrawInitialTiles()
    {
        // 初始发牌：每个玩家13张牌
        if (yamaView != null)
        {
            for (int i = 0; i < 13 * 4 + 1; i++)
            {
                yamaView.DrawNormal();
            }
        }
    }
    
    public void DrawOneTile()
    {
        // 摸一张牌
        if (yamaView != null)
        {
            yamaView.DrawNormal();
        }
    }
    
    public void DrawOneTileFromRinnshan()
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
    
    public void TsumoTile(int playerId, Tile tile)
    {
        if (playerId < 0 || playerId > 3)
        {
            Debug.LogError($"TsumoTile: playerId必须在0-3之间，当前值: {playerId}");
            return;
        }
        
        // 为指定玩家添加摸牌
        if (playerTehaiViews[playerId] != null)
        {
            playerTehaiViews[playerId].SetTsumoTile(tile);
        }
    }
    
    public void Dahai(int playerId, Tile tile, bool riichi)
    {
        if (playerId < 0 || playerId > 3)
        {
            Debug.LogError($"Dahai: playerId必须在0-3之间，当前值: {playerId}");
            return;
        }
        
        // 从手牌中移除最后一张牌
        if (playerTehaiViews[playerId] != null)
        {
            // 注意：这里可能需要在PlayerTehaiView中实现RemoveLastTile方法
            playerTehaiViews[playerId].SendMessage("RemoveLastTile");
        }
        
        // 添加到牌河
        if (kawaViews[playerId] != null)
        {
            kawaViews[playerId].AddTile(tile, riichi);
        }
    }
    
    public void RemoveLastPai(int playerId)
    {
        if (playerId < 0 || playerId > 3)
        {
            Debug.LogError($"RemoveLastPai: playerId必须在0-3之间，当前值: {playerId}");
            return;
        }
        
        // 移除牌河中的最后一张牌（比如吃碰杠操作时）
        if (kawaViews[playerId] != null)
        {
            kawaViews[playerId].TakeLastTile();
        }
    }
    
    public void AddFuuro(int playerId, Fuuro fuuro)
    {
        if (playerId < 0 || playerId > 3)
        {
            Debug.LogError($"AddFuuro: playerId必须在0-3之间，当前值: {playerId}");
            return;
        }
        
        if (meldStripLayouts[playerId] != null)
        {
            // 将Fuuro转换为对应的类型和字符串表示
            FuuroType fuuroType = ConvertFuuroType(fuuro, playerId);
            string fuuroString = ConvertFuuroToString(fuuro, playerId);
            
            // 添加到副露区域
            meldStripLayouts[playerId].AddFuuro(fuuroType, fuuroString);
        }
    }
    
    public void TehaiLayDown(int playerId, LayDownDirection direction)
    {
        if (playerId < 0 || playerId > 3)
        {
            Debug.LogError($"TehaiLayDown: playerId必须在0-3之间，当前值: {playerId}");
            return;
        }
        
        if (playerTehaiViews[playerId] != null)
        {
            playerTehaiViews[playerId].LayDown(direction);
            Debug.Log($"玩家{playerId}的手牌已{direction}放倒");
        }
        else
        {
            Debug.LogWarning($"TehaiLayDown: 玩家{playerId}的PlayerTehaiView未设置");
        }
    }
    
    // 辅助方法：将Fuuro转换为FuuroType
    private FuuroType ConvertFuuroType(Fuuro fuuro, int currentPlayerId)
    {
        // 根据Fuuro的具体类型来转换
        if (fuuro is FuuroChi chi)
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
        else if (fuuro is FuuroPon pon)
        {
            // 根据来的玩家确定碰的位置
            var relativePosition = (pon.FromPlayerId - currentPlayerId + 4) % 4;
            return relativePosition switch
            {
                1 => FuuroType.PonLeft,   // 下家：左边
                2 => FuuroType.PonMiddle, // 对家：中间
                3 => FuuroType.PonRight,  // 上家：右边
                _ => FuuroType.PonMiddle
            };
        }
        else if (fuuro is FuuroKan kan)
        {
            // 根据来的玩家确定杠的位置
            var relativePosition = (kan.FromPlayerId - currentPlayerId + 4) % 4;
            return relativePosition switch
            {
                1 => FuuroType.MinKanLeft,   // 下家：左边
                2 => FuuroType.MinKanMiddle, // 对家：中间
                3 => FuuroType.MinKanRight,  // 上家：右边
                _ => FuuroType.MinKanMiddle
            };
        }
        else if (fuuro is FuuroAnkan)
        {
            // 暗杠
            return FuuroType.Ankan;
        }
        else
        {
            Debug.LogWarning($"未知的Fuuro类型: {fuuro.GetType().Name}");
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
        // 清空所有玩家的手牌
        foreach (var tehaiView in playerTehaiViews)
        {
            if (tehaiView != null)
                tehaiView.ClearAll();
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
    }
    
    // 便捷方法：获取当前庄家位置
    public int GetOyaPosition()
    {
        return currentOya;
    }
    
    // 便捷方法：获取当前骰子点数
    public int GetDiceValue()
    {
        return currentDice;
    }
    
    // 便捷方法：将指定玩家的手牌立起
    public void TehaiStandUp(int playerId)
    {
        if (playerId < 0 || playerId > 3)
        {
            Debug.LogError($"TehaiStandUp: playerId必须在0-3之间，当前值: {playerId}");
            return;
        }
        
        if (playerTehaiViews[playerId] != null)
        {
            playerTehaiViews[playerId].StandUp();
            Debug.Log($"玩家{playerId}的手牌已立起");
        }
        else
        {
            Debug.LogWarning($"TehaiStandUp: 玩家{playerId}的PlayerTehaiView未设置");
        }
    }
    
    // 便捷方法：将所有玩家的手牌立起
    public void AllTehaiStandUp()
    {
        for (int i = 0; i < 4; i++)
        {
            if (playerTehaiViews[i] != null)
            {
                playerTehaiViews[i].StandUp();
            }
        }
        Debug.Log("所有玩家的手牌已立起");
    }
}