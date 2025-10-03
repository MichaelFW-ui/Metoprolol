#!/usr/bin/env python3
"""在指定的 C# 文件外层包裹或移除 `#if !UNITY_SERVER` 宏。"""
from __future__ import annotations

import sys
from pathlib import Path

HEADER = "#if !UNITY_SERVER"
FOOTER = "#endif"
BOM = b"\xef\xbb\xbf"


def detect_newline(text: str) -> str:
    return "\r\n" if "\r\n" in text else "\n"


def read_text(path: Path) -> tuple[str, bool]:
    data = path.read_bytes()
    has_bom = data.startswith(BOM)
    text = data.decode("utf-8-sig")
    return text, has_bom


def write_text(path: Path, text: str, has_bom: bool) -> None:
    data = text.encode("utf-8")
    if has_bom:
        data = BOM + data
    path.write_bytes(data)


def add_guard(path: Path) -> str:
    if not path.exists():
        return "missing"

    text, has_bom = read_text(path)
    newline = detect_newline(text) if text else "\n"

    if text.startswith(HEADER + "\n") or text.startswith(HEADER + "\r\n") or text.startswith(HEADER):
        return "skip"

    if text and not text.endswith(("\n", "\r")):
        text += newline
    elif text.endswith("\r") and not text.endswith("\r\n"):
        text = text[:-1] + "\r\n"
        newline = "\r\n"

    wrapped = HEADER + newline + text + FOOTER + newline
    write_text(path, wrapped, has_bom)
    return "added"


def remove_guard(path: Path) -> str:
    if not path.exists():
        return "missing"

    text, has_bom = read_text(path)

    prefix = None
    if text.startswith(HEADER + "\r\n"):
        prefix = HEADER + "\r\n"
        newline = "\r\n"
    elif text.startswith(HEADER + "\n"):
        prefix = HEADER + "\n"
        newline = "\n"
    else:
        return "skip"

    suffix = FOOTER + newline
    alt_suffix = FOOTER

    if text.endswith(suffix):
        core = text[len(prefix):-len(suffix)]
    elif text.rstrip().endswith(alt_suffix):
        trimmed = text.rstrip()
        core = trimmed[len(prefix):-len(alt_suffix)]
    else:
        return "skip"

    write_text(path, core, has_bom)
    return "removed"


def main(argv: list[str]) -> int:
    if len(argv) < 3:
        sys.stderr.write("用法: toggle_unity_server_guard.py <true|false> <file1.cs> [file2.cs ...]\n")
        return 1

    flag = argv[1].strip().lower()
    if flag not in {"true", "false"}:
        sys.stderr.write("第一个参数必须是 true 或 false\n")
        return 1

    add_mode = flag == "true"
    exit_code = 0

    for raw_path in argv[2:]:
        path = Path(raw_path)
        if path.is_dir():
            sys.stderr.write(f"忽略目录: {path}\n")
            exit_code = 1
            continue
        if path.suffix.lower() != ".cs":
            sys.stderr.write(f"忽略非 .cs 文件: {path}\n")
            exit_code = 1
            continue
        result = add_guard(path) if add_mode else remove_guard(path)
        if result == "missing":
            sys.stderr.write(f"未找到文件: {path}\n")
            exit_code = 1
        elif result == "added":
            print(f"[ADD] {path}")
        elif result == "removed":
            print(f"[REMOVE] {path}")
        elif result == "skip":
            print(f"[SKIP] {path}")
        else:
            sys.stderr.write(f"处理 {path} 时出现未知状态: {result}\n")
            exit_code = 1

    return exit_code


if __name__ == "__main__":
    sys.exit(main(sys.argv))
