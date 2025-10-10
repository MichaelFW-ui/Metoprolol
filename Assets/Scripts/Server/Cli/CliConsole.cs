using System;
using System.Collections.Concurrent;
using System.Text;
using System.Threading;
using Spectre.Console;

namespace DS.CLI
{
    /// <summary>
    /// 统一控制台 I/O：
    /// - 非阻塞逐键读取（不会被日志打断）
    /// - 写日志会先擦除输入行，再重绘（核心避免“输入被冲掉”）
    /// - 对外暴露：输入完成事件、线程安全日志写口
    /// </summary>
    public sealed class CliConsole : IDisposable
    {
        public event Action<string> OnCommandLine; // 完整一行回车后触发

        private readonly object _lock = new();
        private readonly StringBuilder _buffer = new();
        private readonly CancellationTokenSource _cts = new();
        private Thread _inputThread;

        // 让外部线程写日志：统一经过这里
        public void WriteInfo(string msg) => WriteLine($"[green]{Escape(msg)}[/]");
        public void WriteWarn(string msg) => WriteLine($"[yellow]{Escape(msg)}[/]");
        public void WriteError(string msg) => WriteLine($"[red]{Escape(msg)}[/]");

        private static string Escape(string s) => s?.Replace("[", "[[").Replace("]", "]]");

        private void WriteLine(string markup)
        {
            lock (_lock)
            {
                // 擦除输入行：回车 -> 清行 -> 回车
                AnsiConsole.Write("\r");
                AnsiConsole.Write(new string(' ', 2 + _buffer.Length));
                AnsiConsole.Write("\r");

                // 打印日志
                AnsiConsole.MarkupLine(markup);

                // 重绘提示 + 已输入内容
                AnsiConsole.Markup("[cyan]> [/]");
                AnsiConsole.Write(_buffer.ToString());
            }
        }

        public void Start()
        {
            _inputThread = new Thread(InputLoop)
            {
                IsBackground = true,
                Name = "CLI-Input"
            };
            _inputThread.Start();
            WriteInfo("CLI ready. Type 'help' for commands.");
        }

        private void InputLoop()
        {
            Console.TreatControlCAsInput = true;

            lock (_lock)
            {
                AnsiConsole.Markup("[cyan]> [/]");
            }

            while (!_cts.IsCancellationRequested)
            {
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(intercept: true);

                    lock (_lock)
                    {
                        if (key.Key == ConsoleKey.Enter)
                        {
                            var line = _buffer.ToString();
                            AnsiConsole.WriteLine(); // 换行，开始处理命令
                            _buffer.Clear();
                            OnCommandLine?.Invoke(line);
                            AnsiConsole.Markup("[cyan]> [/]");
                        }
                        else if (key.Key == ConsoleKey.Backspace)
                        {
                            if (_buffer.Length > 0)
                            {
                                _buffer.Length--;
                                // 光标左移 + 擦除 + 左移
                                AnsiConsole.Write("\b \b");
                            }
                        }
                        else if (key.Key == ConsoleKey.C && (key.Modifiers & ConsoleModifiers.Control) != 0)
                        {
                            // Ctrl+C：当作 shutdown 的软中断提示
                            AnsiConsole.MarkupLine("[yellow]^C[/] (type 'shutdown --graceful' to exit)");
                            AnsiConsole.Markup("[cyan]> [/]");
                            _buffer.Clear();
                        }
                        else
                        {
                            // 普通字符
                            _buffer.Append(key.KeyChar);
                            AnsiConsole.Write(key.KeyChar.ToString());
                        }
                    }
                }
                else
                {
                    Thread.Sleep(10);
                }
            }
        }

        public void Dispose()
        {
            _cts.Cancel();
            try { _inputThread?.Interrupt(); } catch { }
            try { _inputThread?.Join(200); } catch { }
        }
    }
}
