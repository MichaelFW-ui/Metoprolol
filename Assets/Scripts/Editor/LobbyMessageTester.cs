#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;
using Newtonsoft.Json;

public static class LobbyMessageTester
{
    [MenuItem("Tools/Network/测试 LobbyMessage 解析")]
    public static void TestLobbyMessage()
    {
        // 模拟传入 JSON 字符串
        string json = @"
        {
            ""type"": ""login"",
            ""PlayerId"": ""player123"",
            ""Nickname"": ""小猪"",
            ""AvatarId"": ""001"",
            ""IPAddress"": ""192.168.1.1"",
            ""Password"": ""abc123""
        }";

        try
        {
            var msg = LobbyMessage.Parse(json);

            if (msg is PlayerLoginInfo login)
            {
                Debug.Log($"✅ 成功解析为 Login 类型：\n" +
                          $"- PlayerId: {login.PlayerId}\n" +
                          $"- Nickname: {login.Nickname}\n" +
                          $"- IP: {login.IPAddress}");
            }
            else
            {
                Debug.LogWarning("⚠️ 不是 login 类型消息");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError("❌ 解析失败：" + ex.Message);
        }
    }
}

#endif
