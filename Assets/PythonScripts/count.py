#!/usr/bin/env python3
# -*- coding: utf-8 -*-

from pathlib import Path
import csv
import matplotlib.pyplot as plt
import numpy as np

ROOT = Path("Assets") / "Scripts"   # 统计范围

def count_lines(path: Path) -> int:
    """Count non-empty lines."""
    try:
        with path.open("r", encoding="utf-8", errors="ignore") as f:
            return sum(1 for line in f if line.strip())
    except Exception:
        return 0

def compute_gini(values: np.ndarray) -> float:
    """Gini coefficient for non-negative values."""
    if len(values) == 0:
        return 0.0
    if np.amin(values) < 0:
        raise ValueError("Values must be non-negative for Gini.")
    mean = np.mean(values)
    if mean == 0:
        return 0.0
    # pairwise mean absolute difference / (2*mean)
    mad = np.abs(np.subtract.outer(values, values)).mean()
    return mad / (2.0 * mean)

def main():
    if not ROOT.exists():
        print(f"[WARN] {ROOT} does not exist.")
        return

    # 1) 收集 .cs 文件并计数（非空行）
    files = sorted(ROOT.rglob("*.cs"))
    rows = [(p.as_posix(), count_lines(p)) for p in files]
    if not rows:
        print("[INFO] No .cs files found.")
        return

    # 2) 依行数升序
    rows.sort(key=lambda x: x[1])

    # 3) 写 CSV
    csv_path = Path("cs_line_counts.csv")
    with csv_path.open("w", newline="", encoding="utf-8") as f:
        w = csv.writer(f)
        w.writerow(["rank", "file", "lines_nonempty"])
        for i, (fp, ln) in enumerate(rows, start=1):
            w.writerow([i, fp, ln])
    print(f"[OK] Saved CSV -> {csv_path.resolve()}")

    labels = [Path(fp).name for fp, _ in rows]
    values = np.array([ln for _, ln in rows], dtype=float)
    N = len(values)

    # 4) 前缀和图 & 柱状图（与之前一致，可按需保留）
    x = list(range(N))
    prefix = np.cumsum(values)

    # 图1：柱状（行数升序）
    plt.figure(figsize=(max(10, N * 0.15), 6))
    plt.bar(x, values)  # 不指定颜色，保持默认
    plt.title("C# Line Counts (non-empty, ascending)")
    plt.xlabel("Files (sorted ascending)")
    plt.ylabel("Non-empty lines")
    if N <= 40:
        plt.xticks(x, labels, rotation=90)
    else:
        step = max(1, N // 40)
        idx = x[::step]
        plt.xticks(idx, [labels[i] for i in idx], rotation=90)
    plt.tight_layout()
    out1 = Path("cs_line_counts.png")
    plt.savefig(out1, dpi=150)
    plt.close()
    print(f"[OK] Saved plot -> {out1.resolve()}")

    # 图2：前缀和
    plt.figure(figsize=(max(10, N * 0.15), 6))
    plt.plot(x, prefix)
    plt.title("Prefix Sum of C# Lines (non-empty, ascending order)")
    plt.xlabel("Files (sorted ascending)")
    plt.ylabel("Cumulative non-empty lines")
    if N <= 40:
        plt.xticks(x, labels, rotation=90)
    else:
        step = max(1, N // 40)
        idx = x[::step]
        plt.xticks(idx, [labels[i] for i in idx], rotation=90)
    plt.tight_layout()
    out2 = Path("cs_line_counts_prefixsum.png")
    plt.savefig(out2, dpi=150)
    plt.close()
    print(f"[OK] Saved plot -> {out2.resolve()}")

    # 5) 统计指标：Top20%占比、Gini、并绘制洛伦兹曲线
    total = values.sum()
    top20_start = int(np.floor(0.8 * N))
    share_top20 = values[top20_start:].sum() / total if total > 0 else 0.0
    gini = compute_gini(values)

    # 洛伦兹曲线：先按升序（已有），做累计占比
    cum = np.cumsum(values)
    lorenz_y = np.concatenate(([0.0], cum / total if total > 0 else cum))   # 从0开始
    lorenz_x = np.linspace(0.0, 1.0, num=len(lorenz_y))                     # 人口比例

    plt.figure(figsize=(7, 7))
    plt.plot(lorenz_x, lorenz_y, label="Lorenz curve")
    plt.plot([0, 1], [0, 1], linestyle="--", label="Line of equality")
    plt.title("Lorenz Curve of C# Lines (non-empty)")
    plt.xlabel("Cumulative share of files")
    plt.ylabel("Cumulative share of lines")
    plt.legend(loc="lower right")
    plt.tight_layout()
    out3 = Path("cs_line_counts_lorenz.png")
    plt.savefig(out3, dpi=150)
    plt.close()
    print(f"[OK] Saved plot -> {out3.resolve()}")

    # 6) 汇总输出
    print(f"[SUMMARY] files={N}, total_nonempty_lines={int(total)}")
    print(f"Top 20% files hold {share_top20*100:.1f}% of total lines")
    print(f"Gini coefficient ≈ {gini:.3f}")

if __name__ == "__main__":
    main()
