# 公务员考试计时器 (GongkaoTimer)

一款专为公务员考试（国考 / 省考）备考打造的 **原生极简计时桌面软件**，提供 **macOS 原生版**（SwiftUI + AppKit）与 **Windows 原生版**（C# WPF），轻量流畅、双击即用。

## 核心功能

- **套卷模式（倒计时 + 分段节奏）**
  - 内置行测国考（120分）、行测省考（120分）、90分钟紧凑卷、申论国考（180分）、申论省考（150分）等预设，支持编辑与自定义。
  - 支持套卷内各模块分段节奏提醒与一键切段打点，自动对比实际耗时与计划时长。
  - 剩余 15 分钟、5 分钟变色与轻声提醒，支持「超时继续正计时」以便统计超时情况。
- **模块刷题模式（高精度秒表 + 子模块滚轮选择）**
  - 内置言语理解、判断推理、资料分析、数量关系、常识/政治理论、申论专项，全部采用高精度 `00:00.00` 秒表正计时。
  - 中央双列滚轮选择器支持快速滚动选择 **子模块**（如选词填空、片段阅读、图形推理等）与 **题数**，并支持单题/按篇计次打点。
- **极简界面与窗口交互**
  - 一体化精简顶栏，支持 **双击顶栏平滑铺满屏幕 / 缩小恢复**，并可一键隐藏左侧边栏进入专注模式。
  - 一键切换 **置顶迷你悬浮窗（macOS `⌘⇧M` / Windows `Ctrl+Shift+M`）**，全屏刷题/看 PDF 时也能稳稳浮在最前面，支持半透明切换。
- **静音礼花鼓励特效**
  - 暂停、停止或交卷保存时自动触发 60fps 静音礼花绽放与「你真棒！」磨砂徽章，全程无声不打扰。
- **历史记录与分级正确率统计**
  - 本地 JSON 持久化存储（macOS：`~/Library/Application Support/GongkaoTimer/`；Windows：`%APPDATA%\GongkaoTimer\`，双端数据格式完全兼容），支持随时编辑已保存记录的 **大模块、子模块、总题数、答对题数、耗时与复盘备注**。
  - 提供 **大模块与子模块分级正确率看板**（带色条指示薄弱题型）、今日/累计时长、近 7 天趋势柱状图、子模块筛选及 **一键导出 CSV**（含 UTF-8 BOM，Excel / Numbers 打开不乱码）。

## 常用快捷键

| 功能 | macOS | Windows |
| --- | --- | --- |
| 开始 / 暂停 / 继续计时 | `Space` | `Space` |
| 套卷切下一模块 / 模块秒表计次 | `Enter` | `Enter` |
| 主窗口 ↔ 置顶迷你悬浮窗切换 | `⌘⇧M` | `Ctrl+Shift+M` |
| 弹窗内快速保存 | `⌘Enter` | `Ctrl+Enter` |

## 仓库目录结构

- 根目录（`Sources/`、`Package.swift`、`scripts/`、`build_app.sh`）：**macOS 原生版**
- [`windows/`](windows/)：**Windows 原生版**（详见 [windows/README.md](windows/README.md)）

## 编译与运行

### macOS 版

环境要求：macOS 14.0+，已安装 Xcode Command Line Tools（Swift 5.10+）。

```bash
chmod +x build_app.sh
./build_app.sh
```

构建完成后将在 `build/公考计时器.app` 生成可直接双击运行或拖入 `/Applications` 的原生 macOS 应用。

### Windows 版

- **直接运行**：前往本仓库 [Releases](https://github.com/jobkoko/GongkaoTimer/releases) 下载单文件 `公考计时器.exe`，绿色免安装、双击即用。
- **自行编译**：无需安装 Visual Studio 或额外 SDK，Windows 10 / 11 自带 `.NET Framework 4.8` 即可一键编译：

```powershell
cd windows
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

或直接双击 `windows\build.bat`，构建完成后将在 `windows\build\公考计时器.exe` 生成单个独立原生可执行文件。
