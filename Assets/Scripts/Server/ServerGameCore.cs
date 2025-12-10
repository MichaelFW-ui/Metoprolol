using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Server.AgentCore;
using System;
using UnityEditor;

public class ServerGameCore : MonoBehaviour, IServerGameCore
{
    public IServerAuthCore Auth { get; private set; }
    public IServerRoomCore Room { get; private set; }
    public ServerAgentCore AgentCore { get; private set; }

    private readonly ServerStoredInfo storedInfo = new();
    public ServerStoredInfo StoredInfo => storedInfo;

    float moveOnInterval = 0.05f; // 50ms
    float moveOnAccum;
    void Awake()
    {
        Auth = new ServerAuthCore(storedInfo);
        Room = new ServerRoomCore(storedInfo);
        AgentCore = new ServerAgentCore();

        // 连接RoomCore和AgentCore
        ((ServerRoomCore)Room).SetAgentCore(AgentCore);

        // 启动Agent系统
        AgentCore.StartAgentSystem();
    }

    void OnDestroy()
    {
        AgentCore?.StopAgentSystem();
        AgentCore?.Dispose();
    }

    void Update()
    {
        moveOnAccum += Time.unscaledDeltaTime;   // 用 unscaled，避免暂停/时间缩放影响
        if (moveOnAccum < moveOnInterval) return;
        moveOnAccum = 0f;
        ((ServerRoomCore)Room).CheckAllMoveOn();

    }
    // CLI API实现
    public string GetServerStatus()
    {
        return $"Server Status: Running\n" +
               $"Auth Core Available: {Auth != null}\n" +
               $"Room Core Available: {Room != null}";
    }

    public string GetPlayerInfo(string playerId)
    {
        if (string.IsNullOrEmpty(playerId))
            return "Player ID cannot be empty";

        var roomId = Room?.GetRoomIdForPlayer(playerId);
        if (string.IsNullOrEmpty(roomId))
            return $"Player {playerId} not found or not in any room";

        var members = Room?.GetRoomMembers(roomId) ?? new List<string>();
        var seat = Room?.GetSeatInRoom(playerId, roomId) ?? -1;
        var readyList = Room?.GetReadyPlayers(roomId) ?? new List<string>();
        var isReady = readyList.Contains(playerId);

        return $"Player {playerId}\n" +
               $"  Room: {roomId}\n" +
               $"  Seat: {seat}\n" +
               $"  Ready: {isReady}\n" +
               $"  Room Members: [{string.Join(", ", members)}]";
    }

    public string GetRoomInfo(string roomId)
    {
        if (string.IsNullOrEmpty(roomId))
            return "Room ID cannot be empty";

        var members = Room?.GetRoomMembers(roomId);
        if (members == null || members.Count == 0)
            return $"Room {roomId} not found or empty";

        var readyList = Room?.GetReadyPlayers(roomId) ?? new List<string>();
        var memberInfo = new List<string>();

        foreach (var member in members)
        {
            var seat = Room?.GetSeatInRoom(member, roomId) ?? -1;
            var isReady = readyList.Contains(member);
            memberInfo.Add($"  {member} (Seat {seat}, Ready: {isReady})");
        }

        return $"Room {roomId}\n" +
               $"  Members: {members.Count}/4\n" +
               $"  Ready: {readyList.Count}/4\n" +
               $"  Players:\n{string.Join("\n", memberInfo)}";
    }

    public string ListAllRooms()
    {
        // 这里需要RoomCore提供获取所有房间的方法，暂时返回示例
        return "Active Rooms:\n" +
               "(需要RoomCore提供GetAllRooms方法来具体实现)";
    }

    public string ListAllPlayers()
    {
        // 这里需要AuthCore提供获取所有在线玩家的方法，暂时返回示例
        return "Online Players:\n" +
               "(需要AuthCore提供GetAllOnlinePlayers方法来具体实现)";
    }

    public bool ForceDisconnectPlayer(string playerId)
    {
        if (string.IsNullOrEmpty(playerId))
            return false;

        // 通过ServerNetworkFacade移除玩家连接
        ServerNetworkFacade.Instance?.RemovePlayer(playerId);

        // 从房间中移除玩家
        Room?.PlayerDisconnect(playerId);

        Debug.Log($"[CLI] Force disconnected player: {playerId}");
        return true;
    }

    public bool ForceCloseRoom(string roomId)
    {
        if (string.IsNullOrEmpty(roomId))
            return false;

        var members = Room?.GetRoomMembers(roomId);
        if (members == null || members.Count == 0)
            return false;

        // 将所有玩家移出房间
        foreach (var playerId in members.ToList())
        {
            Room?.LeaveRoom(playerId);
        }

        Debug.Log($"[CLI] Force closed room: {roomId}");
        return true;
    }

    // CLI Agent API实现
    public bool RegisterAgent(string playerId)
    {
        if (string.IsNullOrEmpty(playerId))
        {
            Debug.LogError("[CLI] Agent register failed: playerId cannot be empty");
            return false;
        }

        // 使用Auth注册Agent
        const string defaultPasswordMd5 = "5d41402abc4b2a76b9719d911017c592";
        var authSuccess = Auth?.TryRegister(playerId, defaultPasswordMd5) ?? false;
        if (!authSuccess)
        {
            var loginOk = Auth?.TryLogin(playerId, defaultPasswordMd5) ?? false;
            if (!loginOk)
            {
                Debug.LogError($"[CLI] 代理玩家 {playerId} 注册失败：同名账号存在但密码不匹配");
                return false;
            }

            Debug.Log($"[CLI] 代理玩家 {playerId} 已存在，复用旧账号");
        }

        // 使用AgentCore注册Agent
        var agentSuccess = AgentCore?.RegisterAgent(playerId) ?? false;
        if (agentSuccess)
        {
            Debug.Log($"[CLI] Agent {playerId} registered successfully");
            return true;
        }
        else
        {
            Debug.LogError($"[CLI] Agent {playerId} agent core registration failed");
            return false;
        }
    }

