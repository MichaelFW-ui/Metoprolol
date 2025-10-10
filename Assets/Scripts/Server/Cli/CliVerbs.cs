using CommandLine;

namespace DS.CLI
{
    // help 内置，不必单独定义

    [Verb("status", HelpText = "Show server status summary.")]
    public class StatusVerb { }

    [Verb("kick", HelpText = "Disconnect a player by id.")]
    public class KickVerb
    {
        [Value(0, Required = true, HelpText = "Player id.")]
        public int PlayerId { get; set; }
    }

    [Verb("shutdown", HelpText = "Shutdown server. Use --graceful for graceful mode.")]
    public class ShutdownVerb
    {
        [Option("graceful", Required = false, HelpText = "Graceful shutdown.")]
        public bool Graceful { get; set; }
    }

    // Agent相关verbs
    [Verb("agent-register", HelpText = "Register an agent with specified player ID.")]
    public class AgentRegisterVerb
    {
        [Value(0, Required = true, HelpText = "Player ID for the agent.")]
        public string PlayerId { get; set; }
    }

    [Verb("agent-login", HelpText = "Login an agent with specified player ID.")]
    public class AgentLoginVerb
    {
        [Value(0, Required = true, HelpText = "Player ID for the agent.")]
        public string PlayerId { get; set; }
    }

    [Verb("agent-create-room", HelpText = "Create a room with agent as owner (auto-joins).")]
    public class AgentCreateRoomVerb
    {
        [Value(0, Required = true, HelpText = "Player ID for the agent.")]
        public string PlayerId { get; set; }
    }

    [Verb("agent-join-room", HelpText = "Make agent join a room and get ready.")]
    public class AgentJoinRoomVerb
    {
        [Value(0, Required = true, HelpText = "Player ID for the agent.")]
        public string PlayerId { get; set; }
        [Value(1, Required = true, HelpText = "Room ID to join.")]
        public string RoomId { get; set; }
    }

    [Verb("agent-send-none", HelpText = "Send NoneEvent from agent to advance game process.")]
    public class AgentSendNoneVerb
    {
        [Value(0, Required = true, HelpText = "Player ID for the agent.")]
        public string PlayerId { get; set; }
    }

    [Verb("agent-none-3", HelpText = "Send NoneEvent from agent1, agent2, agent3 to advance game process.")]
    public class AgentNone3Verb { }

    [Verb("autojointhree", HelpText = "Create 3 agents and auto join room id")]
    public class AgentAutoJoinVerb
    {
        [Value(1, Required = true, HelpText = "Room ID to join.")]
        public string roomId { get; set; }
    }
}
