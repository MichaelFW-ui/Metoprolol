using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;

/// <summary>
/// Netcode 通信桥，支持像 HTTP 一样的一来一回请求
/// </summary>
public class NetworkBridge : NetworkBehaviour {
    public static NetworkBridge Instance;

    private Dictionary<ulong, PlayTileRequest> pendingRequests = new();

    void Awake()
    {
        if (Instance == null) Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ✅ 客户端调用此方法发出出牌请求（你写逻辑时只用调用这个！）
    public void RequestPlayTile(string tile, System.Action onSuccess = null, System.Action<string> onFailure = null) {
        ulong clientId = NetworkManager.Singleton.LocalClientId;

        Debug.Log($"[Client] 发送出牌请求: {tile}");

        pendingRequests[clientId] = new PlayTileRequest(tile, onSuccess, onFailure);

        SendPlayTileRequestServerRpc(tile, clientId);
    }

    // ✅ 真正的 ServerRpc（被客户端调用）
    [ServerRpc(RequireOwnership = false)]
    private void SendPlayTileRequestServerRpc(string tile, ulong clientId) {
        Debug.Log($"[Server] 收到 Client {clientId} 的出牌请求: {tile}");

        // 👇 示例合法性检查（可以根据实际游戏逻辑判断）
        bool isValid = IsTileValid(tile);

        if (isValid) {
            Debug.Log($"[Server] 出牌合法：广播给所有人");
            BroadcastPlayTileClientRpc(tile, clientId, true, null);
        } else {
            Debug.LogWarning($"[Server] 出牌非法：拒绝出牌");
            BroadcastPlayTileClientRpc(tile, clientId, false, "该牌不能打出！");
        }
    }

    // ✅ Server → 所有客户端：广播结果（成功或失败）
    [ClientRpc]
    private void BroadcastPlayTileClientRpc(string tile, ulong clientId, bool success, string errorMsg) {
        Debug.Log($"[Client] 收到出牌广播，Client {clientId} 出了 {tile}，结果：{(success ? "成功" : "失败")}");

        ulong myId = NetworkManager.Singleton.LocalClientId;

        // 所有客户端都会收到，但只有发起请求的客户端才处理回调
        if (clientId == myId && pendingRequests.ContainsKey(clientId)) {
            var request = pendingRequests[clientId];

            if (success) {
                request.onSuccess?.Invoke();
            } else {
                request.onFailure?.Invoke(errorMsg);
            }

            pendingRequests.Remove(clientId);
        }

        // 所有客户端都可以更新自己的 UI / 状态
        if (success) {
            // 例如在界面上显示：XXX 出了 5m
            // ShowPlayedTile(clientId, tile);
        }
    }

    // ✅ 模拟一个合法性检查函数
    private bool IsTileValid(string tile) {
        return tile.EndsWith("m") || tile.EndsWith("p") || tile.EndsWith("s") || tile == "E";
    }
}
