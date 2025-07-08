using UnityEngine;

public class ServerGameManager : MonoBehaviour
{
    public static ServerGameManager Instance;

    private void Awake()
    {
        Instance = this;
    }

    public void EndGame() {
        string outputPath = Application.persistentDataPath + "/record.json";
        MjaiExporter.Export(outputPath);
        Debug.Log("MJAI 牌谱已导出至：" + outputPath);
    }
}
