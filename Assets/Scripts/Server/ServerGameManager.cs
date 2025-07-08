using UnityEngine;

public class ServerGameManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }
    public void EndGame() {
        string outputPath = Application.persistentDataPath + "/record.json";
        MjaiExporter.Export(outputPath);
        Debug.Log("MJAI 牌谱已导出至：" + outputPath);
    }
}
