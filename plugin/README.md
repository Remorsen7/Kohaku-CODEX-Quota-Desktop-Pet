# 本机额度桌宠自动启动（可选）

这是**仅供本机使用**的启动插件，不是通用发行包。v1.2.4 的桌宠本身已是独立便携程序，不装这个插件也能正常使用；它只是让 Codex 加载本地聊天时顺手把桌宠拉起来。

Codex 加载它的本地 MCP 连接时自动启动内置桌宠程序；如果同一 Windows 会话已有桌宠则跳过。重复打开聊天不会复制桌宠。

桥接仅使用 Python 标准库，通过本地标准输入输出通信。没有网络请求、聊天或文件内容读取、统计上传、系统开机启动项、客户端文件修改或信任绕过。未使用生命周期钩子。

桌宠原有的本机 Codex 额度查询、角色、拖动位置和退出操作保留。用户明确要求时可通过 quota_pet_start 重新启动手动退出的桌宠。

## 本目录文件

| 文件 | 说明 |
|---|---|
| `bridge.py` | 本地 stdio 桥接，启动固定路径的桌宠 |
| `.codex-plugin/plugin.json` | 插件声明 |
| `.mcp.json.example` | MCP 配置模板；真实 `.mcp.json` 由 `scripts/install.ps1` 按本机路径生成 |

`.mcp.json` 含 Python 与插件缓存的**绝对路径**，属于本机配置，不进版本库（已在 `.gitignore` 中排除），只提交 `.mcp.json.example`。

## 安装

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ./scripts/install.ps1
```

要求 Python 3 与 PATH 中的 Codex CLI。首次安装后，在新聊天中加载；必要时重启 Codex。插件加载和 Codex 进程刚出现不是同一时刻，未加载本地插件的首页不会触发。
