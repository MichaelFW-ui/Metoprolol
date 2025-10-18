from __future__ import annotations
import sys
import re
from pathlib import Path
from typing import List, Dict, Tuple

STATUS_ORDER = [
    "todo",
    "diagnosed",
    "inprogress",
    "verify",
    "done",
    "wontfix",
]

STATUS_DISPLAY = {
    "todo":       "To Do",
    "diagnosed":  "Diagnosed",
    "inprogress": "In Progress",
    "verify":     "To Verify",
    "done":       "Done",
    "wontfix":    "Won't Fix",
}

ALIASES: Dict[str, List[str]] = {
    "todo":       ["to do", "todo", "待处理", "#todo"],
    "diagnosed":  ["diagnosed", "已定位", "#diagnosed"],
    "inprogress": ["in progress", "修复中", "#inprogress"],
    "verify":     ["to verify", "待测试", "验证", "#verify"],
    "done":       ["done", "已完成", "#done"],
    "wontfix":    ["won't fix", "won't fix", "无法复现", "无法复现 / 暂不修复", "暂不修复", "#wontfix"],
}

DEFAULT_STATUS = "todo"
REWRITE_HEADINGS = True

HEADING_RE = re.compile(r"^(?P<hashes>\s*##)\s*(?P<title>.+)$")
FENCE_RE = re.compile(r"^\s*(```|~~~)")

def build_status_regex() -> List[Tuple[str, re.Pattern]]:
    patterns: List[Tuple[str, re.Pattern]] = []
    for canon, names in ALIASES.items():
        tokens = []
        for n in names:
            n_raw = n.strip(" `")
            n_esc = re.escape(n_raw)
            tokens.append(rf"`?\b{n_esc}\b`?")
            tokens.append(rf"[\(\[（【]\s*`?\b{n_esc}\b`?\s*[\)\]）】]")
        pat = re.compile("|".join(tokens), re.IGNORECASE)
        patterns.append((canon, pat))
    return patterns

STATUS_PATTERNS = build_status_regex()

def strip_old_status_fragments(title: str) -> str:
    t = title
    for _, pat in STATUS_PATTERNS:
        t = pat.sub("", t)
    t = re.sub(r"\s{2,}", " ", t).strip()
    t = re.sub(r"\s*[\(\[（【]\s*[\)\]）】]\s*$", "", t).strip()
    t = re.sub(r"[\(\[（【]\s*$", "", t).strip()
    t = re.sub(r"^\s*[\)\]）】]", "", t).strip()
    return t

def detect_status(heading_line: str) -> Tuple[str, str]:
    m = HEADING_RE.match(heading_line.rstrip())
    if not m:
        return DEFAULT_STATUS, heading_line.rstrip()

    raw_title = m.group("title")
    found = None
    for canon, pat in STATUS_PATTERNS:
        if pat.search(raw_title):
            found = canon
            break
    if not found:
        found = DEFAULT_STATUS

    if REWRITE_HEADINGS:
        base = strip_old_status_fragments(raw_title)
        disp = STATUS_DISPLAY.get(found, found.title())
        new_title = f"{base} ({disp})"
    else:
        new_title = raw_title

    new_line = f"## {new_title}"
    return found, new_line

def split_sections(text: str):
    lines = text.splitlines()
    in_fence = False
    preamble = []
    sections = []
    current_section = []
    current_canon = None
    current_orig_head = None

    def flush_current():
        nonlocal current_section, current_canon, current_orig_head
        if current_section:
            sections.append((current_canon or DEFAULT_STATUS, current_section, current_orig_head or ""))
            current_section = []
            current_canon = None
            current_orig_head = None

    for line in lines:
        if FENCE_RE.match(line):
            in_fence = not in_fence
            if current_section:
                current_section.append(line)
            else:
                preamble.append(line)
            continue

        if not in_fence:
            hm = HEADING_RE.match(line)
            if hm:
                flush_current()
                current_orig_head = line
                canon, rewritten = detect_status(line)
                current_canon = canon
                current_section = [rewritten]
                continue

        if current_section:
            current_section.append(line)
        else:
            preamble.append(line)

    flush_current()
    return "\n".join(preamble).rstrip() + "\n", sections

def natural_key(s: str) -> str:
    return s.lower()

def sort_and_render(preamble, sections) -> str:
    buckets = {k: [] for k in STATUS_ORDER}
    others = []

    for canon, lines, _orig in sections:
        if canon in buckets:
            buckets[canon].append(lines)
        else:
            others.append(lines)

    for k in buckets:
        buckets[k].sort(key=lambda seg: natural_key(seg[0]))

    others.sort(key=lambda seg: natural_key(seg[0]))

    out = []
    preamble_stripped = preamble.strip("\n")
    if preamble_stripped:
        out.append(preamble_stripped)
        out.append("")

    for canon in STATUS_ORDER:
        for seg in buckets[canon]:
            out.extend(seg)
            if seg and seg[-1].strip() != "":
                out.append("")

    for seg in others:
        out.extend(seg)
        if seg and seg[-1].strip() != "":
            out.append("")

    return "\n".join(out).rstrip() + "\n"

def process_file(path: Path, inplace: bool = False) -> Path:
    text = path.read_text(encoding="utf-8")
    preamble, sections = split_sections(text)
    result = sort_and_render(preamble, sections)
    if inplace:
        path.write_text(result, encoding="utf-8")
        return path
    else:
        out_path = path.with_suffix(path.suffix + ".sorted.md")
        out_path.write_text(result, encoding="utf-8")
        return out_path

def main(argv: List[str]) -> None:
    if len(argv) < 2:
        print("Usage: python sort_bugs.py <markdown_file> [--inplace]")
        sys.exit(1)
    md = Path(argv[1])
    if not md.exists():
        print(f"Error: {md} not found")
        sys.exit(2)
    inplace = "--inplace" in argv[2:]
    out = process_file(md, inplace=inplace)
    if inplace:
        print(f"Sorted in-place: {out}")
    else:
        print(f"Wrote: {out}")

if __name__ == "__main__":
    main(sys.argv)
