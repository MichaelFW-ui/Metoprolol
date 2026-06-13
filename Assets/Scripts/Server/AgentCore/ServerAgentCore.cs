using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Networking.Protocol;

namespace Server.AgentCore
{
    /// <summary>
    /// ServerAgentCore实现 - 管理所有Agent行为，运行在子线程中
    /// </summary>
    public sealed class ServerAgentCore : IServerAgentCore, IDisposable
    {
        private readonly AgentMessageBus _messageBus;
        private readonly ConcurrentDictionary<string, RiichiAgent> _agents;
        private readonly ConcurrentDictionary<string, AgentContext> _agentContexts;
        private volatile bool _isRunning;
        private Task _agentProcessingTask;
        private long _globalSeqCounter = 0;

        public ServerAgentCore()
        {
            _messageBus = new AgentMessageBus();
            _agents = new ConcurrentDictionary<string, RiichiAgent>();
            _agentContexts = new ConcurrentDictionary<string, AgentContext>();

            // 订阅消息总线
            _messageBus.OnMessageReceived += HandleAgentMessage;
        }

        #region IServerAgentCore Implementation

        public bool RegisterAgent(string playerId)
        {
            if (string.IsNullOrEmpty(playerId))
            {
                Debug.LogError("[ServerAgentCore] Agent register failed: playerId cannot be empty");
                return false;
            }

            try
            {
                if (_agents.TryGetValue(playerId, out var existingAgent))
                {
                    EnsureAgentContext(playerId, existingAgent._playerState.playerId);
                    Debug.Log($"[ServerAgentCore] Agent {playerId} already registered, reuse existing instance");
                    return true;
                }

                const byte agentPlayerId = 0;
                var agent = new RiichiAgent(agentPlayerId);

                if (_agents.TryAdd(playerId, agent))
                {
                    EnsureAgentContext(playerId, agentPlayerId);
                    Debug.Log($"[ServerAgentCore] Agent {playerId} registered successfully (agentId: {agentPlayerId})");
                    return true;
                }

                if (_agents.TryGetValue(playerId, out existingAgent))
                {
                    EnsureAgentContext(playerId, existingAgent._playerState.playerId);
                    Debug.LogWarning($"[ServerAgentCore] Agent {playerId} registration raced, using existing instance");
                    return true;
                }

                Debug.LogError($"[ServerAgentCore] Agent {playerId} registration failed - unknown reason");
                return false;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ServerAgentCore] Failed to register agent {playerId}: {ex.Message}");
                return false;
            }
        }

        private void EnsureAgentContext(string playerId, byte agentPlayerId)
        {
            _agentContexts.AddOrUpdate(
                playerId,
                _ => new AgentContext
                {
                    PlayerId = playerId,
                    AgentPlayerId = agentPlayerId,
                    IsActive = false,
                    RoomId = string.Empty,
                    LastSeq = -1
                },
                (_, existing) =>
                {
                    existing.PlayerId = playerId;
                    existing.AgentPlayerId = agentPlayerId;
                    return existing;
                });
        }

        public void AgentSetInGameId(IReadOnlyDictionary<string, int> playerInGameIds)
        {
            foreach (var id in playerInGameIds.Keys)
            {
                if (IsAgentPlayer(id))
                {
                    var inGameId = (byte)playerInGameIds[id];
                    _agents[id]._playerState.playerId = inGameId;
                    EnsureAgentContext(id, inGameId);
                    Debug.Log($"[ServerAgentCore] Agent {id} in-game id set to {inGameId}");
                }
            }
        }

        public bool LoginAgent(string playerId)
        {
            if (!_agents.ContainsKey(playerId))
            {
                Debug.LogError($"[ServerAgentCore] Agent {playerId} login failed - not registered");
                return false;
            }

            if (_agentContexts.TryGetValue(playerId, out var context))
            {
                context.IsActive = true;
                Debug.Log($"[ServerAgentCore] Agent {playerId} logged in successfully");
                return true;
            }

            return false;
        }