    public bool LoginAgent(string playerId)
    {
        if (string.IsNullOrEmpty(playerId))
        {
            Debug.LogError("[CLI] Agent login failed: playerId cannot be empty");
            return false;
        }

        // 使用Auth登录Agent
        var authSuccess = Auth?.TryLogin(playerId, "5d41402abc4b2a76b9719d911017c592") ?? false;
        if (!authSuccess)
        {
            Debug.LogError($"[CLI] Agent {playerId} auth login failed - may not be registered");
            return false;
        }

        // 使用AgentCore登录Agent
        var agentSuccess = AgentCore?.LoginAgent(playerId) ?? false;
        if (agentSuccess)
        {
            Debug.Log($"[CLI] Agent {playerId} logged in successfully");
            return true;
        }
        else
        {
            Debug.LogError($"[CLI] Agent {playerId} agent core login failed");
            return false;
        }
    }

    public bool AgentCreateRoom(string playerId)
    {
        if (string.IsNullOrEmpty(playerId))
        {
            Debug.LogError("[CLI] Agent create room failed: playerId cannot be empty");
            return false;
        }

        // 检查Agent是否存在
        if (!AgentCore.IsAgentRunning(playerId))
        {
            Debug.LogError($"[CLI] Agent {playerId} create room failed: agent not found or not running");
            return false;
        }

        // 使用RoomCore创建房间（CreateRoom会自动让创建者加入）
        var roomId = Room?.CreateRoom(playerId, MahjongSettings.CreateDefault());
        if (!string.IsNullOrEmpty(roomId))
        {
            // 通知AgentCore
            AgentCore?.AgentJoinRoom(playerId, roomId);

            // 自动设置为Ready状态
            var readySuccess = Room?.SetPlayerReady(playerId, true);
            if (readySuccess == true)
            {
                Debug.Log($"[CLI] Agent {playerId} created room {roomId} (auto-joined) and is ready");
                return true;
            }
            else
            {
                Debug.LogError($"[CLI] Agent {playerId} created room {roomId} but failed to set ready");
                return false;
            }
        }
        else
        {
            Debug.LogError($"[CLI] Agent {playerId} failed to create room");
            return false;
        }
    }

    public bool AgentJoinRoom(string playerId, string roomId)
    {
        if (string.IsNullOrEmpty(playerId) || string.IsNullOrEmpty(roomId))
        {
            Debug.LogError("[CLI] Agent join room failed: playerId and roomId cannot be empty");
            return false;
        }

        // 先加入房间
        var joinSuccess = Room?.JoinRoom(playerId, roomId);
        if (joinSuccess != true)
        {
            Debug.LogError($"[CLI] Agent {playerId} failed to join room {roomId}");
            return false;
        }

        // 通知AgentCore
        AgentCore?.AgentJoinRoom(playerId, roomId);

        // 然后设置为准备状态
        var readySuccess = Room?.SetPlayerReady(playerId, true);
        if (readySuccess == true)
        {
            Debug.Log($"[CLI] Agent {playerId} joined room {roomId} and is ready");
            return true;
        }
        else
        {
            Debug.LogError($"[CLI] Agent {playerId} joined room {roomId} but failed to set ready");
            return false;
        }
    }

    public bool AgentSendNoneEvent(string playerId)
    {
        // 检查Agent是否存在
        if (!AgentCore.IsAgentRunning(playerId))
        {
            Debug.LogError($"[CLI] Agent {playerId} send NoneEvent failed: agent not found or not running");
            return false;
        }

        // 获取玩家所在的房间ID
        var roomId = Room?.GetRoomIdForPlayer(playerId);
        if (string.IsNullOrEmpty(roomId))
        {
            Debug.LogError($"[CLI] Agent {playerId} send NoneEvent failed: player not in any room");
            return false;
        }

        try
        {
            // 直接调用ServerRoomCore的OnMjaiAction方法，模拟Agent发送NoneEvent
            var noneEvent = new NoneEvent();
            var expectedSeq = Room.GetCurSeq(roomId) + 1; // 获取当前房间序列号+1

            Room.OnMjaiAction(playerId, noneEvent, expectedSeq, roomId);

            Debug.Log($"[CLI] Agent {playerId} sent NoneEvent (seq: {expectedSeq}) to room {roomId}");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[CLI] Agent {playerId} failed to send NoneEvent: {ex.Message}");
            return false;
        }
    }

    public bool AutoJoinThree(string roomId)
    {
        RegisterAgent("agent1");
        RegisterAgent("agent2");
        RegisterAgent("agent3");
        LoginAgent("agent1");
        LoginAgent("agent2");
        LoginAgent("agent3");
        bool Ok = true;
        Ok &= AgentJoinRoom("agent1", roomId);
        Ok &= AgentJoinRoom("agent2", roomId);
        Ok &= AgentJoinRoom("agent3", roomId);
        return Ok;
    }
}
