using Newtonsoft.Json;

public class PlayerProfileInfo : LobbyMessage
{
    [JsonProperty("playerId")]
    public string PlayerId { get; set; }

    [JsonProperty("nickname")]
    public string Nickname { get; set; }

    [JsonProperty("avatarUrl")]
    public string AvatarUrl { get; set; }

    [JsonProperty("firstRate")]
    public double FirstRate { get; set; }

    [JsonProperty("secondRate")]
    public double SecondRate { get; set; }

    [JsonProperty("thirdRate")]
    public double ThirdRate { get; set; }

    [JsonProperty("forthRate")]
    public double ForthRate { get; set; }

    public PlayerProfileInfo(PlayerProfile profile)
    {
        PlayerId = profile.PlayerId;
        Nickname = profile.Nickname;
        AvatarUrl = profile.AvatarUrl;
        FirstRate = profile.FirstRate;
        SecondRate = profile.SecondRate;
        ThirdRate = profile.ThirdRate;
        ForthRate = profile.ForthRate;
    }
}