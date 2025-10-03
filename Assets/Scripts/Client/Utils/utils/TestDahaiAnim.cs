using UnityEngine;

public class TestDahaiAnim : MonoBehaviour
{
    [Header("Refs")]
    public DahaiAnimController anim;   // 拖 AnimCoordinator
    public TileView startTile;         // 拖一张“起点牌”(场景里的Tehai里的一张)
    public Transform endAnchor;        // 拖“终点锚点”(比如Kawa某格子的空节点)

    [ContextMenu("Test One Shot")]
    public void TestOneShot()
    {
        // 1) 给起点牌设置一个面（可选）
        if (startTile != null && string.IsNullOrEmpty(startTile.GetCode()))
            startTile.SetCode("7p"); // 例：五万，按你自己的编码

        startTile.gameObject.SetActive(false);
        // 2) 开始动画
        anim.Play(startTile, endAnchor, onComplete: () =>
        {
            // 3) 回调里：目标显牌 or 恢复源牌（演示用其一）
            //   真实项目里：这里通常是叫 KawaView.RevealAt(...)
            startTile.gameObject.SetActive(true);  // 演示：把源牌再亮起来
            Debug.Log("Dahai animation done.");
        });
    }

    // 运行态下按空格也能触发
    private void Update()
    {
        if (Application.isPlaying && Input.GetKeyDown(KeyCode.Space))
            TestOneShot();
    }
}
