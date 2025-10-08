using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public abstract class MjaiEvent
{
    // 字符串常量定义（替代枚举）
    public static class EventTypes
    {
        public const string None = "none";
        public const string StartGame = "start_game";
        public const string StartKyoku = "start_kyoku";
        public const string Tsumo = "tsumo";
        public const string Dahai = "dahai";
        public const string Chi = "chi";
        public const string Pon = "pon";
        public const string Daiminkan = "daiminkan";
        public const string Kakan = "kakan";
        public const string Ankan = "ankan";
        public const string Dora = "dora";
        public const string Reach = "reach";
        public const string ReachAccepted = "reach_accepted";
        public const string Hora = "hora";
        public const string Ryukyoku = "ryukyoku";
        public const string EndKyoku = "end_kyoku";
        public const string EndGame = "end_game";
        public const string RevealAllPlayerTehai = "reveal_all_player_tehai";
    }

    [JsonProperty("type")]
    public string Type { get; set; }  // 保持原始字符串类型

    public virtual byte? Actor() => null;
    public virtual bool IsInGameAnnounce() => false;

    public static MjaiEvent Parse(string json)
    {
        var type = JObject.Parse(json)["type"]?.ToString();
        return type switch
        {
            EventTypes.None => JsonConvert.DeserializeObject<NoneEvent>(json),
            EventTypes.StartGame => JsonConvert.DeserializeObject<StartGameEvent>(json),
            EventTypes.StartKyoku => JsonConvert.DeserializeObject<StartKyokuEvent>(json),
            EventTypes.Tsumo => JsonConvert.DeserializeObject<TsumoEvent>(json),
            EventTypes.Dahai => JsonConvert.DeserializeObject<DahaiEvent>(json),
            EventTypes.Chi => JsonConvert.DeserializeObject<ChiEvent>(json),
            EventTypes.Pon => JsonConvert.DeserializeObject<PonEvent>(json),
            EventTypes.Daiminkan => JsonConvert.DeserializeObject<DaiminkanEvent>(json),
            EventTypes.Kakan => JsonConvert.DeserializeObject<KakanEvent>(json),
            EventTypes.Ankan => JsonConvert.DeserializeObject<AnkanEvent>(json),
            EventTypes.Dora => JsonConvert.DeserializeObject<DoraEvent>(json),
            EventTypes.Reach => JsonConvert.DeserializeObject<ReachEvent>(json),
            EventTypes.ReachAccepted => JsonConvert.DeserializeObject<ReachAcceptedEvent>(json),
            EventTypes.Hora => JsonConvert.DeserializeObject<HoraEvent>(json),
            EventTypes.Ryukyoku => JsonConvert.DeserializeObject<RyukyokuEvent>(json),
            EventTypes.RevealAllPlayerTehai => JsonConvert.DeserializeObject<RevealAllPlayerTehaiEvent>(json),
            EventTypes.EndKyoku => JsonConvert.DeserializeObject<EndKyokuEvent>(json),
            EventTypes.EndGame => JsonConvert.DeserializeObject<EndGameEvent>(json),
            _ => throw new Exception($"Unknown mjai event type: {type}")
        };
    }
}
