# Welcome Codex

Windows 版 Codex 的冷启动欢迎动画。完全退出 Codex 后，从原来的开始菜单或任务栏再次打开，就能看到自定义签名随窗口出现。按 **Ctrl + Alt + S** 打开设置和预览。

![蓝紫流光背景上的 Welcome to Codex 手写签名](market/plugins/welcome-codex/assets/welcome.png)

[安装](#安装) · [调整效果](#调整效果) · [更新和卸载](#更新和卸载) · [本地数据](#本地数据) · [开发与测试](#开发与测试) · [MIT](LICENSE)

> 社区项目，与 OpenAI 无隶属关系。Codex 插件提供开关和设置入口，Windows 助手负责在主窗口上方播放动画。它不修改 Codex 安装文件。由于两个窗口由不同进程绘制，启动时仍可能短暂露出原生画面。

## 安装

适用于 Windows 11 x64、.NET Framework 4.8 和 Microsoft Store 版 Codex。需要可运行 `codex plugin` 的 Codex CLI。使用默认的 Codex 配置目录最方便。若设置了 `CODEX_HOME`，请确保 CLI、桌面端和登录时的助手使用同一目录。

在 PowerShell 中运行以下命令。建议先阅读 [Setup.ps1](Setup.ps1) 和 [Build.ps1](Build.ps1)。

```powershell
git clone https://github.com/h5455555/welcome-codex.git
Set-Location welcome-codex
codex plugin --help
.\Setup.ps1 -Action Install
```

没有 Git 时，可在 GitHub 选择 **Code → Download ZIP**，解压后在含有 `Setup.ps1` 的目录打开 PowerShell，执行最后两行。若设备策略限制脚本运行，请按本机管理要求审核和运行脚本。

安装程序会在本机编译源码、生成三套背景，把助手和本地插件市场复制到 `%LOCALAPPDATA%\WelcomeCodex`，通过 Codex CLI 注册并启用 `welcome-codex@welcome-codex-local`。它还会在当前用户的 Windows 启动文件夹创建 `Welcome Codex.lnk` 并启动助手。桌面上不会添加快捷方式。

1. 打开 Codex，确认插件列表中的 **Welcome Codex 启动动画** 已启用。
2. 将焦点切到 Codex 主窗口，按 **Ctrl + Alt + S**。修改欢迎词，点击 **预览动画**，再点击 **保存设置**。
3. 完全退出 Codex，等待进程结束后从原入口重新打开。最小化、恢复和打开右键菜单不会重新播放。播放中按 **Esc** 可跳过。

也可以在对话里说「打开 Welcome Codex 启动动画设置」，或在 PowerShell 运行下列命令直接预览。

```powershell
Start-Process "$env:LOCALAPPDATA\WelcomeCodex\WelcomePanel.exe" -ArgumentList '/preview'
```

## 调整效果

| 设置 | 可选项与行为 |
| --- | --- |
| 欢迎文字 | 默认 `Welcome to Codex`，最多 32 个 UTF-16 代码单元。可试试 `Stay curious` 或 `你好 Codex` |
| 手写签名 | 52 个英文字母按路径书写，支持变粗、收笔和微光。空格处提笔，中文、数字、标点逐字浮现 |
| 其他字体 | 简洁无衬线、优雅斜体 |
| 动画主题 | 蓝紫流光、深海星光、暖紫霞光，手动选择 |
| 动画时长 | 自适应模式参考最近最多 7 次有效启动的中位数，就绪后目标约 1.72 秒收尾。也可选 6 秒或 12 秒，加载较慢时会延长 |
| 性能模式 | 智能 15–30 FPS、节能 15 FPS、流畅 30 FPS。切到后台暂停，长时间离开则结束播放 |
| 动态背景与失焦转场 | 关闭后停用背景流动及窗口取帧，使用淡入。预览用模拟界面 |
| 启动时播放 | 仅控制播放。要一并关闭窗口状态管理与快捷键，请在 Codex 的插件列表停用插件 |

助手会跟随 Codex 主窗口的位置、缩放和圆角，并尝试记住上次正常窗口或最大化状态。若在退出过程中又请求启动，检测到旧进程已退出且没有新窗口时，可能补发一次启动请求。

## 更新和卸载

先关掉独立设置面板并等待动画结束。在源码目录执行相应命令。

```powershell
# Git 用户先拉取更新。ZIP 用户直接进入新版解压目录。
git pull --ff-only
.\Setup.ps1 -Action Update
```

更新会重新注册并启用插件，保存上一版助手、面板和背景文件的副本。更新后可在设置里点 **恢复旧版**，校验 SHA-256 后恢复这些文件。首次安装没有上版备份。回滚不改个人设置，也不回退 Codex 应用或插件市场元数据。

```powershell
.\Setup.ps1 -Action Uninstall
```

卸载会停止本项目助手、移除该用户的登录启动项、注销插件和本地市场，并删除安装的程序及市场文件。设置、日志、缓存和备份会保留。若要彻底清理，请在卸载成功后自行确认并删除 `%LOCALAPPDATA%\WelcomeCodex` 中的剩余数据。

## 本地数据

- 助手读取本机 Codex 插件开关、窗口事件、Windows 应用启动事件及 Codex 启动日志中的界面就绪标记。必要时会通过 Windows UI 自动化检测编辑控件是否出现。启动事件不可用时退回窗口监听。
- 启用失焦转场时，播放器仅在目标 Codex 窗口处于前台且界面就绪后尝试取一次客户区画面。画面可能包含聊天内容，仅在内存中缩小和模糊处理，不写入文件。取帧失败或窗口尺寸改变时改用淡入。
- 助手在安装目录保存 `welcome-settings.ini`、窗口尺寸及状态、最近加载耗时、兼容性结果和 `launch-status.log`。日志可能包含时间、进程号、窗口尺寸及性能统计。首帧文件 `first-frame.bin` 来自动画图层，不含工作界面。
- 播放器和助手不上传这些数据。报告问题时请先检查日志，避免公开私人路径、欢迎词或聊天画面。

## 常见问题

**快捷键没有反应**

确认插件已启用、Codex 主窗口在前台，并检查任务管理器中是否有 `WelcomeHost.exe`。快捷键冲突时可直接运行上面的预览命令。若助手没有运行，可以手动启动。

```powershell
Start-Process "$env:LOCALAPPDATA\WelcomeCodex\WelcomeHost.exe" -ArgumentList '/login' -WindowStyle Hidden
```

**启动没动画或首帧闪烁**

请确认桌面应用已完全退出。项目依赖 Store 包标识、主窗口类和启动日志格式，未来版本变化可能影响检测。修改欢迎词、主题、窗口尺寸或显示缩放后，首帧缓存可能需要重新生成。可在设置底部查看兼容性状态。

**只添加了插件却没有动画**

本地市场只提供开关和技能入口。请使用完整安装脚本构建并启动 Windows 助手。

## 开发与测试

构建使用系统 .NET Framework 的 C# 编译器和 WPF，无需额外 NuGet 包。构建产物在 `build\`，不会随源码提交。

```powershell
.\Build.ps1 -Test -Assets -Preview
Start-Process .\build\WelcomePreview.html
```

`-Test` 检查自适应节奏、窗口几何、缓存有效性、手写字形和面板播放控制。`-Assets` 用默认文案重新渲染仓库图标和预览图。`-Preview` 导出独立 HTML 演示。要隔离测试插件注册、更新和卸载，可使用以下命令，测试目录位于 `build\`，跳过真实登录启动项和助手启动。

```powershell
.\Setup.ps1 -Action Install -Sandbox
.\Setup.ps1 -Action Update -Sandbox
.\Setup.ps1 -Action Uninstall -Sandbox
```

| 源码入口 | 用途 |
| --- | --- |
| [PluginWatch.cs](src/PluginWatch.cs) · [PluginGate.cs](src/PluginGate.cs) | 启动监听、插件开关、快捷键 |
| [PluginFollow.cs](src/PluginFollow.cs) · [StablePlacement.cs](src/StablePlacement.cs) | 窗口跟随、圆角和布局恢复 |
| [AdaptiveLoad.cs](src/AdaptiveLoad.cs) · [Motion.cs](src/Motion.cs) | 加载检测、时间曲线与流光 |
| [Alphabet.cs](src/Alphabet.cs) · [BrushInk.cs](src/BrushInk.cs) | 字母路径、排字与笔压 |
| [Glass.cs](src/Glass.cs) · [Focus.cs](src/Focus.cs) · [Sky.cs](src/Sky.cs) | 玻璃图标、失焦转场和程序化背景 |
| [Panel.cs](src/Panel.cs) · [WelcomePanel.xaml](src/WelcomePanel.xaml) | 设置与预览界面 |
| [market](market) | 本地市场、插件清单和技能 |

## 许可

项目代码采用 [MIT License](LICENSE)。OpenAI、Codex 名称及相关商标归各自权利人所有。
