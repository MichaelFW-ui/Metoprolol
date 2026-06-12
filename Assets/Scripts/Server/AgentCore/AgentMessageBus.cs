using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;

namespace Server.AgentCore
{
    /// <summary>
    /// Agent消息总线 - 连接RoomCore和ServerAgentCore
    /// </summary>
    public sealed class AgentMessageBus : IDisposable
    {
        private readonly ConcurrentQueue<AgentMessage> _messageQueue = new();
        private readonly SemaphoreSlim _semaphore = new(0, int.MaxValue);
        private volatile bool _isRunning = false;
        private Task _processingTask;

        public event Action<AgentMessage> OnMessageReceived;

        /// <summary>
        /// 启动消息总线处理
        /// </summary>
        public void Start()
        {
            if (_isRunning) return;

            _isRunning = true;
            _processingTask = Task.Run(ProcessMessagesAsync);
        }

        /// <summary>
        /// 停止消息总线
        /// </summary>
        public void Stop()
        {
            _isRunning = false;
            _semaphore.Release(); // 唤醒处理任务以退出
            _processingTask?.Wait(TimeSpan.FromSeconds(5));
        }

        /// <summary>
        /// 发送消息给Agent处理
        /// </summary>
        public void SendMessageToAgent(string playerId, MjaiEvent mjaiEvent, long CurrentSendingSeq, string roomId)
        {
            var message = new AgentMessage
            {
                PlayerId = playerId,
                MjaiEvent = mjaiEvent,
                CurrentSendingSeq = CurrentSendingSeq,
                RoomId = roomId,
                Timestamp = DateTime.UtcNow
            };

            _messageQueue.Enqueue(message);
            _semaphore.Release();

            UnityEngine.Debug.Log($"[AgentMessageBus] Sent message to agent {playerId}: {mjaiEvent.Type} (seq: {CurrentSendingSeq})");
        }

        /// <summary>
        /// 异步处理消息
        /// </summary>
        private async Task ProcessMessagesAsync()
        {
            while (_isRunning)
            {
                await _semaphore.WaitAsync();

                if (!_isRunning) break;

                if (_messageQueue.TryDequeue(out var message))
                {
                    try
                    {
                        OnMessageReceived?.Invoke(message);
                    }
                    catch (Exception ex)
                    {
                        UnityEngine.Debug.LogError(
                            $"[AgentMessageBus] 处理 Agent 消息异常，player={message.PlayerId}, " +
                            $"event={message.MjaiEvent?.Type}, seq={message.CurrentSendingSeq}, room={message.RoomId}");
                        UnityEngine.Debug.LogException(ex);
                    }
                }
            }
        }

        public void Dispose()
        {
            Stop();
            _semaphore?.Dispose();
        }
    }

    /// <summary>
    /// Agent消息结构
    /// </summary>
    public struct AgentMessage
    {
        public string PlayerId;
        public MjaiEvent MjaiEvent;
        public long CurrentSendingSeq;
        public string RoomId;
        public DateTime Timestamp;
    }

    /// <summary>
    /// Agent响应结构
    /// </summary>
    public struct AgentResponse
    {
        public string PlayerId;
        public MjaiEvent ResponseEvent;
        public long ResponseSeq;
        public string RoomId;
        public DateTime Timestamp;
    }
}
