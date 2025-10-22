using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using Networking.Protocol;
using Newtonsoft.Json;
using System.Text.RegularExpressions;
using UnityEngine.TerrainTools;

#if !UNITY_SERVER
/// <summary>
/// 完整的MatchMjaiPresenter测试工具
/// 使用sample.json模拟服务器发送完整的游戏事件流
/// 测试MatchMjaiPresenter处理复杂事件序列的能力
/// </summary>
public sealed class TestAllUI : MonoBehaviour
{
    
    [Header("核心组件引用")]
    private MatchMjaiPresenter matchPresenter;
    private ClientGameStatus gameStatus;
    private PlayerState playerState;

    [Header("UI组件引用（用于验证）")]
    [SerializeField] private PlayerTehaiUIView tehaiView;
    [SerializeField] private TableView tableView;
    [SerializeField] private ButtonPanelLayout buttonPanel;

    [Header("测试配置")]
    [SerializeField] private bool autoStartOnAwake = false;
    [SerializeField] private float eventPlayInterval = 0.5f;
    [SerializeField] private bool enableStepMode = false;
    [SerializeField] private int currentStepIndex = 0;

    [Header("测试数据")]
    [SerializeField] private string jsonFileName = "sample";
    [SerializeField] private bool enableDetailedLogging = true;

    // 测试状态
    private List<MjaiEvent> allEvents;
    private int currentEventIndex = 0;
    private bool isPlaying = false;
    private Coroutine playRoutine;
    private string testRoomId = "test-room-001";
    private IReadOnlyDictionary<string, int> playerMapping;

    // 常量定义
    private const KeyCode KEY_PLAY_PAUSE = KeyCode.Space;
    private const KeyCode KEY_STEP = KeyCode.RightArrow;
    private const KeyCode KEY_RESET = KeyCode.R;
    private const KeyCode KEY_RESTART = KeyCode.F5;

    #region Unity生命周期

    void Awake()
    {
        InitializeComponents();
        InitializePlayerMapping();

        if (autoStartOnAwake)
        {
            LoadTestData();
        }
    }

    void Start()
    {
        if (!ValidateComponents())
            return;

        if (!autoStartOnAwake)
        {
            LoadTestData();
        }

        SetupPresenter();

        if (enableDetailedLogging)
        {
            Debug.Log("[TestAllUI] 初始化完成，按空格键开始播放事件流");
            Debug.Log("[TestAllUI] 控制键：空格=播放/暂停，右箭头=单步，R=重置，F5=重新开始");
        }
    }

    void Update()
    {
        HandleInput();
    }

    void OnDestroy()
    {
        StopPlayback();
    }

    #endregion

    #region 初始化和验证

    /// <summary>
    /// 初始化玩家映射（当前玩家为0号位）
    /// </summary>
    private void InitializePlayerMapping()
    {
        playerMapping = new ReadOnlyDictionary<string, int>(new Dictionary<string, int>
        {
            { "player-0", 0 },  // 当前玩家（客户端）
            { "player-1", 1 },
            { "player-2", 2 },
            { "player-3", 3 }
        });
    }