        public bool AgentCreateRoom(string playerId)
        {
            // Agent创建房间的逻辑与ServerGameCore相同，但这里只是标记
            if (_agentContexts.TryGetValue(playerId, out var context))
            {
                context.RoomId = $"auto-room-{DateTime.UtcNow.Ticks}";
                Debug.Log($"[ServerAgentCore] Agent {playerId} would create room (handled by RoomCore)");
                return true;
            }
            return false;
        }

        public bool AgentJoinRoom(string playerId, string roomId)
        {
            if (_agentContexts.TryGetValue(playerId, out var context))
            {
                context.RoomId = roomId;
                Debug.Log($"[ServerAgentCore] Agent {playerId} joined room {roomId}");
                return true;
            }
            return false;
        }

        
        public void StartAgentSystem()
        {
            if (_isRunning) return;

            _isRunning = true;
            _messageBus.Start();
            _agentProcessingTask = Task.Run(ProcessAgentTasksAsync);

            Debug.Log("[ServerAgentCore] Agent system started");
        }

        public void StopAgentSystem()
        {
            if (!_isRunning) return;

            _isRunning = false;
            _messageBus.Stop();

            try
            {
                _agentProcessingTask?.Wait(TimeSpan.FromSeconds(5));
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ServerAgentCore] Error stopping agent processing: {ex.Message}");
            }

