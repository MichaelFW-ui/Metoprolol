using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Newtonsoft.Json;
using System.Linq;
using Networking.Protocol;
using System.Text;

public class ServerStoredInfo
{
    private Dictionary<string, PlayerRecord> records = new(); // 玩家记录
    public Dictionary<string, Dictionary<ToggleType, bool>> Toggles { get; } = new();

    public ServerStoredInfo()
    {
    }

    // 注册玩家（保存到内存中的玩家记录）
    // playerId: 唯一且不可更改
    // nickname: 可修改但全局唯一
    // password: 已经是 MD5 形式，直接存储
    public bool TryRegister(string playerId, string password, string nickname)
    {
        if (records.ContainsKey(playerId)) return false;
        if (records.Values.Any(r => r.Nickname == nickname)) return false;

        var record = new PlayerRecord
        {
            PlayerId = playerId,
            Nickname = nickname,
            AvatarId = "default",
            IPAddress = "0.0.0.0",
            PasswordHash = password  // password已经是MD5哈希，直接存储
        };
        records[playerId] = record;

        return true;
    }

    // 登录验证
    public bool TryLogin(string playerId, string passwordMd5, out PlayerRecord record)
    {
        if (records.TryGetValue(playerId, out record))
        {
            return record.PasswordHash == passwordMd5;  // 直接比较MD5哈希
        }

        record = null;
        return false;
    }

    // 更新玩家登录信息（昵称不可重复）
    // public bool UpdateLoginInfo(PlayerLoginInfo info)
    // {
    //     if (!records.TryGetValue(info.PlayerId, out var record))
    //         return false;

    //     if (records.Values.Any(r => r.Nickname == info.Nickname && r.PlayerId != info.PlayerId))
    //         return false;

    //     record.Nickname = info.Nickname;
    //     record.AvatarId = info.AvatarId;
    //     record.IPAddress = info.IPAddress;
    //     return true;
    // }

    public void SaveGameResult(StoredGameResult snapshot)
    {
        if (snapshot == null) return;

        var directory = Path.Combine("Logs", "GameResults");
        Directory.CreateDirectory(directory);

        var safeGameId = string.IsNullOrWhiteSpace(snapshot.GameId)
            ? Guid.NewGuid().ToString("N")
            : snapshot.GameId;

        var fileName = $"{safeGameId}_{snapshot.FinishedAtUtc:yyyyMMddHHmmssfff}.json.gz";
        var path = Path.Combine(directory, fileName);

        var json = JsonConvert.SerializeObject(snapshot, Formatting.Indented);
        using var fileStream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        using var gzipStream = new GZipStream(fileStream, CompressionLevel.Optimal);
        using var writer = new StreamWriter(gzipStream, Encoding.UTF8);
        writer.Write(json);
    }

}

// 玩家记录
public class PlayerRecord
{
    public string PlayerId { get; set; }
    public string Nickname { get; set; }
    public string AvatarId { get; set; }
    public string IPAddress { get; set; }
    public string PasswordHash { get; set; }

    public List<string> playedGames { get; set; }
}

public sealed class StoredGameResult
{
    public string RoomId { get; set; }
    public string GameId { get; set; }
    public DateTime FinishedAtUtc { get; set; }
    public Dictionary<string, int> PlayerIdToInGameId { get; set; }
    public Dictionary<int, string> InGameIdToPlayerId { get; set; }
    public GameResult Result { get; set; }
}

