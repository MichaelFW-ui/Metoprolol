using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BoardHudRenderer : MonoBehaviour
{
    // [Header("Material & Target")]
    // public Material boardMaterial;           
    // public string baseMapProperty = "_BaseMap";

    [Header("RenderTarget & Camera")]
    public RenderTexture boardRT;            
    public Camera boardHudCamera;            

    [Header("UI Refs")]
    public Image boardImage;                 
    public string eastLocProperty = "_EastLoc"; // Shader 属性名
    private Material runtimeBoardMaterial;

    [Header("Texts (optional)")]
    public TMP_Text txtRound;
    public TMP_Text txtRemain;

    public TMP_Text txtHonba;
    public TMP_Text txtKyotaku;
    public TMP_Text txtScore0, txtScore1, txtScore2, txtScore3;

    public TMP_Text txtJikaze0, txtJikaze1, txtJikaze2, txtJikaze3;

    private static readonly string[] RoundLabels =
    {
        "东一局", "东二局", "东三局", "东四局",
        "南一局", "南二局", "南三局", "南四局",
        "西一局", "西二局", "西三局", "西四局",
        "北一局", "北二局", "北三局", "北四局"
    };

    private static readonly string[] WindLabels = { "东", "南", "西", "北" };

    void Awake()
    {
        EnsureRuntimeBoardMaterial();
    }

    void OnEnable()
    {
        if (boardHudCamera) boardHudCamera.enabled = false;
        ForceRender();
    }

    // public void UpdateBoardUI(string round, int remain,
    //                           int e, int s, int w, int n)
    // {
    //     if (txtRound)  txtRound.text  = round;
    //     if (txtRemain) txtRemain.text = $"{remain}";
    //     if (txtScore0) txtScore0.text = e.ToString();
    //     if (txtScore1) txtScore1.text = s.ToString();
    //     if (txtScore2) txtScore2.text = w.ToString();
    //     if (txtScore3) txtScore3.text = n.ToString();

    //     ForceRender();
    // }

    // EastLoc 直接是角度 (0,90,180,270)
    public void SetEastLoc(float angleDeg)
    {
        if (EnsureRuntimeBoardMaterial())
        {
            runtimeBoardMaterial.SetFloat(eastLocProperty, angleDeg);
        }
        ForceRender();
    }

    private bool EnsureRuntimeBoardMaterial()
    {
        if (runtimeBoardMaterial != null)
        {
            return true;
        }

        if (!boardImage || boardImage.material == null)
        {
            return false;
        }

        runtimeBoardMaterial = Instantiate(boardImage.material);
        boardImage.material = runtimeBoardMaterial;
        return true;
    }

    void OnDestroy()
    {
        if (runtimeBoardMaterial != null)
        {
            Destroy(runtimeBoardMaterial);
            runtimeBoardMaterial = null;
        }
    }

    public void SetEastAt(int ind)
    {
        SetEastLoc(ind * 90.0f);
    }

    public void ForceRender()
    {
        if (boardHudCamera == null || boardRT == null) return;
        ForceTextMeshUpdate();
        Canvas.ForceUpdateCanvases();
        var prev = RenderTexture.active;
        RenderTexture.active = boardRT;
        boardHudCamera.Render();
        RenderTexture.active = prev;
    }

    private void ForceTextMeshUpdate()
    {
        txtRound?.ForceMeshUpdate();
        txtRemain?.ForceMeshUpdate();
        txtHonba?.ForceMeshUpdate();
        txtKyotaku?.ForceMeshUpdate();
        txtScore0?.ForceMeshUpdate();
        txtScore1?.ForceMeshUpdate();
        txtScore2?.ForceMeshUpdate();
        txtScore3?.ForceMeshUpdate();
        txtJikaze0?.ForceMeshUpdate();
        txtJikaze1?.ForceMeshUpdate();
        txtJikaze2?.ForceMeshUpdate();
        txtJikaze3?.ForceMeshUpdate();
    }

    public void SetRound(int roundIndex)
    {
        if (txtRound == null) return;
        if (roundIndex < 0 || roundIndex >= RoundLabels.Length)
        {
            Debug.LogWarning($"SetRound 收到超出范围的 roundIndex: {roundIndex}");
            return;
        }

        txtRound.text = RoundLabels[roundIndex];
        ForceRender();
    }

    public void SetRemain(int remain)
    {
        if (txtRemain == null) return;
        txtRemain.text = remain.ToString();
        ForceRender();
    }

    public void DecreaseRemain()
    {
        if (txtRemain == null) return;
        SetRemain(int.Parse(txtRemain.text) - 1);
    }

    public void SetHonba(int honba)
    {
        if (txtHonba == null) return;
        txtHonba.text = honba.ToString();
        ForceRender();
    }

    public void SetKyotaku(int kyotaku)
    {
        if (txtKyotaku == null) return;
        txtKyotaku.text = kyotaku.ToString();
        ForceRender();
    }

    public void IncreaseKyotaku()
    {
        SetKyotaku(int.Parse(txtKyotaku.text) + 1);
    }

    public void SetScores(int[] scores)
    {
        if (scores == null)
        {
            Debug.LogWarning("SetScores 收到空数组");
            return;
        }

        if (scores.Length != 4)
        {
            Debug.LogWarning($"SetScores 需要长度为4的数组，当前长度为 {scores.Length}");
            return;
        }

        var scoreTexts = new[] { txtScore0, txtScore1, txtScore2, txtScore3 };
        for (var i = 0; i < scoreTexts.Length; i++)
        {
            if (scoreTexts[i] == null) continue;
            scoreTexts[i].text = scores[i].ToString();
        }

        ForceRender();
    }

    public void SetJikaze(int eastSeatIndex)
    {
        if (eastSeatIndex < 0 || eastSeatIndex > 3)
        {
            Debug.LogWarning($"SetJikaze 收到超出范围的 eastSeatIndex: {eastSeatIndex}");
            return;
        }

        var jikazeTexts = new[] { txtJikaze0, txtJikaze1, txtJikaze2, txtJikaze3 };
        for (var i = 0; i < jikazeTexts.Length; i++)
        {
            if (jikazeTexts[i] == null) continue;
            var windIndex = (i - eastSeatIndex + WindLabels.Length) % WindLabels.Length;
            jikazeTexts[i].text = WindLabels[windIndex];
        }

        ForceRender();
    }
}
