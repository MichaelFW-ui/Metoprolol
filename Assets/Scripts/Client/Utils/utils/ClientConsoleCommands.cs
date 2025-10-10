#if !UNITY_SERVER
// Assets/Scripts/Client/Utils/utils/ClientConsoleCommands.cs
using UnityEngine;
using IngameDebugConsole;
using System;
using System.Threading.Tasks;
using Networking.Protocol;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
public class ClientConsoleCommands : MonoBehaviour
{
    // --- 客户端状态管理 ---
    private static string _currentRoomId = "";
    private static string _playerId = "";

    // 引用核心服务组件
    private ClientGameCore _gameCore;
    private IAuthService _authService;
    private ILobbyService _lobbyService;
    private IMatchService _matchService;

    private void Start()
    {
        // 获取核心服务组件
        _gameCore = FindObjectOfType<ClientGameCore>();
        if (_gameCore != null)
        {
            _authService = _gameCore.GetAuth();
            _lobbyService = _gameCore.GetLobby();
            _matchService = _gameCore.GetMatch();
        }
        else
        {
            Debug.LogWarning("[CLIENT] ClientGameCore not found in scene!");
        }

        RegisterCommands();
    }

    private void RegisterCommands()
    {
        // ===== 基础状态命令 =====
        DebugLogConsole.AddCommand("status", "显示当前客户端状态", () => {
            Debug.Log($"[CLIENT] 玩家ID: {_playerId ?? "-"} | 房间ID: {_currentRoomId ?? "-"}");
        });

        DebugLogConsole.AddCommand("connect", "connect <serverUrl>", (string serverUrl) => {
            _ = RunAsync(async () => {
                try
                {
                    var uri = new Uri(serverUrl);
                    Debug.Log($"[CLIENT] 尝试连接到服务器: {serverUrl}");
                    // 注意：实际连接由TransportHost管理，这里只是记录URL
                    Debug.Log("[CLIENT] 连接URL已设置，实际连接由系统自动管理");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[CLIENT] 无效的服务器URL: {ex.Message}");
                }
            });
        });

        // ===== 认证命令 =====
        DebugLogConsole.AddCommand("register", "register <username> <password>", (string username, string password) => {
            _ = RunAsync(async () => {
                if (_authService == null) { Debug.LogError("[CLIENT] AuthService未初始化"); return; }

                Debug.Log($"[CLIENT] 正在注册用户: {username}");
                var (ok, err) = await _authService.RegisterAsync(username, password);
                if (ok)
                {
                    Debug.Log("[CLIENT] 注册成功");
                }
                else
                {
                    Debug.LogError($"[CLIENT] 注册失败: {err}");
                }
            });
        });

        DebugLogConsole.AddCommand("login", "login <username> <password>", (string username, string password) => {
            _ = RunAsync(async () => {
                if (_authService == null) { Debug.LogError("[CLIENT] AuthService未初始化"); return; }

                Debug.Log($"[CLIENT] 正在登录用户: {username}");
                var (ok, err) = await _authService.LoginAsync(username, password);
                if (ok)
                {
                    _playerId = username;
                    _authService.SetPlayerId(username);
                    Debug.Log($"[CLIENT] 登录成功，玩家ID: {_playerId}");
                }
                else
                {
                    Debug.LogError($"[CLIENT] 登录失败: {err}");
                }
            });
        });

        // ===== 房间管理命令 =====
        DebugLogConsole.AddCommand("create_room", "create_room [roomName]", (string roomName) => {
            _ = RunAsync(async () => {
                if (_lobbyService == null) { Debug.LogError("[CLIENT] LobbyService未初始化"); return; }

                Debug.Log($"[CLIENT] 正在创建房间: {roomName}. 由于bug，实际上roomid为");
                var (ok, err) = await _lobbyService.CreateRoomAsync(roomName);
                if (ok)
                {
                    _currentRoomId = _lobbyService.CurrentRoomId;
                    Debug.Log($"[CLIENT] 房间创建成功，房间ID: {_currentRoomId}, {err}");
                }
                else
                {
                    Debug.LogError($"[CLIENT] 创建房间失败: {err}");
                }
            });
        });

        DebugLogConsole.AddCommand("join_room", "join_room <roomId>", (string roomId) => {
            _ = RunAsync(async () => {
                if (_lobbyService == null) { Debug.LogError("[CLIENT] LobbyService未初始化"); return; }

                Debug.Log($"[CLIENT] 正在加入房间: {roomId}");
                var (ok, err) = await _lobbyService.JoinRoomAsync(roomId);
                if (ok)
                {
                    _currentRoomId = _lobbyService.CurrentRoomId;
                    Debug.Log($"[CLIENT] 成功加入房间: {_currentRoomId}");
                }
                else
                {
                    Debug.LogError($"[CLIENT] 加入房间失败: {err}");
                }
            });
        });

        DebugLogConsole.AddCommand("leave_room", "leave_room",  () => {
            _ = RunAsync(async () => {
                if (_lobbyService == null) { Debug.LogError("[CLIENT] LobbyService未初始化"); return; }

                if (string.IsNullOrEmpty(_currentRoomId))
                {
                    Debug.LogWarning("[CLIENT] 当前未在任何房间中");
                    return;
                }

                Debug.Log($"[CLIENT] 正在离开房间: {_currentRoomId}");
                var (ok, err) = await _lobbyService.LeaveRoomAsync(_currentRoomId);
                if (ok)
                {
                    Debug.Log("[CLIENT] 成功离开房间");
                    _currentRoomId = "";
                }
                else
                {
                    Debug.LogError($"[CLIENT] 离开房间失败: {err}");
                }
            });
        });

        DebugLogConsole.AddCommand("ready", "ready <true|false>",(bool isReady) => {
            _ = RunAsync(async () => {
                if (_lobbyService == null) { Debug.LogError("[CLIENT] LobbyService未初始化"); return; }

                RequireInRoom();
                Debug.Log($"[CLIENT] 设置准备状态: {isReady}");
                var (ok, err) = await _lobbyService.SetReadyAsync(isReady);
                Debug.Log(ok ? $"[CLIENT] 准备状态设置成功: {isReady}" : $"[CLIENT] 准备状态设置失败: {err}");
            });
        });

        // ===== 游戏内命令（Mjai事件） =====
        DebugLogConsole.AddCommand("mjai", "mjai <action_json>", (string actionJson) => {
            _ = RunAsync(async () => {
                if (_matchService == null) { Debug.LogError("[CLIENT] MatchService未初始化"); return; }

                RequireInGame();
                try
                {
                    // 验证JSON格式
                    var jObject = JObject.Parse(actionJson);
                    Debug.Log($"[CLIENT] 发送Mjai动作: {actionJson}");

                    // 通过NetworkFacade发送Mjai动作（需要正确的序号）
                    var req = new MjaiActionReq
                    {
                        RoomId = _currentRoomId,
                        ExpectedSeq = 0,
                        ActionJson = actionJson
                    };

                    ClientNetworkFacade.Instance.SendMjaiAction(req);
                    Debug.Log("[CLIENT] Mjai动作已发送");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[CLIENT] Mjai JSON格式错误: {ex.Message}");
                }
            });
        });


        DebugLogConsole.AddCommand("none", "none",  () => {
            _ = RunAsync(async () => {
                RequireInGame();
                string noneJson = JsonConvert.SerializeObject(new NoneEvent());
                await SendMjaiAction(noneJson);
            });
        });

        // DebugLogConsole.AddCommand("sync_mjai", "sync_mjai <fromSeq>",  (long fromSeq) => {
        //     _ = RunAsync(async () => {
        //         RequireInGame();

        //         try
        //         {
        //             Debug.Log($"[CLIENT] 请求同步Mjai事件，从序号: {fromSeq}");
        //             var req = new MjaiSyncReq
        //             {
        //                 RoomId = _currentRoomId,
        //                 FromSeq = fromSeq
        //             };

        //             var (ok, resp, err) = await ClientNetworkFacade.Instance.Api
        //                 .RequestAsync<MjaiSyncReq, object>(RoutesDefs.InGame.MjaiSync, req, TimeSpan.FromSeconds(10));

        //             Debug.Log(ok ? "[CLIENT] Mjai同步请求已发送" : $"[CLIENT] Mjai同步失败: {err?.Msg}");
        //         }
        //         catch (Exception ex)
        //         {
        //             Debug.LogError($"[CLIENT] Mjai同步异常: {ex.Message}");
        //         }
        //     });
        // });

        // ===== Toggle状态管理命令 =====
        DebugLogConsole.AddCommand("toggle", "toggle <type> <on|off>",  (string typeStr, bool on) => {
            if (!Enum.TryParse<ToggleType>(typeStr, true, out var toggleType))
            {
                Debug.LogError("[CLIENT] 无效的Toggle类型，支持的类型: li, hu, ming, qie");
                return;
            }

            RequireInGame();
            Debug.Log($"[CLIENT] 设置Toggle状态: {typeStr} = {on}");
            ClientNetworkFacade.Instance.SetToggle(toggleType, on);
        });

        DebugLogConsole.AddCommand("get_toggle", "get_toggle <type>",  (string typeStr) => {
            _ = RunAsync(async () => {
                if (!Enum.TryParse<ToggleType>(typeStr, true, out var toggleType))
                {
                    Debug.LogError("[CLIENT] 无效的Toggle类型，支持的类型: li, hu, ming, qie");
                    return;
                }

                RequireInGame();
                var state = await ClientNetworkFacade.Instance.GetToggleAsync(toggleType);
                Debug.Log($"[CLIENT] Toggle状态 {typeStr}: {state}");
            });
        });

        // ===== 辅助命令 =====
        DebugLogConsole.AddCommand("help", "help [command]",  (string command) => {
            if (string.IsNullOrEmpty(command))
            {
                Debug.Log("[CLIENT] 可用命令:");
                Debug.Log("  status - 显示当前状态");
                Debug.Log("  connect <url> - 连接服务器");
                Debug.Log("  register <user> <pass> - 注册用户");
                Debug.Log("  login <user> <pass> - 用户登录");
                Debug.Log("  create_room [name] - 创建房间");
                Debug.Log("  join_room <roomId> - 加入房间");
                Debug.Log("  leave_room - 离开房间");
                Debug.Log("  ready <true|false> - 设置准备状态");
                Debug.Log("  mjai <json> - 发送Mjai动作");
                Debug.Log("  none - 无动作");
                Debug.Log("  sync_mjai <seq> - 同步Mjai事件");
                Debug.Log("  toggle <type> <on|off> - 设置Toggle状态");
                Debug.Log("  get_toggle <type> - 获取Toggle状态");
                Debug.Log("  help [command] - 显示帮助");
            }
            else
            {
                // 可以在这里添加具体命令的详细帮助
            }
        });
    }

    // ===== 私有辅助方法 =====
    private async Task SendMjaiAction(string actionJson)
    {
        var req = new MjaiActionReq
        {
            RoomId = _currentRoomId,
            ExpectedSeq = 0,
            ActionJson = actionJson
        };

        ClientNetworkFacade.Instance.SendMjaiAction(req);
        Debug.Log($"[CLIENT] Mjai动作已发送: {actionJson}");
    }

    private static async Task RunAsync(Func<Task> fn)
    {
        try
        {
            await fn();
        }
        catch (Exception e)
        {
            Debug.LogError($"[CLIENT] 异步操作异常: {e.Message}");
            Debug.LogException(e);
        }
    }

    private void RequireInRoom()
    {
        if (string.IsNullOrEmpty(_currentRoomId))
            throw new InvalidOperationException("当前未在任何房间中。请使用: create_room 或 join_room <roomId>");
    }

    private void RequireInGame()
    {
        RequireInRoom();
        // 可以添加更多游戏状态检查
    }
}
#endif
