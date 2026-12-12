# 琥珀桌宠 · Kohaku Codex Quota Desktop Pet

Windows 上的 Codex 额度桌宠。点击角色查看 5 小时、1 周剩余用量与北京时间重置时间。

![桌宠角色](assets/character.png)

本项目由使用者提出需求，并借助 OpenAI Codex 实现；是个人非商业发布的非官方工具，不代表 OpenAI 或 TYPE-MOON。

当前版本：**v1.2.4**（便携单文件，自带 .NET 运行时）

## 直接使用

下载 Release 里的 `CodexQuotaPet-v1.2.4-windows-x64.zip`，解压后双击 `CodexQuotaPet.exe`。

- 仅需 Windows 10/11 x64；不需要安装 .NET，不需要 Python，不需要跑脚本。
- 显示角色不需要联网。查询额度需要该机已打开并登录官方 Codex Windows 桌面版。
- EXE 未做代码签名，首次运行可能出现 SmartScreen 提示，需手动选择「仍要运行」。

## 功能

- **自由桌面模式（默认）**：按住角色拖动，松手保存屏幕位置；与 Codex「显示智能伙伴」开关相互独立。
- **跟随 Codex 窗口**：右键勾选后回到窗口内活动，切回自由桌面会找回上次的桌面位置。
- **额度卡片**：单击角色开关；卡片打开时首次立即读取，之后约每 1 分钟自动刷新；关闭卡片即停止自动查询。
- **缩放**：右键或托盘菜单 50%～200%，每次 10%，尺寸自动保存。
- **托盘菜单**：手动刷新、恢复位置、退出；菜单里的版本号可查看当前 EXE 路径。
- **单实例**：同一 Windows 会话只保留一份桌宠。
- **独立于插件生命周期**：由桌面代理启动，Codex 插件连接断开不会连带关闭桌宠。

详见 [使用说明](docs/USAGE.md)。

## 隐私

桌宠只在查询额度时调用本机 Codex CLI 的 `account/rateLimits/read`，查询结束即关闭专用子进程。不读取聊天记录、提示词或会话历史，不保存额度历史，不向本项目维护者上传任何数据。位置、模式与缩放保存在 `%LOCALAPPDATA%\CodexQuotaPet\position.json`。

Codex 自身仍会连接 OpenAI 获取额度，因此这不是完全离线的工具。详见 [隐私说明](docs/PRIVACY.md)。

## 从源码构建

需要 .NET 8 SDK。

```powershell
./scripts/build.ps1
```

结果位于 `dist/app/`，可直接运行 `dist/app/CodexQuotaPet.exe`。等价命令：

```powershell
dotnet publish source/CodexQuotaPet.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false -o dist/app
```

## 测试

```powershell
dotnet run --project tests/QuotaPet.Tests.csproj
python tests/test_bridge.py
python tests/test_plugin_package.py
```

在线额度测试需登录 Codex，并会联系 OpenAI：`dotnet run --project tests/Live/QuotaPet.Live.csproj`。

## 目录

| 目录 | 内容 |
|---|---|
| `source/` | WPF 桌宠：窗口、卡片、摆放、缩放与额度读取 |
| `plugin/` | 可选的本地启动桥接（随 Codex 加载自动启动），仅本机集成用 |
| `scripts/` | 构建与打包脚本 |
| `assets/` | 角色 PNG 与生成说明 |
| `vendor/` | CodexQuotaTitle.Core 源码及原 MIT 许可证 |
| `tests/` | 额度模型、启动桥接、插件打包与在线额度测试 |
| `docs/` | 使用、隐私、发布检查、GitHub 发布步骤 |

## 可选：随 Codex 自动启动

v1.2.4 已是独立程序，**不装插件也能正常使用**。若希望随 Codex 自动拉起，需要该机具备 Python 3 与 PATH 中的 Codex CLI：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ./scripts/install.ps1
```

安装后完整退出并重开 Codex 一次，再加载本地聊天。不添加开机启动项，不修改 Codex 客户端。本机桥接包不是通用发行包，MCP 路径由安装脚本按目标机器生成。

## 素材、许可证与限制

当前角色为《月姬》琥珀的 Q 版同人形象，图片由 OpenAI ImageGen 参考用户提供的图片生成，非官方美术。角色与参考画作的权利归相应权利人，未纳入任何代码许可证，公开再分发授权尚未核实。详见 [素材与第三方声明](THIRD_PARTY_NOTICES.md)。

新增项目代码尚未选定通用开源许可证，公开可见不等于授予再分发或商用许可。`vendor/CodexQuotaTitle.Core/` 受原 MIT 许可证约束。详见 [许可状态](LICENSE.md)。

受 Codex 插件接口、登录状态与额度格式变化影响，数据可能暂时不可用或需要后续适配，过期数据会被标记而不是冒充实时值。当前角色为静态图附轻微呼吸效果，不含完整动作库。

## 版本

见 [CHANGELOG.md](CHANGELOG.md) 与 `VERSION`。
