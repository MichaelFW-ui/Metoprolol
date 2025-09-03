using Newtonsoft.Json;
using System.Collections.Generic;

public class PlayerGamesInfo : LobbyMessage
{
    [JsonProperty("playerId")]
    public string PlayerId { get; set; }

    [JsonProperty("playedGames")]
    public List<int> PlayedGames { get; set; }

    public PlayerGamesInfo(string playerId, List<int> playedGames)
    {
        PlayerId = playerId;
        PlayedGames = playedGames;
    }
}