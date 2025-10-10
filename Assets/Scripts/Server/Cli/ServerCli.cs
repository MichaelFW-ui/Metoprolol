using System;
using System.Collections.Concurrent;
using System.Linq;
using CommandLine;
using Spectre.Console;
using UnityEngine;

namespace DS.CLI
{
    /// <summary>
    /// Dedicated Server 的 CLI 管理器：
    /// - 捕获 Unity 日志，写到 CliConsole（不会打乱输入）
    /// - 解析命令（CommandLineParser）
    /// - 将命令执行封装为 Action 投回主线程（ConcurrentQueue）
    /// </summary>
    public sealed class ServerCli : MonoBehaviour
    {
        [SerializeField] private ServerGameCore server;

        private readonly ConcurrentQueue<Action> _mainThreadQueue = new();
        private CliConsole _console;

        private void Awake()
        {
            Application.logMessageReceivedThreaded += OnUnityLog;
            ParseProcessArgs(); // --port --config
        }

        private void Start()
        {
            if (Console.IsInputRedirected)
            {
                Debug.Log("[CLI] No interactive TTY detected. CLI disabled.");
                return;
            }

            // 如果没有手动绑定server，尝试自动查找
            if (server == null)
            {
                server = FindObjectOfType<ServerGameCore>();
                if (server != null)
                {
                    Debug.Log("[CLI] ServerGameCore found automatically.");
                }
                else
                {
                    Debug.LogWarning("[CLI] ServerGameCore not found. CLI commands will not work.");
                }
            }

            _console = new CliConsole();
            _console.OnCommandLine += HandleCommandLine;
            _console.Start();

            PrintHelp();
        }

        private void Update()
        {
            while (_mainThreadQueue.TryDequeue(out var a))
            {
                try { a(); }
                catch (Exception ex) { Debug.LogError($"[CLI] Exec error: {ex}"); }
            }
        }

        private void OnDestroy()
        {
            Application.logMessageReceivedThreaded -= OnUnityLog;
            _console?.Dispose();
        }

        private void OnUnityLog(string condition, string stackTrace, LogType type)
        {
            if (_console == null) return; // 未启用交互就别写
            switch (type)
            {
                case LogType.Log: _console.WriteInfo(condition); break;
                case LogType.Warning: _console.WriteWarn(condition); break;
                default:
                    _console.WriteError($"{condition}\n{stackTrace}");
                    break;
            }
        }

        private void HandleCommandLine(string line)
        {
            var argv = ArgvSplit(line);

            // 内置 help
            if (argv.Length == 0 || argv[0].Equals("help", StringComparison.OrdinalIgnoreCase))
            {
                PrintHelp();
                return;
            }

            var parser = new Parser(cfg =>
            {
                cfg.HelpWriter = null; // 我们手动打印
                cfg.CaseInsensitiveEnumValues = true;
                cfg.CaseSensitive = false;
            });

            var result = parser.ParseArguments<
                StatusVerb,
                KickVerb,
                ShutdownVerb,
                AgentRegisterVerb,
                AgentLoginVerb,
                AgentCreateRoomVerb,
                AgentJoinRoomVerb,
                AgentSendNoneVerb,
                AgentNone3Verb,
                AgentAutoJoinVerb
            >(argv);

            result
            .WithParsed<StatusVerb>(_ => EnqueueMain(() =>
            {
                var s = server?.GetServerStatus() ?? "no server bound";
                AnsiConsole.MarkupLine($"[grey]{s}[/]");
            }))
            .WithParsed<KickVerb>(o => EnqueueMain(() =>
            {
                var ok = server?.ForceDisconnectPlayer(o.PlayerId.ToString()) ?? false;
                AnsiConsole.MarkupLine(ok ? $"[green]Disconnected player {o.PlayerId}[/]" : $"[yellow]Player {o.PlayerId} not found[/]");
            }))
            .WithParsed<ShutdownVerb>(o => EnqueueMain(() =>
            {
                StartCoroutine(ShutdownRoutine(o.Graceful));
            }))
            .WithParsed<AgentRegisterVerb>(o => EnqueueMain(() =>
            {
                var ok = server?.RegisterAgent(o.PlayerId) ?? false;
                AnsiConsole.MarkupLine(ok ? $"[green]Agent {o.PlayerId} registered[/]" : $"[red]Failed to register agent {o.PlayerId}[/]");
            }))
            .WithParsed<AgentLoginVerb>(o => EnqueueMain(() =>
            {
                var ok = server?.LoginAgent(o.PlayerId) ?? false;
                AnsiConsole.MarkupLine(ok ? $"[green]Agent {o.PlayerId} logged in[/]" : $"[red]Failed to login agent {o.PlayerId}[/]");
            }))
            .WithParsed<AgentCreateRoomVerb>(o => EnqueueMain(() =>
            {
                var ok = server?.AgentCreateRoom(o.PlayerId) ?? false;
                AnsiConsole.MarkupLine(ok ? $"[green]Agent {o.PlayerId} created room[/]" : $"[red]Failed to create room for {o.PlayerId}[/]");
            }))
            .WithParsed<AgentJoinRoomVerb>(o => EnqueueMain(() =>
            {
                var ok = server?.AgentJoinRoom(o.PlayerId, o.RoomId) ?? false;
                AnsiConsole.MarkupLine(ok ? $"[green]Agent {o.PlayerId} joined room {o.RoomId}[/]" : $"[red]Failed to join room {o.RoomId}[/]");
            }))
            .WithParsed<AgentSendNoneVerb>(o => EnqueueMain(() =>
            {
                var ok = server?.AgentSendNoneEvent(o.PlayerId) ?? false;
                AnsiConsole.MarkupLine(ok ? $"[green]Agent {o.PlayerId} sent NoneEvent[/]" : $"[red]Failed to send NoneEvent from {o.PlayerId}[/]");
            }))
            .WithParsed<AgentNone3Verb>(_ => EnqueueMain(() =>
            {
                // 让 agent1, agent2, agent3 依次发送 NoneEvent
                var agentIds = new[] { "agent1", "agent2", "agent3" };
                var successCount = 0;

                foreach (var agentId in agentIds)
                {
                    var ok = server?.AgentSendNoneEvent(agentId) ?? false;
                    if (ok)
                    {
                        successCount++;
                        AnsiConsole.MarkupLine($"[green]Agent {agentId} sent NoneEvent[/]");
                    }
                    else
                    {
                        AnsiConsole.MarkupLine($"[red]Failed to send NoneEvent from {agentId}[/]");
                    }
                }

                AnsiConsole.MarkupLine($"[grey]Summary: {successCount}/{agentIds.Length} agents sent NoneEvent[/]");
            }))
            .WithNotParsed(errs =>
            {
                // 打印自动帮助
                var help = HelpTextBuilder.Build(result);
                AnsiConsole.MarkupLine($"[yellow]{CliEscape(help)}[/]");
            })
            .WithParsed<AgentAutoJoinVerb>(o => EnqueueMain(() =>
            {
                var ok = ((ServerGameCore)server).AutoJoinThree(o.roomId);
                AnsiConsole.MarkupLine(ok ? $"[green]Agents joined {o.roomId} [/]" : "Failed to join");
            }));
        }

