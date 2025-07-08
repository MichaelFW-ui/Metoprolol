using Unity.Netcode;
using UnityEngine;

public class PlayerNetworkController : NetworkBehaviour {
    public void PlayTile(string tile, bool tsumogiri) {
        PlayTileServerRpc(tile, tsumogiri);

        var mjai = new MjaiEvent("dahai") {
            actor = (int)OwnerClientId,
            pai = tile,
            tsumogiri = tsumogiri
        };
        MjaiRecorder.Record(mjai);
    }

    [ServerRpc]
    private void PlayTileServerRpc(string tile, bool tsumogiri) {
        // 广播给所有人（客户端执行 UI 或其他）
        PlayTileClientRpc(tile, tsumogiri);
    }

    [ClientRpc]
    private void PlayTileClientRpc(string tile, bool tsumogiri) {
        Debug.Log($"玩家打出：{tile}");
    }
}
