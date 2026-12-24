#!/bin/sh
# 选择可用的 Python 3 解释器并运行编码检查脚本。
set -u
export PYTHONUTF8=1
HOOK_DIR=$(cd "$(dirname "$0")" && pwd)

if command -v py >/dev/null 2>&1 && py -3 -c "import sys" >/dev/null 2>&1; then
    exec py -3 "$HOOK_DIR/check_encoding.py" "$@"
elif command -v python3 >/dev/null 2>&1; then
    exec python3 "$HOOK_DIR/check_encoding.py" "$@"
elif command -v python >/dev/null 2>&1; then
    exec python "$HOOK_DIR/check_encoding.py" "$@"
else
    echo "[encoding-check] 找不到 Python 3（py -3 / python3 / python），无法检查代码文件编码。" >&2
    echo "请安装 Python 3 并确保其在 PATH 中；本次提交/合并被阻止。" >&2
    exit 1
fi
