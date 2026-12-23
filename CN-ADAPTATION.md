# ICE 1.0.0.7 简体中文版 CN-1223 — 国服构建

基于 [LeontopodiumNivale14/Ices-Cosmic-Exploration](https://github.com/LeontopodiumNivale14/Ices-Cosmic-Exploration) 修改（原作者：Ice / LeontopodiumNivale14；修改者：极光）。

底包为 `Ices-Cosmic-Exploration-1.0.0.7-zh-CN.zip`；**没有改动汉化文本或任何 C# 逻辑**。

## 发布信息

- 插件显示名：`Ice's Cosmic Exploration CN-1223`
- Author：`Ice, 极光`
- `RepoUrl`：https://github.com/Aphrora12450/Ices-Cosmic-Exploration
- 国服插件仓库：https://raw.githubusercontent.com/Aphrora12450/Ices-Cosmic-Exploration/Main-Branch/pluginmaster.json
- Release：https://github.com/Aphrora12450/Ices-Cosmic-Exploration/releases/tag/CN-1223
- Release 附件：`Ices-Cosmic-Exploration-1.0.0.7-zh-CN-CN-1223.zip`

## 构建适配

- `ICE/ICE.csproj`、`Glamourer.Api/Glamourer.Api.csproj`、`OtterGui/OtterGui.csproj`、`OtterGui/OtterGuiInternal/OtterGuiInternal.csproj` 改用 `Dalamud.CN.NET.Sdk/15.0.0`。
- `NotificationMasterAPI/NotificationMasterAPI/NotificationMasterAPI.csproj` 的 `DalamudLibPath` 从国际服 `XIVLauncher` 改为国服 `XIVLauncherCN`。
- `ICE/Dalamud.Plugin.Bootstrap.targets` 中 Windows 默认路径同步改为 `XIVLauncherCN`。
- 为让上述子模块内的国服构建改动能保存在本 Fork 中，`OtterGui`、`Glamourer.Api`、`NotificationMasterAPI` 三个依赖目录已随仓库固定为普通文件（vendored），不再依赖外部 submodule。

构建需要本机已安装并至少启动过一次国服 XIVLauncher（`%APPDATA%\XIVLauncherCN\addon\Hooks\dev` 存在），以及 .NET SDK 10。

## 构建

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build-cn.ps1
```

输出：`artifacts\Ices-Cosmic-Exploration-1.0.0.7-zh-CN-CN-1223.zip`，内容即 Dalamud 可安装插件包（含 `ICE.dll`、`ICE.json` 和依赖）。

## 验证

- 国服 SDK Release 构建：0 错误。
- `ICE.dll` 引用 `Lumina 0.0.0.0`、`FFXIVClientStructs 7.58.1.9792`（与国服 Dalamud 15.0.4.3 一致）。
- 使用国服 Dalamud 开发库做程序集加载烟雾测试：573 个类型加载成功，`ICE.ICE` 的 `IDalamudPlugin` 接口和构造函数可解析。
- 尚未在游戏内实测实际功能。
