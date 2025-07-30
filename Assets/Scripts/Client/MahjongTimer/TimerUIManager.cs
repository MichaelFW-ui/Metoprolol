using UnityEngine;
using TMPro;
using Unity.Collections;
using Unity.VisualScripting;

public class TimerUIManager : MonoBehaviour
{
    public TextMeshProUGUI playerTexts;
    private int x, y;


    public void UpdateUI(int x, int y)
    {
        this.x = x;
        this.y = y;
        Update();
    }

    public void Update()
    {
        playerTexts.text = $"{x:F1}s" +$"{y:F1}s";
        
    }
}
