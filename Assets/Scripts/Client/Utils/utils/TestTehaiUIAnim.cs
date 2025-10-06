using System.Collections.Generic;
using UnityEngine;

public class TestTehaiUIAnim : MonoBehaviour
{
    [Header("Refs")]
    public PlayerTehaiUIView tehaiUI;

    [Header("初始牌测试 / Initial Hands")]
    public string codes3NPlus1Encoded = "1m2m3m4p4p6p7p8p9p1s2s3s5z";
    public string tsumoCode = "5z";

    private List<string> parsed3NPlus1;
    private int step = 0;

    private void Start()
    {
        if (tehaiUI == null)
        {
            Debug.LogWarning("TestTehaiUIAnim: tehaiUI 未赋值");
            enabled = false;
            return;
        }
        parsed3NPlus1 = ParseCodes(codes3NPlus1Encoded);
        // tehaiUI.gameObject.SetActive(false);
        Debug.Log("[Ready] 按空格执行手牌 UI 步骤");
    }

    private void Update()
    {
        if (tehaiUI == null) return;
        if (!Input.GetKeyDown(KeyCode.Space)) return;

        StepOnce();
    }

    private void StepOnce()
    {
        switch (step)
        {
            case 0:
                // tehaiUI.gameObject.SetActive(true); 
                tehaiUI.ResetAll();
                tehaiUI.InitialHandWithDrawAnim(parsed3NPlus1);
                Debug.Log("[Step1] InitialHandWithDrawAnim");
                break;
            case 1:
                tehaiUI.SetTsumoWithoutHand(tsumoCode);
                Debug.Log($"[Step2] SetTsumoWithoutHand({tsumoCode})");
                break;
            case 2:
                tehaiUI.DiscardAt(1);
                Debug.Log("[Step3] DiscardAt(1)");
                break;
            case 3:
                tehaiUI.ConformLast();
                Debug.Log("[Step4] ConformLast");
                break;
            case 4:
                var fuuroTiles = CollectTilesAtIndices(new[] { 3, 4 });
                tehaiUI.FuuroAt(fuuroTiles);
                Debug.Log("[Step5] FuuroAt(3,4)");
                break;
            case 5:
                tehaiUI.ConformLast();
                tehaiUI.SetBannedByRulesForCode("4m");
                Debug.Log("[Step6] ConformLast");
                break;
            case 6:
                tehaiUI.DiscardAt(2);
                Debug.Log("[Step7] DiscardAt(2)");
                break;
            case 7:
                tehaiUI.ConformLast();
                tehaiUI.ClearAllBan();
                Debug.Log("[Step8] ConformLast");
                break;
        }

        step++;
        if (step > 7)
        {
            step = 0;
            Debug.Log("[Reset] 流程重新开始");
        }
    }

    private List<string> ParseCodes(string encoded)
    {
        var result = new List<string>();
        if (string.IsNullOrWhiteSpace(encoded))
            return result;

        if (encoded.Length % 2 != 0)
            Debug.LogWarning($"TestTehaiUIAnim: 编码长度不是偶数 -> {encoded}");

        for (int i = 0; i + 1 < encoded.Length; i += 2)
        {
            result.Add(encoded.Substring(i, 2));
        }

        return result;
    }

    private List<Tile> CollectTilesAtIndices(int[] indices)
    {
        var result = new List<Tile>();
        if (tehaiUI == null || indices == null) return result;

        var images = tehaiUI.GetTileImages();
        foreach (var idx in indices)
        {
            if (idx < 0 || idx >= images.Count) continue;
            var tileImage = images[idx];
            if (tileImage?.tile != null)
                result.Add(new Tile(tileImage.tile.ToString()));
        }

        return result;
    }
}
