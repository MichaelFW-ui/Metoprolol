using System.Collections.Generic;
using System.Threading.Tasks;

namespace Server.AgentCore
{
    /// <summary>
    /// ServerAgentCore接口 - 管理所有Agent行为
    /// </summary>
    public interface IServerAgentCore
    {
        /// <summary>
        /// Agent管理API
        /// </summary>
        bool RegisterAgent(string playerId);
        bool LoginAgent(string playerId);
        bool AgentCreateRoom(string playerId);
        bool AgentJoinRoom(string playerId, string roomId);
        bool AgentSendNoneEvent(string playerId);

        /// <summary>
        /// Agent生命周期管理
        /// </summary>
        void StartAgentSystem();
        void StopAgentSystem();
        bool IsAgentRunning(string playerId);

        /// <summary>
        /// 获取所有Agent状态
        /// </summary>
        List<string> GetActiveAgents();
        string GetAgentStatus(string playerId);
    }
}