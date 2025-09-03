using Newtonsoft.Json;

public class OperationResult : LobbyMessage
{
    [JsonProperty("success")]
    public bool Success { get; set; }
    
    [JsonProperty("error_code")]
    public int ErrorCode { get; set; }
    
    [JsonProperty("message")] 
    public string Message { get; set; }
    
    [JsonProperty("request_id")]
    public string RequestId { get; set; }

    public OperationResult() 
    {
        Type = Success ? 
            LobbyMessage.ServerToClient.OperationSuccess : 
            LobbyMessage.ServerToClient.OperationFailed;
    }
}