    /// <summary>
    /// 手动创建核心组件实例
    /// </summary>
    private void InitializeComponents()
    {
        try
        {
            // 创建ClientGameStatus实例
            gameStatus = new ClientGameStatus();
            gameStatus.SetSelfPlayerId("player-2");

            // 创建PlayerState实例
            playerState = new PlayerState(2);

            // 创建MatchMjaiPresenter实例
            matchPresenter = new MatchMjaiPresenter(gameStatus, playerState);

            if (enableDetailedLogging)
            {
                Debug.Log("[TestAllUI] 核心组件初始化完成");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[TestAllUI] 组件初始化失败: {ex.Message}", this);
        }
    }

    /// <summary>
    /// 验证必要的组件引用
    /// </summary>
    private bool ValidateComponents()
    {
        if (matchPresenter == null)
        {
            Debug.LogError("[TestAllUI] MatchMjaiPresenter 未正确初始化！", this);
            return false;
        }

        if (gameStatus == null)
        {
            Debug.LogError("[TestAllUI] ClientGameStatus 未正确初始化！", this);
            return false;
        }

        if (playerState == null)
        {
            Debug.LogError("[TestAllUI] PlayerState 未正确初始化！", this);
            return false;
        }

        if (enableDetailedLogging)
        {
            Debug.Log("[TestAllUI] 组件验证通过");
        }

        return true;
    }

    /// <summary>
    /// 设置Presenter
    /// </summary>
    private void SetupPresenter()
    {
        // 设置动作分发器（MOCK）
        matchPresenter.BindActionDispatcher(OnMjaiActionDispatched);

        // 绑定视图（如果可用）
        if (tehaiView != null && tableView != null)
        {
            // 尝试获取其他必要的UI组件
            var tenpaiPresenter = GetComponentInChildren<PlayerTehaiTenpaiPresenter>();
            var tenpaiListView = GetComponentInChildren<TenpaiListView>();
            var infoButtonListView = GetComponentInChildren<InfoButtonListView>();
            var tenpaiPanelView = GetComponentInChildren<TenpaiPanelView>(true);
            var seisanPanelView = GetComponentInChildren<SeisanPanelView>(true);
            var deltaPanelView = GetComponentInChildren<RoundDeltaPanelView>(true);
            var summaryPanelView = GetComponentInChildren<MatchSummaryPanelView>(true);

            matchPresenter.BindViews(
                tehaiView,
                tenpaiPresenter,
                tenpaiListView,
                buttonPanel,
                infoButtonListView,
                tableView,
                tenpaiPanelView,
                seisanPanelView,
                deltaPanelView,
                summaryPanelView
            );

            if (enableDetailedLogging)
            {
                Debug.Log("[TestAllUI] 视图组件绑定完成");
            }
        }

        // 通知游戏开始
        matchPresenter.HandleGameStarted(testRoomId, "test-game-001", playerMapping);

        if (enableDetailedLogging)
        {
            Debug.Log($"[TestAllUI] Presenter设置完成，房间ID: {testRoomId}");
        }
    }

    #endregion

    #region 测试数据加载

    /// <summary>
    /// 从Resources文件夹加载测试数据
    /// </summary>
    private void LoadTestData()
    {
        try
        {
            TextAsset jsonAsset = Resources.Load<TextAsset>(jsonFileName);
            if (jsonAsset == null)
            {
                Debug.LogError($"[TestAllUI] 无法在Resources文件夹中找到 {jsonFileName}.json", this);
                return;
            }

            string jsonContent = jsonAsset.text;
            ParseJsonEvents(jsonContent);

            if (enableDetailedLogging)
            {
                Debug.Log($"[TestAllUI] 成功加载 {allEvents?.Count ?? 0} 个事件");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[TestAllUI] 加载测试数据失败: {ex.Message}", this);
        }
    }

    /// <summary>
    /// 解析JSON事件字符串
    /// </summary>
    private void ParseJsonEvents(string jsonContent)
    {
        allEvents = new List<MjaiEvent>();
        string[] lines = jsonContent.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

        foreach (string lineRaw in lines)
        {
            string line = lineRaw.Trim();
            if (string.IsNullOrEmpty(line))
                continue;

            try
            {
                var mjaiEvent = MjaiEvent.Parse(line);
                allEvents.Add(mjaiEvent);

                if (enableDetailedLogging && allEvents.Count <= 5) // 只记录前5个事件的详细信息
                {
                    Debug.Log($"[TestAllUI] 解析事件 {allEvents.Count}: {mjaiEvent.Type}");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TestAllUI] 解析事件失败，跳过: {line.Substring(0, Math.Min(50, line.Length))}... 错误: {ex.Message}");
            }
        }
    }

    #endregion

    #region 事件播放控制

    /// <summary>
    /// 处理用户输入
    /// </summary>
    private void HandleInput()
    {
        if (Input.GetKeyDown(KEY_PLAY_PAUSE))
        {
            TogglePlayback();
        }
        else if (Input.GetKeyDown(KEY_STEP))
        {
            PlayNextEvent();
        }
        else if (Input.GetKeyDown(KEY_RESET))
        {
            ResetPlayback();
        }
        else if (Input.GetKeyDown(KEY_RESTART))
        {
            RestartTest();
        }
    }

    /// <summary>
    /// 切换播放/暂停状态
    /// </summary>
    private void TogglePlayback()
    {
        if (isPlaying)
        {
            StopPlayback();
        }
        else
        {
            StartPlayback();
        }
    }

    /// <summary>
    /// 开始播放事件流
    /// </summary>
    private void StartPlayback()
    {
        if (allEvents == null || allEvents.Count == 0)
        {
            Debug.LogWarning("[TestAllUI] 没有可用的事件数据", this);
            return;
        }

        if (currentEventIndex >= allEvents.Count)
        {
            Debug.Log("[TestAllUI] 事件流已播放完毕，重新开始");
            currentEventIndex = 0;
        }

        isPlaying = true;
        playRoutine = StartCoroutine(PlayEventRoutine());

        if (enableDetailedLogging)
        {
            Debug.Log($"[TestAllUI] 开始播放事件流，从第 {currentEventIndex + 1}/{allEvents.Count} 个事件开始");
        }
    }

    /// <summary>
    /// 停止播放
    /// </summary>
    private void StopPlayback()
    {
        isPlaying = false;
        if (playRoutine != null)
        {
            StopCoroutine(playRoutine);
            playRoutine = null;
        }

        if (enableDetailedLogging)
        {
            Debug.Log("[TestAllUI] 播放已停止");
        }
    }

    /// <summary>
    /// 播放下一个事件
    /// </summary>
    private void PlayNextEvent()
    {
        if (allEvents == null || currentEventIndex >= allEvents.Count)
        {
            Debug.LogWarning("[TestAllUI] 没有更多事件可播放", this);
            return;
        }

        PlaySingleEvent(currentEventIndex);
        currentEventIndex++;
    }

    /// <summary>
    /// 事件播放协程
    /// </summary>
    private System.Collections.IEnumerator PlayEventRoutine()
    {
        while (isPlaying && currentEventIndex < allEvents.Count)
        {
            PlaySingleEvent(currentEventIndex);
            currentEventIndex++;

            // 检查是否启用了单步模式
            if (enableStepMode)
            {
                isPlaying = false;
                break;
            }

            yield return new WaitForSeconds(eventPlayInterval);
        }

        if (currentEventIndex >= allEvents.Count)
        {
            StopPlayback();
            Debug.Log("[TestAllUI] 所有事件播放完成！");
        }
    }

    /// <summary>
    /// 播放单个事件
    /// </summary>
    private void PlaySingleEvent(int eventIndex)
    {
        if (eventIndex < 0 || eventIndex >= allEvents.Count)
            return;

        var mjaiEvent = allEvents[eventIndex];

        // try
        {
            SimulatePlayerInteraction(mjaiEvent);
            // 创建事件批次（单个事件）
            var batch = new MjaiBatchDto
            {
                RoomId = testRoomId,
                FromSeq = eventIndex,
                ToSeq = eventIndex,
                JsonEvents = new List<string> { JsonConvert.SerializeObject(mjaiEvent) }
            };
            Debug.Log($"准备播放{eventIndex} {mjaiEvent.Type}");

            // 发送给Presenter
            var eventsList = new List<MjaiEvent> { mjaiEvent };
            matchPresenter.HandleMjaiBatch(batch, eventsList);

            if (enableDetailedLogging)
            {
                string eventInfo = $"事件 {eventIndex + 1}/{allEvents.Count}: {mjaiEvent.Type}";
                if (mjaiEvent.Actor().HasValue)
                {
                    eventInfo += $" (Actor: {mjaiEvent.Actor().Value})";
                }
                Debug.Log($"[TestAllUI] 播放 {eventInfo}");
            }

            // 验证UI状态（可选）
            // ValidateUIState(mjaiEvent);
        }
        // catch (Exception ex)
        // {
        //     Debug.LogError($"[TestAllUI] 播放事件 {eventIndex} 失败: {ex.Message}");
        // }
    }

    /// <summary>
    /// 验证UI状态（简单验证）
    /// </summary>
    private void ValidateUIState(MjaiEvent mjaiEvent)
    {
        try
        {
            // 这里可以添加UI状态验证逻辑
            // 例如检查手牌数量、牌河状态等
            if (mjaiEvent is TsumoEvent tsumo && tsumo.actor == 0)
            {
                // 验证摸牌后手牌数量
                // if (tehaiView != null && tehaiView.ActiveTileCount != 14)
                // {
                //     Debug.LogWarning($"[TestAllUI] 摸牌后手牌数量异常: {tehaiView.ActiveTileCount}");
                // }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[TestAllUI] UI状态验证失败: {ex.Message}");
        }
    }

    #endregion

    #region 控制和重置

    /// <summary>
    /// 重置播放状态
    /// </summary>
    private void ResetPlayback()
    {
        StopPlayback();
        currentEventIndex = 0;

        if (enableDetailedLogging)
        {
            Debug.Log("[TestAllUI] 播放状态已重置");
        }
    }

    /// <summary>
    /// 重新开始测试
    /// </summary>
    private void RestartTest()
    {
        ResetPlayback();
        LoadTestData();
        SetupPresenter();

        if (enableDetailedLogging)
        {
            Debug.Log("[TestAllUI] 测试已重新开始");
        }
    }

    #endregion

    #region 模拟玩家操作

    private void SimulatePlayerInteraction(MjaiEvent mjaiEvent)
    {
        if (mjaiEvent == null || matchPresenter == null || playerState == null)
        {
            return;
        }

        if (mjaiEvent is RyukyokuEvent ryukyoku &&
            ryukyoku.TypeReason == RyukyokuEvent.RyukyokuType.NineTerminals &&
            playerState.lastCans.canRyukyoku)
        {
            SimulateActionButton(ButtonType.Ryukyoku, Array.Empty<Tile>());
            return;
        }

        var actor = mjaiEvent.Actor();
        if (!actor.HasValue || actor.Value != playerState.playerId)
        {
            return;
        }

        switch (mjaiEvent)
        {
            case DahaiEvent dahai:
                SimulateDiscard(dahai);
                break;
            case ChiEvent chi:
                SimulateActionButton(ButtonType.Chi, BuildTileArray(chi.consumed));
                break;
            case PonEvent pon:
                SimulateActionButton(ButtonType.Pon, BuildTileArray(pon.consumed));
                break;
            case DaiminkanEvent daiminkan:
                SimulateActionButton(ButtonType.Kan, BuildTileArrayWithExtra(daiminkan.consumed, daiminkan.pai));
                break;
            case KakanEvent kakan:
                SimulateActionButton(ButtonType.Kan, BuildTileArrayWithExtra(kakan.consumed, kakan.pai));
                break;
            case AnkanEvent ankan:
                SimulateActionButton(ButtonType.Kan, BuildTileArray(ankan.consumed));
                break;
            case ReachEvent:
                SimulateActionButton(ButtonType.Riichi, Array.Empty<Tile>());
                break;
            case HoraEvent hora:
                if (hora.actor == hora.target)
                {
                    SimulateActionButton(ButtonType.Tsumo, Array.Empty<Tile>());
                }
                else
                {
                    SimulateActionButton(ButtonType.Ron, Array.Empty<Tile>());
                }
                break;
        }
    }

    private void SimulateDiscard(DahaiEvent dahai)
    {
        Debug.Log("AAA");
        if (tehaiView == null)
        {
            return;
        }

        Debug.Log("AAA");
        var images = tehaiView.GetTileImages();
        if (images == null || images.Count == 0)
        {
            return;
        }

        Debug.Log("AAA");
        int targetIndex = -1;

        if (dahai.tsumogiri)
        {
            targetIndex = tehaiView.ActiveTileCount - 1;
            if (targetIndex >= 0 && targetIndex < images.Count)
            {
                var tileImage = images[targetIndex];
            }
        }
        else
        {
            var targetTile = new Tile(dahai.pai);
            string targetBase = targetTile.ToString();
            for (int i = 0; i < images.Count; i++)
            {
                var image = images[i];
                string code = !string.IsNullOrEmpty(image.code)
                    ? image.code
                    : image.tile != null ? image.tile.ToString() : null;

                if (string.IsNullOrEmpty(code))
                {
                    continue;
                }

                if (code == dahai.pai)
                {
                    targetIndex = i;
                    break;
                }
            }
        }

        Debug.Log("AAA");
        if (targetIndex < 0)
        {
            Debug.LogWarning($"[TestAllUI] 无法定位到待打出的牌 {dahai.pai}，tsumogiri={dahai.tsumogiri}");
            return;
        }
        Debug.Log($"target index {targetIndex}");
        matchPresenter.ApplyHandTileClick(dahai.pai, targetIndex);
    }

    private void SimulateActionButton(ButtonType type, Tile[] tiles)
    {
        var payload = tiles ?? Array.Empty<Tile>();
        matchPresenter.HandleActionButton(type, payload);
    }

    private Tile[] BuildTileArray(IEnumerable<string> codes)
    {
        if (codes == null)
        {
            return Array.Empty<Tile>();
        }

        var list = new List<Tile>();
        foreach (var code in codes)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                continue;
            }

            list.Add(new Tile(code));
        }
        return list.ToArray();
    }

    private Tile[] BuildTileArrayWithExtra(IEnumerable<string> codes, string extra)
    {
        var combined = new List<string>();
        if (codes != null)
        {
            combined.AddRange(codes);
        }

        if (!string.IsNullOrWhiteSpace(extra))
        {
            combined.Add(extra);
        }

        return BuildTileArray(combined);
    }

    #endregion

    #region MOCK动作处理

    /// <summary>
    /// MOCK动作分发器（接收Presenter发送的动作）
    /// </summary>
    private void OnMjaiActionDispatched(MjaiEvent action)
    {
        if (enableDetailedLogging)
        {
            Debug.Log($"[TestAllUI] 收到动作: {action.Type}");
            if (action.Actor().HasValue)
            {
                Debug.Log($"[TestAllUI] 动作发送者: {action.Actor().Value}");
            }
        }

        // 在真实环境中，这里会将动作发送给服务器
        // 在测试环境中，我们只记录动作，不实际发送
    }

    #endregion

    #region 调试和诊断

    /// <summary>
    /// 获取当前播放状态信息
    /// </summary>
    [ContextMenu("获取播放状态")]
    public void LogPlaybackStatus()
    {
        Debug.Log($"=== TestAllUI 播放状态 ===");
        Debug.Log($"总事件数: {allEvents?.Count ?? 0}");
        Debug.Log($"当前事件索引: {currentEventIndex}");
        Debug.Log($"播放状态: {(isPlaying ? "播放中" : "已停止")}");
        Debug.Log($"单步模式: {enableStepMode}");
        Debug.Log($"播放间隔: {eventPlayInterval}秒");

        if (allEvents != null && currentEventIndex < allEvents.Count)
        {
            var nextEvent = allEvents[currentEventIndex];
            Debug.Log($"下一个事件: {nextEvent.Type}");
        }
        Debug.Log($"========================");
    }

    /// <summary>
    /// 列出所有事件类型
    /// </summary>
    [ContextMenu("列出事件类型")]
    public void LogEventTypes()
    {
        if (allEvents == null || allEvents.Count == 0)
        {
            Debug.Log("[TestAllUI] 没有事件数据");
            return;
        }

        var typeGroups = allEvents.GroupBy(e => e.Type)
                                 .OrderBy(g => g.Key)
                                 .ToDictionary(g => g.Key, g => g.Count());

        Debug.Log("=== 事件类型统计 ===");
        foreach (var kvp in typeGroups)
        {
            Debug.Log($"{kvp.Key}: {kvp.Value}次");
        }
        Debug.Log("==================");
    }

    #endregion

    #region 公共接口

    /// <summary>
    /// 设置播放间隔
    /// </summary>
    public void SetPlayInterval(float interval)
    {
        eventPlayInterval = Mathf.Max(0.1f, interval);
        if (enableDetailedLogging)
        {
            Debug.Log($"[TestAllUI] 播放间隔已设置为 {eventPlayInterval}秒");
        }
    }

    /// <summary>
    /// 启用/禁用单步模式
    /// </summary>
    public void SetStepMode(bool enable)
    {
        enableStepMode = enable;
        if (enable && isPlaying)
        {
            StopPlayback();
        }
        if (enableDetailedLogging)
        {
            Debug.Log($"[TestAllUI] 单步模式已{(enable ? "启用" : "禁用")}");
        }
    }

    /// <summary>
    /// 跳转到指定事件索引
    /// </summary>
    public void JumpToEvent(int eventIndex)
    {
        if (allEvents == null || eventIndex < 0 || eventIndex >= allEvents.Count)
        {
            Debug.LogWarning($"[TestAllUI] 无效的事件索引: {eventIndex}");
            return;
        }

        currentEventIndex = eventIndex;
        if (enableDetailedLogging)
        {
            Debug.Log($"[TestAllUI] 跳转到事件 {eventIndex + 1}/{allEvents.Count}");
        }
    }

    #endregion
}
#endif
