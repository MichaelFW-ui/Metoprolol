using System.Collections.Generic;
using System.Linq;
using UnityEngine;

#if !UNITY_SERVER
/// <summary>
/// ButtonPanelLayout 调试脚本：注入示例按钮与候选牌，并打印触发结果。
/// </summary>
public sealed class TestButtonPanelLayout : MonoBehaviour
{
    [Header("目标面板")]
    [SerializeField] private ButtonPanelLayout panel;

    [Header("按钮启用顺序 (无需修改)")]
    [SerializeField] private List<ButtonType> enabledButtons = new()
    {
        ButtonType.Riichi,
        ButtonType.Chi,
        ButtonType.Pon,
        ButtonType.Cancel
    };

    [Header("Chi 候选 (空格分隔)")]
    [SerializeField] private List<string> chiCandidates = new()
    {
        "2m 3m 4m",
        "4p 5p 6p"
    };

    private void Start()
    {
        if (panel == null)
        {
            Debug.LogWarning("TestButtonPanelLayout: panel 未赋值");
            enabled = false;
            return;
        }

        panel.OnActionInvoked.AddListener(HandleActionInvoked);
        ApplyInitialLayout();
    }

    private void Update()
    {
        if (panel == null) return;
        if (Input.GetKeyDown(KeyCode.Space))
        {
            ApplyInitialLayout();
            Debug.Log("[ButtonPanelTest] 空格重置按钮布局");
        }
    }

    private void OnDisable()
    {
        if (panel != null)
            panel.OnActionInvoked.RemoveListener(HandleActionInvoked);
    }

    private void ApplyInitialLayout()
    {
        panel.SetActions(BuildOptions());
    }

    private List<ButtonActionOption> BuildOptions()
    {
        var options = new List<ButtonActionOption>();

        foreach (var type in enabledButtons)
        {
            var option = new ButtonActionOption
            {
                type = type,
                candidateTiles = new List<List<Tile>>()
            };

            if (type == ButtonType.Chi)
            {
                option.candidateTiles.AddRange(ParseCandidateGroups(chiCandidates));
            }
            else
            {
                option.candidateTiles.Add(new List<Tile>());
            }

            options.Add(option);
        }

        return options;
    }

    private IEnumerable<List<Tile>> ParseCandidateGroups(IEnumerable<string> encodedGroups)
    {
        if (encodedGroups == null)
            yield break;

        foreach (var group in encodedGroups)
        {
            if (string.IsNullOrWhiteSpace(group))
            {
                yield return new List<Tile>();
                continue;
            }

            var codes = group.Split(' ', '\t').Where(s => !string.IsNullOrWhiteSpace(s));
            var tiles = new List<Tile>();
            foreach (var code in codes)
            {
                try
                {
                    tiles.Add(new Tile(code.Trim()));
                }
                catch
                {
                    Debug.LogWarning($"TestButtonPanelLayout: 无法解析牌码 {code}");
                }
            }
            yield return tiles;
        }
    }

    private void HandleActionInvoked(ButtonType type, Tile[] tiles)
    {
        var description = tiles != null && tiles.Length > 0
            ? string.Join(", ", tiles.Select(t => t?.ToString() ?? "??"))
            : "(无牌)";
        Debug.Log($"[ButtonPanelTest] {type} -> {description}");
    }
}
#endif
