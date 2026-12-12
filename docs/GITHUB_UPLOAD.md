# 发布到 GitHub

仓库：https://github.com/Remorsen7/Kohaku-CODEX-Quota-Desktop-Pet

当前线上：tag `v1.0.0` + Release `CodexQuotaPet-v1.0.0`（附件 `CodexQuotaPet-v1.0.0-windows-x64.zip`，67.54 MB）。

## A. 只更新可执行包（最快）

1. 打开仓库页右侧 **Releases** → **Draft a new release**。
2. **Choose a tag** 输入 `v1.2.4` → 点 `Create new tag: v1.2.4 on publish`；Target 保持 `main`。
3. **Release title**：`CodexQuotaPet v1.2.4`。
4. 说明栏粘贴 `docs/RELEASE_NOTES-v1.2.4.md` 的内容（或直接照 `CHANGELOG.md` 的 v1.2.4 段落扩写）。
5. 拖入 `CodexQuotaPet-v1.2.4-windows-x64.zip` 与 `SHA256SUMS-v1.2.4.txt`。
6. 勾选 **Set as the latest release**，不要勾 pre-release → **Publish release**。

注意：此路径下 `v1.2.4` 的 tag 仍指向 `main` 当前提交（源码是 v1.0.0）。发布说明里要写明「本次仅更新可执行文件」，否则读者会以为能拉到 1.2.4 源码。

## B. 同时更新源码（推荐，仓库完整）

仓库现在的布局是「根目录 README.md + `CodexQuotaPet-v1.0.0/` 源码文件夹」，新版本按同样约定新增 `CodexQuotaPet-v1.2.4/`，不动旧目录，历史可回溯。

```powershell
git clone https://github.com/Remorsen7/Kohaku-CODEX-Quota-Desktop-Pet.git
cd Kohaku-CODEX-Quota-Desktop-Pet

# 把源码 ZIP 解压出的 CodexQuotaPet-v1.2.4 整个文件夹拷到仓库根目录
git add CodexQuotaPet-v1.2.4 README.md
git commit -m "release: v1.2.4 便携单文件版"
git tag v1.2.4
git push origin main --tags
```

根目录 README 建议同步改成指向最新版（原文写的是「后续应该不会更新」）：

```markdown
# Kohaku-CODEX-Quota-Desktop-Pet
巫净琥珀 CODEX 额度桌宠 / Fujyou Kohaku CODEX Quota Desktop Pet

当前版本：**v1.2.4**（便携单文件，解压即用）
下载：[Releases](../../releases/latest) · 说明：[CodexQuotaPet-v1.2.4/README.md](CodexQuotaPet-v1.2.4/README.md)
历史版本：[v1.0.0](CodexQuotaPet-v1.0.0/README.md)

仅支持简体中文。非官方项目，与 OpenAI、TYPE-MOON 无关联。
```

推送后在 Releases 页选中刚推上去的 `v1.2.4` tag，补齐附件与说明即可（步骤同 A 的第 4～6 步）。

## 仓库根目录结构

`README.md`、`CodexQuotaPet-v<版本>/`（内含 `README.md`、`CHANGELOG.md`、`VERSION`、`LICENSE.md`、`THIRD_PARTY_NOTICES.md`、`.gitignore`、`source/`、`plugin/`、`scripts/`、`assets/`、`tests/`、`vendor/`、`docs/`、`licenses/`）。

发版编号统一走 `VERSION`；`vendor/Directory.Build.props` 保留上游真实版本 0.1.11，不随本项目发版重置。

## 不要提交的内容

`.exe`、`.pdb`、`bin/`、`obj/`、`__pycache__/`、`dist/`、`build/`、本机 `.mcp.json`、`position.json`、`error.log`、原始参考 JPG、`plugin-marketplace/`（内含插件缓存与二进制副本）。以上均已在 `.gitignore` 中排除。

## 重新打包

```powershell
./scripts/build.ps1
python scripts/package.py
```

输出在 `dist/releases/`：干净源码 ZIP、Windows 下载 ZIP、`SHA256SUMS-v<版本>.txt`。
