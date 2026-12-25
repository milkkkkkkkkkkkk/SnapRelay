<p align="center"><img src="source/Mark.png" width="72" alt="SnapRelay"></p>
<h1 align="center">SnapRelay</h1>
<p align="center">在 Windows 上框选截图或复制内容，用快捷键发到自己的 Telegram 私聊。</p>

## 下载和使用

[下载 SnapRelay 1.2.1 便携版](dist/SnapRelay-1.2.1.zip?raw=true) · Windows 10 / 11 x64 · .NET Framework 4.8

解压到固定目录，运行 `SnapRelay.exe`。已绑定的用户可以在托盘退出旧版，直接替换同一目录的可执行文件。若移动了程序且启用了开机启动，请重新保存设置以更新启动路径。

| 默认操作 | 效果 |
| --- | --- |
| `Alt + S` | 框选屏幕，松开发送。按 Esc 或右键取消 |
| `Alt + V` | 发送当前剪贴板中的文字、链接、图片或文件 |
| 双击托盘图标 | 管理快捷键、图片压缩、开机启动和机器人绑定 |
| 右键托盘图标 | 查看发送记录或取消等待中的任务 |

设置窗口打开时快捷键暂停。关闭窗口后，程序会继续在托盘运行。

## 首次绑定

1. 在 Telegram 打开 [@BotFather](https://t.me/BotFather)，发送 `/newbot` 创建专用机器人。
2. 将获得的 Token 粘贴到本机的 Telegram 设置页。打开与新机器人的私聊，点击开始，单独发送设置页中的配对码。
3. 点击「验证并绑定」，确认接收会话并保存。复制一段无敏感信息的文字，按 `Alt + V` 测试。

电脑需要能连接 `api.telegram.org`，无需运行 Telegram 桌面版。Telegram 客户端内部的代理设置不会自动应用到 SnapRelay。

## 传输规则

- 剪贴板含多种格式时，按文件、位图、纯文本的顺序选择。只在按下快捷键时读取当前内容。
- 默认按 PNG 文档上传截图。开启照片模式后图片可能被压缩。超过 4096 个 UTF-16 代码单元的文字转为 UTF-8 文本文件。
- 可在资源管理器一次复制多个文件。每个文件最多 50,000,000 字节，跳过文件夹和空文件。请在传输完成前保留原文件。
- 后台队列按顺序处理，最多 100 项。超时后请先检查手机，程序不会自动重发。退出会清空等待队列。

## 隐私

按下发送快捷键即向已绑定的 Telegram 机器人会话发送内容。请先确认剪贴板中没有密码、验证码等敏感信息。机器人消息通过 Telegram 云端传输，不提供端到端加密。

绑定信息由 Windows 当前用户的 DPAPI 加密保存在 `%LOCALAPPDATA%\SnapRelay\settings.dat`。请勿把 Token、配置文件或私人截图提交到仓库或问题反馈中。应用仅在内存中保留最近 15 条操作记录，解除绑定不会删除已发送的消息。

## 构建与测试

在安装了 .NET Framework 4.8 的 64 位 Windows 上，从仓库根目录打开 PowerShell。

```powershell
Set-Location source
.\build.cmd
.\test.cmd
```

构建脚本调用系统自带的 C# 编译器，生成 `source\SnapRelay.exe`。测试需在交互式桌面运行，使用模拟 HTTP 接口检查上传内容和排队行为，不会向 Telegram 发送消息。便携版未做代码签名。