            Debug.Log("[ServerAgentCore] Agent system stopped");
        }

        public bool IsAgentRunning(string playerId)
        {
            return _agents.ContainsKey(playerId) && _isRunning;
        }

        public List<string> GetActiveAgents()
        {
            return _agentContexts.Where(kvp => kvp.Value.IsActive)
                                 .Select(kvp => kvp.Key)
                                 .ToList();
        }

        public string GetAgentStatus(string playerId)
        {
            if (_agentContexts.TryGetValue(playerId, out var context))
            {
                return $"Agent {playerId}: Active={context.IsActive}, Room={context.RoomId}, LastSeq={context.LastSeq}";
            }
            return $"Agent {playerId}: Not found";
        }

        #endregion

        #region Message Handling

        /// <summary>
        /// 处理来自消息总线的Agent消息
        /// </summary>
        private void HandleAgentMessage(AgentMessage message)
        {
            if (!_agents.TryGetValue(message.PlayerId, out var agent))
            {
                Debug.LogWarning($"[ServerAgentCore] Agent {message.PlayerId} not found for message processing");
                return;
            }

            try
            {
                // 使用RiichiAgent决策动作
                var responseEvent = agent.DecideAction(message.MjaiEvent);
                Debug.Log(
                    $"[ServerAgentCore] Agent {message.PlayerId} handled {message.MjaiEvent?.Type} " +
                    $"(eventActor={message.MjaiEvent?.Actor()?.ToString() ?? "null"}, seq={message.CurrentSendingSeq}, " +
                    $"agentPlayerId={agent._playerState.playerId}, lastCans={agent._playerState.lastCans}, " +
                    $"response={responseEvent?.Type ?? "null"})");

                var shouldReplyNoneForFlow = message.MjaiEvent?.Type == MjaiEvent.EventTypes.EndKyoku &&
                                             responseEvent?.Type == MjaiEvent.EventTypes.None;
                if (!agent._playerState.lastCans.CanAct && !shouldReplyNoneForFlow)
                {
                    Debug.Log(
                        $"[ServerAgentCore] Agent {message.PlayerId} has no action after {message.MjaiEvent?.Type} " +
                        $"(seq={message.CurrentSendingSeq}), skip response");
                    return;
                }

                // 计算响应序号（收到什么就回复什么+1）
                var responseSeq = message.CurrentSendingSeq + 1;

                // 更新Agent上下文
                if (_agentContexts.TryGetValue(message.PlayerId, out var context))
                {
                    context.LastSeq = responseSeq;
                }

                // 发送响应到RoomCore
                SendResponseToRoomCore(new AgentResponse
                {
                    PlayerId = message.PlayerId,
                    ResponseEvent = responseEvent,
                    ResponseSeq = responseSeq,
                    RoomId = message.RoomId,
                    Timestamp = DateTime.UtcNow
                });

                Debug.Log($"[ServerAgentCore] Agent {message.PlayerId} responded with {responseEvent.Type} (seq: {responseSeq})");
            }
            catch (Exception ex)
            {
                Debug.LogError(
                    $"[ServerAgentCore] Agent {message.PlayerId} 处理 {message.MjaiEvent?.Type} 失败，" +
                    $"eventActor={message.MjaiEvent?.Actor()?.ToString() ?? "null"}, " +
                    $"seq={message.CurrentSendingSeq}, room={message.RoomId}, " +
                    $"agentPlayerId={agent._playerState.playerId}, lastCans={agent._playerState.lastCans}");
                Debug.LogException(ex);
            }
        }

        /// <summary>
        /// 发送Agent响应到RoomCore
        /// </summary>
        private void SendResponseToRoomCore(AgentResponse response)
        {
            // 这里需要调用RoomCore的OnMjaiAction方法来处理Agent的响应
            // 由于我们在子线程中，需要使用Main Thread Dispatcher
            MainThreadDispatcher.Post(() =>
            {
                try
                {
                    // 这里需要获取RoomCore实例，可能需要通过依赖注入或者其他方式
                    // 暂时通过静态方式或者事件系统来处理
                    OnAgentResponseReady?.Invoke(response);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[ServerAgentCore] Error sending response to RoomCore: {ex.Message}");
                }
            });
        }

        #endregion

        #region Background Processing

        /// <summary>
        /// 后台任务处理（用于定时任务、状态检查等）
        /// </summary>
        private async Task ProcessAgentTasksAsync()
        {
            while (_isRunning)
            {
                try
                {
                    // 可以在这里添加周期性任务，比如：
                    // - 检查Agent健康状态
                    // - 清理不活跃的Agent
                    // - 统计信息收集等

                    await Task.Delay(1000); // 每秒检查一次
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[ServerAgentCore] Error in background processing: {ex.Message}");
                    await Task.Delay(1000); // 出错后等待1秒再继续
                }
            }
        }

        #endregion

        #region Events

        /// <summary>
        /// 当Agent响应准备就绪时触发
        /// </summary>
        public event Action<AgentResponse> OnAgentResponseReady;

        #endregion

        public void SendNoneEvent(string playerId, string roomId, long responseSeq)
        {
            if (!IsAgentRunning(playerId))
            {
                return;
            }

            if (_agentContexts.TryGetValue(playerId, out var context))
            {
                context.LastSeq = responseSeq;
            }

            SendResponseToRoomCore(new AgentResponse
            {
                PlayerId = playerId,
                ResponseEvent = new NoneEvent(),
                ResponseSeq = responseSeq,
                RoomId = roomId,
                Timestamp = DateTime.UtcNow
            });
        }

        #region Public Accessors

        /// <summary>
        /// 获取消息总线实例（供RoomCore使用）
        /// </summary>
        public AgentMessageBus MessageBus => _messageBus;

        /// <summary>
        /// 检查playerId是否为Agent（全小写且包含"agent"）
        /// </summary>
        public static bool IsAgentPlayer(string playerId)
        {
            return !string.IsNullOrEmpty(playerId) &&
                   playerId.Contains("agent") &&
                   playerId.ToLower() == playerId;
        }

        #endregion

        public void Dispose()
        {
            StopAgentSystem();
            _messageBus?.Dispose();
        }
    }

    /// <summary>
    /// Agent上下文信息
    /// </summary>
    public class AgentContext
    {
        public string PlayerId { get; set; }
        public byte AgentPlayerId { get; set; }
        public bool IsActive { get; set; }
        public string RoomId { get; set; }
        public long LastSeq { get; set; }
        public DateTime LastActivity { get; set; }
    }
}
