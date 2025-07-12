using System.Collections.Generic;

public class ServerStoredInfo
{
    public class PlayerRecord
    {
        public string PlayerId;
        public string Nickname;
        public string AvatarId;
        public string IPAddress;
        public string PasswordHash;
    }

    private Dictionary<string, PlayerRecord> records = new();

    /// <summary>
    /// 尝试注册一个新用户。如果用户名已存在，返回 false。
    /// </summary>
    public bool TryRegister(string playerId, string password, string nickname)
    {
        if (records.ContainsKey(playerId))
            return false;

        var record = new PlayerRecord
        {
            PlayerId = playerId,
            Nickname = nickname,
            AvatarId = "default",
            IPAddress = "0.0.0.0",
            PasswordHash = HashUtil.Hash(password)
        };
        records[playerId] = record;
        return true;
    }

    /// <summary>
    /// 登录验证。如果不存在则自动创建一个测试账号。
    /// </summary>
    public bool TryLogin(string playerId, string password, out PlayerRecord record)
    {
        if (records.TryGetValue(playerId, out record))
        {
            return HashUtil.Verify(password, record.PasswordHash);
        }
        else
        {
            // 自动注册测试账号（用于开发）
            record = new PlayerRecord
            {
                PlayerId = playerId,
                Nickname = $"测试玩家_{playerId.Substring(0, 4)}",
                AvatarId = "default",
                IPAddress = "0.0.0.0",
                PasswordHash = HashUtil.Hash("123456")
            };
            records[playerId] = record;
            return true;
        }
    }

    /// <summary>
    /// 更新用户的登录信息（昵称、头像、IP 等）
    /// </summary>
    public void UpdateLoginInfo(PlayerLoginInfo info)
    {
        if (records.TryGetValue(info.PlayerId, out var record))
        {
            record.Nickname = info.Nickname;
            record.AvatarId = info.AvatarId;
            record.IPAddress = info.IPAddress;
        }
    }
}
