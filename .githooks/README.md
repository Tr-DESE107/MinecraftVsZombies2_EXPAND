# Git 编码检查钩子

这些钩子用于防止 GBK/混合编码、以及包含损坏字符 U+FFFD 的代码文件进入仓库：

- `pre-commit`：提交前检查暂存区中的代码文件是否为合法 UTF-8，且不包含 U+FFFD；
- `pre-merge-commit`：合并提交生成前做同样检查；
- `post-merge`：合并（含快进合并）结束后提示本次合并是否带入异常编码文件。

## 启用

克隆仓库后在本机执行一次：

```sh
git config core.hooksPath .githooks
```

钩子使用 Python 3 检查编码：Windows 上优先使用 `py -3`，其次 `python3` / `python`。
手动检查整个工作区：

```sh
py -3 .githooks/check_encoding.py all
```

## 说明

Git 的 `.gitattributes` 只处理换行符等属性，本身不会转码文件内容。
源码请始终保存为 UTF-8（推荐 UTF-8 with BOM，与 `.editorconfig`、`.vscode/settings.json` 一致）。
不要在未修复的情况下使用 `git commit --no-verify` 绕过检查。
