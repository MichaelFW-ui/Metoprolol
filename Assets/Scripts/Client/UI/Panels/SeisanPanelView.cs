

using TMPro;
using UnityEngine;
using UnityEngine.UI;

#if !UNITY_SERVER
public sealed class SeisanPanelView : MonoBehaviour
{
    [SerializeField] private Image kanban;
    [SerializeField] private SettlementHandDisplay hand;
    [SerializeField] private SettlementPointsView pointsView;

    
    [SerializeField] private DoraIndicatorUI dora;
    [SerializeField] private DoraIndicatorUI uraDora;
}
#endif
