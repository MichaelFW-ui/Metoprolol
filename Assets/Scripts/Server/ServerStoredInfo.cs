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

    public bool TryLogin(string playerId, string password, out PlayerRecord record)
    {
        if (records.TryGetValue(playerId, out record))
        {
            return HashUtil.Verify(password, record.PasswordHash);
        }
        else
        {
            // 自动注册测试账号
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
