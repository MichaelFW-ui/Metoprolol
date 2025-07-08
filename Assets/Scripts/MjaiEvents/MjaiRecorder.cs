using UnityEngine;
using System.Collections.Generic;

public static class MjaiRecorder {
    private static List<MjaiEvent> eventLog = new();

    public static void Record(MjaiEvent e) {
        eventLog.Add(e);
    }

    public static void Clear() {
        eventLog.Clear();
    }

    public static List<MjaiEvent> GetEvents() => eventLog;
}
