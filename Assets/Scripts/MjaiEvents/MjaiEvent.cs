using System;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public abstract class MjaiEvent
{
    [JsonProperty("type")]
    public string Type;

    public virtual byte? Actor() => null;

    public virtual bool IsInGameAnnounce() => false;

    public static MjaiEvent Parse(string json)
    {
        var type = JObject.Parse(json)["type"]?.ToString();
        return type switch
        {
            "none" => JsonConvert.DeserializeObject<NoneEvent>(json),
            "start_game" => JsonConvert.DeserializeObject<StartGameEvent>(json),
            "start_kyoku" => JsonConvert.DeserializeObject<StartKyokuEvent>(json),
            "tsumo" => JsonConvert.DeserializeObject<TsumoEvent>(json),
            "dahai" => JsonConvert.DeserializeObject<DahaiEvent>(json),
            "chi" => JsonConvert.DeserializeObject<ChiEvent>(json),
            "pon" => JsonConvert.DeserializeObject<PonEvent>(json),
            "daiminkan" => JsonConvert.DeserializeObject<DaiminkanEvent>(json),
            "kakan" => JsonConvert.DeserializeObject<KakanEvent>(json),
            "ankan" => JsonConvert.DeserializeObject<AnkanEvent>(json),
            "dora" => JsonConvert.DeserializeObject<DoraEvent>(json),
            "reach" => JsonConvert.DeserializeObject<ReachEvent>(json),
            "reach_accepted" => JsonConvert.DeserializeObject<ReachAcceptedEvent>(json),
            "hora" => JsonConvert.DeserializeObject<HoraEvent>(json),
            "ryukyoku" => JsonConvert.DeserializeObject<RyukyokuEvent>(json),
            "end_kyoku" => JsonConvert.DeserializeObject<EndKyokuEvent>(json),
            "end_game" => JsonConvert.DeserializeObject<EndGameEvent>(json),
            _ => throw new Exception($"Unknown mjai event type: {type}")
        };
    }
}
