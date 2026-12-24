#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""代码文件编码检查（UTF-8、不得包含 U+FFFD）。

用法:
    check_encoding.py staged              检查暂存区(索引)中的代码文件
    check_encoding.py diff <base> <head>  检查两个提交之间新增/修改的代码文件(以 head 内容为准)
    check_encoding.py all                 检查工作区中的所有代码文件
"""
import os
import subprocess
import sys

CODE_EXTS = {".cs", ".shader", ".hlsl", ".cginc", ".compute", ".asmdef", ".asmref", ".js", ".ts"}
SKIP_DIRS = {".git", "Library", "Temp", "Logs", "obj", "Build", "Builds", "node_modules", ".vs", ".dist"}


def run_git(args):
    return subprocess.run(["git"] + args, stdout=subprocess.PIPE, stderr=subprocess.PIPE, check=False)


def is_code(path):
    return os.path.splitext(path)[1].lower() in CODE_EXTS


def check_bytes(label, data, problems):
    if data.startswith(b"\xef\xbb\xbf"):
        data = data[3:]
    try:
        text = data.decode("utf-8")
    except UnicodeDecodeError as exc:
        problems.append("%s: 不是有效的 UTF-8 编码（字节位置 %d）" % (label, exc.start))
        return
    if "\ufffd" in text:
        for index, line in enumerate(text.splitlines(), 1):
            if "\ufffd" in line:
                problems.append("%s:%d: 包含损坏的替换字符 U+FFFD，请修复注释内容" % (label, index))
                break


def check_staged():
    result = run_git(["diff", "--cached", "--name-only", "--diff-filter=ACMR", "-z"])
    if result.returncode != 0:
        sys.stderr.write(result.stderr.decode("utf-8", "replace"))
        return ["无法读取暂存区"]
    problems = []
    for raw_name in result.stdout.split(b"\0"):
        if not raw_name:
            continue
        path = raw_name.decode("utf-8", "surrogateescape")
        if not is_code(path):
            continue
        blob = run_git(["show", ":" + path])
        if blob.returncode != 0:
            continue
        check_bytes(path, blob.stdout, problems)
    return problems


def check_diff(base, head):
    result = run_git(["diff", "--name-only", "--diff-filter=ACMR", "-z", base, head, "--"])
    if result.returncode != 0:
        sys.stderr.write(result.stderr.decode("utf-8", "replace"))
        return []
    problems = []
    for raw_name in result.stdout.split(b"\0"):
        if not raw_name:
            continue
        path = raw_name.decode("utf-8", "surrogateescape")
        if not is_code(path):
            continue
        blob = run_git(["show", head + ":" + path])
        if blob.returncode != 0:
            continue
        check_bytes(path, blob.stdout, problems)
    return problems


def check_all():
    result = run_git(["rev-parse", "--show-toplevel"])
    if result.returncode != 0:
        sys.stderr.write(result.stderr.decode("utf-8", "replace"))
        return ["无法定位仓库根目录"]
    root = result.stdout.decode("utf-8", "replace").strip()
    problems = []
    for current, dirs, files in os.walk(root):
        dirs[:] = [d for d in dirs if d not in SKIP_DIRS]
        for name in files:
            if not is_code(name):
                continue
            path = os.path.join(current, name)
            label = os.path.relpath(path, root).replace(os.sep, "/")
            try:
                with open(path, "rb") as handle:
                    data = handle.read()
            except OSError as exc:
                problems.append("%s: 无法读取（%s）" % (label, exc))
                continue
            check_bytes(label, data, problems)
    return problems


def main():
    if len(sys.argv) < 2:
        sys.stderr.write(__doc__)
        return 2
    mode = sys.argv[1]
    if mode == "staged":
        problems = check_staged()
    elif mode == "diff" and len(sys.argv) == 4:
        problems = check_diff(sys.argv[2], sys.argv[3])
    elif mode == "all":
        problems = check_all()
    else:
        sys.stderr.write(__doc__)
        return 2
    if problems:
        sys.stderr.write("\n[encoding-check] 发现编码问题：\n")
        for problem in problems:
            sys.stderr.write("  - " + problem + "\n")
        sys.stderr.write("请用 UTF-8 编码保存这些文件（推荐 UTF-8 with BOM），不要使用 GBK/ANSI。\n")
        return 1
    if mode == "all":
        print("[encoding-check] 所有代码文件均为有效的 UTF-8，未发现 U+FFFD。")
    return 0


if __name__ == "__main__":
    sys.exit(main())
