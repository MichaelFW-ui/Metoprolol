using UnityEngine;

public class PlayTileRequest {
    public string tile;
    public System.Action onSuccess;
    public System.Action<string> onFailure;

    public PlayTileRequest(string tile, System.Action onSuccess = null, System.Action<string> onFailure = null) {
        this.tile = tile;
        this.onSuccess = onSuccess;
        this.onFailure = onFailure;
    }
}
