---
name: welcome-settings
description: Open the Windows Welcome Codex settings panel or play its preview when asked to open 启动动画设置 or preview the Codex welcome animation.
---

# Welcome Codex

Use the local interactive settings panel only on a request to open settings or preview the animation.

```powershell
$panel = Join-Path $env:LOCALAPPDATA 'WelcomeCodex\WelcomePanel.exe'
if (Test-Path -LiteralPath $panel -PathType Leaf) {
    Start-Process -FilePath $panel
} else {
    Write-Warning 'Install the Welcome Codex desktop helper first.'
}
```

For an explicit preview add `-ArgumentList '/preview'` to Start-Process. The keyboard shortcut is Ctrl + Alt + S with Codex in the foreground. Do not change settings unless asked.
