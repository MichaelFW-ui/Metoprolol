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
    private const string RecordsDirectory = "Logs/ServerStored";
    private const string RecordsFileName = "records.json.gz";

    private readonly object stateLock = new();
    private Dictionary<string, PlayerRecord> records = new(); // 玩家记录
    public Dictionary<string, Dictionary<ToggleType, bool>> Toggles { get; } = new();

    public ServerStoredInfo()
    {
        LoadRecordsFromDisk();
    }

    // 注册玩家（保存到内存中的玩家记录）
    // playerId: 唯一且不可更改
    // nickname: 可修改但全局唯一
    // password: 已经是 MD5 形式，直接存储
    public bool TryRegister(string playerId, string password, string nickname)
    {
        lock (stateLock)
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

            SaveRecordsToDisk();
            return true;
        }
    }

    // 登录验证
    public bool TryLogin(string playerId, string passwordMd5, out PlayerRecord record)
    {
        lock (stateLock)
        {
            if (records.TryGetValue(playerId, out record))
            {
                return record.PasswordHash == passwordMd5;  // 直接比较MD5哈希
            }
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
        WriteCompressedJson(path, json);
}

    private string GetRecordsFilePath()
    {
        var directory = RecordsDirectory;
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, RecordsFileName);
    }

    private void LoadRecordsFromDisk()
    {
        try
        {
            var path = GetRecordsFilePath();
            if (!File.Exists(path))
            {
                return;
            }

            using var fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var gzipStream = new GZipStream(fileStream, CompressionMode.Decompress);
            using var reader = new StreamReader(gzipStream, Encoding.UTF8);
            var json = reader.ReadToEnd();
            var loaded = JsonConvert.DeserializeObject<Dictionary<string, PlayerRecord>>(json);
            if (loaded == null)
            {
                return;
            }

            lock (stateLock)
            {
                records = new Dictionary<string, PlayerRecord>(loaded);
            }
        }
        catch (Exception)
        {
            // 忽略读取失败，保持空记录
        }
    }

    private void SaveRecordsToDisk()
    {
        try
        {
            Dictionary<string, PlayerRecord> snapshot;
            lock (stateLock)
            {
                snapshot = new Dictionary<string, PlayerRecord>(records);
            }

            var path = GetRecordsFilePath();
            var json = JsonConvert.SerializeObject(snapshot, Formatting.Indented);
            WriteCompressedJson(path, json);
        }
        catch (Exception)
        {
            // 忽略写入失败，避免影响服务器流程
        }
    }

    private static void WriteCompressedJson(string path, string json)
    {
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
    public string SettingsJson { get; set; }  // 游戏规则设置（MahjongSettings.ToJson()）
}

