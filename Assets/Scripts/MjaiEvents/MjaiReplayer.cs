using UnityEngine;
using System.Collections.Generic;
public class MjaiReplayer : MonoBehaviour {
    public TextAsset mjaiJson;

    private List<MjaiEvent> events;
    private int index = 0;

    void Start() {
        events = JsonUtility.FromJson<Wrapper>(mjaiJson.text).events;
        // StartCoroutine(Replay());
    }

    // IEnumerator Replay() {
    //     foreach (var e in events) {
    //         HandleEvent(e);
    //         yield return new WaitForSeconds(1f);
    //     }
    // }

    void HandleEvent(MjaiEvent e) {
        Debug.Log($"重播事件: {e.type} 玩家 {e.actor}");
        // TODO: 执行对应动作（打牌、摸牌等）
    }

    [System.Serializable]
    private class Wrapper {
        public List<MjaiEvent> events;
    }
}