        private void EnqueueMain(Action a) => _mainThreadQueue.Enqueue(a);

        private static string[] ArgvSplit(string input)
        {
            // 简单引号分词
            var args = new System.Collections.Generic.List<string>();
            bool inQuote = false;
            var cur = new System.Text.StringBuilder();
            foreach (var ch in input)
            {
                if (ch == '"') { inQuote = !inQuote; continue; }
                if (char.IsWhiteSpace(ch) && !inQuote)
                {
                    if (cur.Length > 0) { args.Add(cur.ToString()); cur.Clear(); }
                }
                else cur.Append(ch);
            }
            if (cur.Length > 0) args.Add(cur.ToString());
            return args.ToArray();
        }

        private static string CliEscape(string s) => s?.Replace("[", "[[").Replace("]", "]]");

        private void PrintHelp()
        {
            AnsiConsole.MarkupLine("[bold]Commands[/]:");
            AnsiConsole.MarkupLine(CliEscape("- status                   Show server status"));
            AnsiConsole.MarkupLine(CliEscape("- kick <id>                Disconnect a player"));
            AnsiConsole.MarkupLine(CliEscape("- agent-register <pid>     Register an agent"));
            AnsiConsole.MarkupLine(CliEscape("- agent-login <pid>        Login an agent"));
            AnsiConsole.MarkupLine(CliEscape("- agent-create-room <pid>  Create room with agent (auto-joins)"));
            AnsiConsole.MarkupLine(CliEscape("- agent-join-room <pid> <rid>  Make agent join room and ready"));
            AnsiConsole.MarkupLine(CliEscape("- agent-send-none <pid>    Send NoneEvent from agent"));
            AnsiConsole.MarkupLine(CliEscape("- agent-none-3             Send NoneEvent from agent1, agent2, agent3"));
            AnsiConsole.MarkupLine(CliEscape("- autojointhree <rid>    three agents join"));
            AnsiConsole.MarkupLine(CliEscape("- shutdown [--graceful]    Stop server")); // 这里就不会炸了
            AnsiConsole.MarkupLine(CliEscape("- help                     Show this help"));
        }

        private void ParseProcessArgs()
        {
            var args = Environment.GetCommandLineArgs();
            foreach (var a in args)
            {
                if (a.StartsWith("--port=", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(a.Substring(7), out var port))
                {
                    // 端口设置功能暂时移除，因为没有对应的API
                    Debug.Log($"[CLI] Port setting not implemented: {port}");
                }
                else if (a.StartsWith("--config=", StringComparison.OrdinalIgnoreCase))
                {
                    // 配置路径设置功能暂时移除，因为没有对应的API
                    Debug.Log($"[CLI] Config path setting not implemented: {a.Substring(9)}");
                }
            }
        }

        private System.Collections.IEnumerator ShutdownRoutine(bool graceful)
        {
            // 关闭所有房间
            // 这里需要实现获取所有房间并关闭的逻辑，暂时跳过
            Debug.Log("[CLI] Shutdown initiated");

            if (graceful)
            {
                // 优雅关闭：给玩家一些时间
                Debug.Log("[CLI] Graceful shutdown - waiting 1 second");
                yield return new WaitForSeconds(1f);
            }

            // 退出应用
            Application.Quit(0);
        }
    }

    // 简单帮助文本生成（从解析结果中提取）
    internal static class HelpTextBuilder
    {
        public static string Build(ParserResult<object> parsed)
        {
            // 为了精简，这里直接给出固定帮助；如需自动生成，可引入 CommandLine.Text.HelpText
            return "Usage:\n" +
                   "  status\n" +
                   "  kick <playerId>\n" +
                   "  agent-register <playerId>\n" +
                   "  agent-login <playerId>\n" +
                   "  agent-create-room <playerId>\n" +
                   "  agent-join-room <playerId> <roomId>\n" +
                   "  agent-send-none <playerId>\n" +
                   "  agent-none-3\n" +
                   "  shutdown [/] [[--graceful]]\n";
        }
    }
}
