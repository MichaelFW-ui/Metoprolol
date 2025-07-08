using UnityEngine;
using System.Collections.Generic;
[System.Serializable]
public class MjaiEvent {
    public string type;
    public int actor;
    public string pai;
    public bool tsumogiri;
    public int target;
    public List<string> consumed;
    public string dora_marker;
    public List<int> scores;
    public List<List<string>> tehais;

    public MjaiEvent(string type) {
        this.type = type;
    }
}
