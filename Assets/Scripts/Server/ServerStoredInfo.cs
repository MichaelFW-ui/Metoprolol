using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Newtonsoft.Json;
using System.Linq;
using Networking.Protocol;

public class ServerStoredInfo
{
    private const string GameRecordsPath = "game_records.json.gz"; // 游戏记录存储路径（压缩后的文件）

    private Dictionary<string, PlayerRecord> records = new(); // 玩家记录
    private List<GameRecord> gameRecords = new(); // 牌谱记录
    public Dictionary<string, Dictionary<ToggleType, bool>> Toggles { get; } = new();

    public ServerStoredInfo()
    {
        LoadData(); // 加载数据
    }

    // 加载玩家和游戏数据（从压缩文件中读取）
    private void LoadData()
    {
        if (File.Exists(GameRecordsPath))
        {
            using (var fileStream = new FileStream(GameRecordsPath, FileMode.Open))
            using (var gzipStream = new GZipStream(fileStream, CompressionMode.Decompress))
            using (var reader = new StreamReader(gzipStream))
            {
                string jsonData = reader.ReadToEnd();
                gameRecords = JsonConvert.DeserializeObject<List<GameRecord>>(jsonData);
            }
        }
    }

    // 保存游戏记录（压缩存储）
    private void SaveGameData()
    {
        string jsonData = JsonConvert.SerializeObject(gameRecords, Formatting.Indented);

        // 压缩保存到文件
        using (var fileStream = new FileStream(GameRecordsPath, FileMode.Create))
        using (var gzipStream = new GZipStream(fileStream, CompressionLevel.Optimal))
        using (var writer = new StreamWriter(gzipStream))
        {
            writer.Write(jsonData);
        }
    }

    // 注册玩家（保存到内存中的玩家记录）
    // playerId: 唯一且不可更改
    // nickname: 可修改但全局唯一
    // password: 以 MD5 形式存储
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
            PasswordHash = HashUtil.Md5(password)
        };
        records[playerId] = record;

        return true;
    }

    // 登录验证
    public bool TryLogin(string playerId, string passwordMd5, out PlayerRecord record)
    {
        if (records.TryGetValue(playerId, out record))
        {
            return record.PasswordHash == passwordMd5;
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

    public void SaveGameRecord(GameRecord record)
    {
        gameRecords.Add(record);
        SaveGameData();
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

