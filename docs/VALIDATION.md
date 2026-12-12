# v1.2.4 发布检查

## 本次打包核对（实际执行）

- 在无 `bin/`、`obj/` 的干净副本中 `dotnet build source/CodexQuotaPet.csproj -c Release` 通过：**0 警告、0 错误**（.NET 10 SDK 编译 `net8.0-windows` 目标）。
- `dotnet run --project tests/QuotaPet.Tests.csproj`：**15 项额度模型测试全部通过**（空值、过期、多额度池、倒计时、北京时间、百分比钳制等）。
- `python tests/test_bridge.py`：**8 项桥接测试通过**（初始化、通知无副作用、启动失败不影响 Codex、未知工具拒绝、调用方不能指定 exe 等）。
- `python tests/test_plugin_package.py`：3 项中 2 项通过，1 项按设计跳过（本机 `.mcp.json` 未生成，需先跑 `scripts/install.ps1 -PrepareOnly`）。
- EXE 版本资源：`FileVersion` 为 `1.2.4.0`，`ProductVersion` 为 `1.2.4`。
- 发布包 `CodexQuotaPet-v1.2.4-windows-x64.zip` 内含 `CodexQuotaPet.exe`、`使用说明.md` 与 `licenses/` 四份许可文本；中文文件名带 UTF-8 标志，Windows 解压不乱码。
- 源码 ZIP 共 73 个条目、约 1.6 MB；不含 `bin/`、`obj/`、`__pycache__/`、`.exe`、`.pdb`、`.pyc`、本机 `.mcp.json`、账号配置、聊天记录、运行日志或原始参考 JPG。
- 源码中的绝对路径仅剩 `bridge.py` 调用系统 `C:/Windows/System32/WindowsPowerShell/v1.0/powershell.exe` 一处，属固定系统路径，不含开发者用户名或目录。

## 脱敏复查（实际执行）

- 全树扫描盘符绝对路径、`Users\<用户名>`、`/home/*`：无开发者路径；命中项仅为 `https://` 链接被正则误切，以及上述系统 PowerShell 路径。
- 扫描 `ghp_`/`sk-`/`AKIA`/`xoxb-` 等密钥特征：0 命中。
- 扫描邮箱：仅 `licenses/dotnet-THIRD-PARTY-NOTICES.txt` 内微软与上游作者的公开联系邮箱，与本项目无关。
- 扫描个人信息标记（昵称、角色名、QQ/微信）：0 命中。
- 本机 `.mcp.json` 未随包分发，仅提供 `.mcp.json.example` 占位模板；`.gitignore` 已新增 `.mcp.json`。
- 可执行包内的 `使用说明.md` 已替换为脱敏版：删去「原交付目录」「桌面快捷方式」「插件缓存目录名 1.2.1」等开发机描述。
- 用字符串扫描核对 `CodexQuotaPet.exe`：`Administrator` 命中 4 处，全部来自 .NET 的 `AccountAdministratorSid` / `BuiltinAdministratorsSid` API 名与一条德文错误提示；无 `C:/Users`、无 `WorkBuddy` 路径痕迹。

## 未覆盖

- EXE 未做代码签名，SmartScreen 行为未验证。
- 尚未在更多 Windows 电脑与不同 Codex 版本上回归；Codex 接口或额度格式变化可能需要适配。
- 自动启动插件为单机集成，未做通用安装器验证。
- 未在本仓重新执行 WPF 菜单与窗口跟随的自动化测试；相关结论沿用 v1.2.x 迭代期的实测记录（菜单缩放/尺寸保存/恢复位置、窗口移动事件 15 次全部触发、事件间隔中位数约 21ms，该指标为事件接收间隔而非端到端延迟）。

素材许可状态见项目根目录 `THIRD_PARTY_NOTICES.md`。
