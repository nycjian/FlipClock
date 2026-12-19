# 翻翻时钟（FlipClock）

仿 Fliqlo 风格的 Windows 11 原生翻页时钟屏保，基于 **.NET 8 + WPF** 开发。

解决 Fliqlo 在 Windows 11 上的常见痛点：无需早已停用的 Adobe Flash、支持 Per-Monitor V2 高 DPI 混合缩放多屏显示、内置纯白高对比数字与可自定义的翻页字体。

## 功能亮点

- **原生 Windows 屏保（`.scr`）**：完整支持 `/s`（全屏运行）、`/p <HWND>`（系统设置小预览窗）、`/c[:HWND]`（设置窗口）。
- **多屏与高 DPI 自适应**：基于 `PerMonitorV2` 清单与 `EnumDisplayMonitors`，每块显示器独立渲染时钟，混合 4K / 1080p 缩放不模糊、不拉伸。
- **自定义时钟字体**：自动读取 Windows 已安装字体，支持关键词检索与下拉项 `12:34` 实时预览，统一粗体渲染并内置防裁切缩放。
- **纯白高对比 + 暗室护眼**：数字与 `AM/PM` 默认纯白 `#FFFFFF`，夜间可通过「亮度」滑块调暗（20%–100%）。
- **实用细节**：12/24 小时制、可选秒卡片、时钟大小（50%–100%）、OLED 防烧屏微移、设置窗口跟随系统浅/深色主题。
- **轻量无联网**：框架依赖单文件约 218 KB，无遥测、无广告、无联网依赖。

## 实机截图

| 默认纯白 · 24 小时制（Segoe UI） | 自定义字体 · 12 小时制 + 显示秒（Consolas） |
| :---: | :---: |
| ![默认纯白 24 小时制](docs/images/fullscreen-24h.png) | ![自定义字体 Consolas 12 小时制](docs/images/fullscreen-custom-font.png) |

| 设置窗口（浅色主题） | 设置窗口（深色主题） |
| :---: | :---: |
| ![设置窗口浅色主题](docs/images/settings-light.png) | ![设置窗口深色主题](docs/images/settings-dark.png) |

## 下载与安装

### 运行要求
- Windows 10 / 11（64 位）
- [.NET 8 桌面运行时（Windows x64）](https://dotnet.microsoft.com/zh-cn/download/dotnet/8.0)（安装脚本会自动检测）

### 安装步骤
1. 前往 [Releases 页面](../../releases/latest) 下载最新版 **`翻翻时钟-v1.1.0.zip`** 并完整解压。
2. 双击 **`安装.cmd`**，按提示通过管理员权限确认（会自动 `Unblock-File`、复制到 `C:\Windows\System32\FlipClock.scr` 并打开 Windows「屏幕保护程序设置」）。
3. 在下拉框确认选中 **`FlipClock`**，设置等待时间（建议短于系统“关闭屏幕”时间），点「确定」即可。

### 卸载步骤
双击文件夹内的 **`卸载.cmd`**，会自动将当前屏保恢复为“无”并删除系统目录中的 `.scr` 文件（是否删除个人配置会单独询问）。

> 个人配置文件位于：`%APPDATA%\FlipClock\settings.json`。由于未购买商业代码签名证书，首次运行若弹出 SmartScreen 提示，点击「更多信息 → 仍要运行」即可。

## 命令行参数

- `FlipClock.scr /s`：全屏启动屏保
- `FlipClock.scr /c`（或无参数）：打开设置窗口
- `FlipClock.scr /p <HWND>`：嵌入指定父窗口进行预览

## 从源码构建与测试

需要安装 [.NET 8 SDK](https://dotnet.microsoft.com/zh-cn/download/dotnet/8.0)：

```powershell
# 运行单元测试
dotnet test tests\FlipClock.Tests\FlipClock.Tests.csproj -nologo

# 发布单文件 FlipClock.scr 并打包到 dist\
.\build.ps1
```

## 开发者与协议

- 开发者：**jian**
- 开源协议：[MIT License](LICENSE)（Copyright © 2026 jian）
