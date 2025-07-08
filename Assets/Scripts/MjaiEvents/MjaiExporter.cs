using System.IO;
using UnityEngine;
using System.Collections.Generic;
public static class MjaiExporter {
    public static void Export(string filePath) {
        var json = JsonUtility.ToJson(new Wrapper { events = MjaiRecorder.GetEvents() }, true);
        File.WriteAllText(filePath, json);
    }

    [System.Serializable]
    private class Wrapper {
        public List<MjaiEvent> events;
    }
}
