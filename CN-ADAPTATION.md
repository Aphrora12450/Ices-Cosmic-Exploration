# ICE 1.0.0.9 简体中文版 CN-1223 — 国服构建（已同步上游 EC_Prep）

基于 [LeontopodiumNivale14/Ices-Cosmic-Exploration](https://github.com/LeontopodiumNivale14/Ices-Cosmic-Exploration) 修改（原作者：Ice / LeontopodiumNivale14；修改者：极光）。

底包为 `Ices-Cosmic-Exploration-1.0.0.7-zh-CN.zip`。已同步上游 `EC_Prep` 的 1.0.0.9 更新，**保留原有汉化文本，并补译了新增文本**。除两处上游分支的编译修复外，没有额外改动功能逻辑。

## 从上游同步的更新

- 迁移 `ExcelHelper` 到 `ICE.Utilities.Sheets` 命名空间，新增空占位 `CosmicInfo`。
- 新增 MappingTheRealm IPC 与 `Movement` 统一移动层；有 MappingTheRealm 时优先使用它，否则回退到 vnavmesh。
- 新增对 Gather & Chill 的联动：ICE 运行时暂停其被动辅助（passive assist），停止后恢复。
- 更新寻路、暂停、导航就绪状态、寻路失败回退、挂载与移动等逻辑。
- 上游版本号：1.0.0.7 → 1.0.0.9。
- 编译修复：将移动后的 `ExcelHelper` 命名空间改为 `ICE.Utilities.Sheets`，并消除新占位 `CosmicInfo` 与 `CosmicHelper.CosmicInfo` 的歧义。

## 发布信息

- 插件显示名：`Ice's Cosmic Exploration CN-1223`
- Author：`Ice, 极光`
- `RepoUrl`：https://github.com/Aphrora12450/Ices-Cosmic-Exploration
- 国服插件仓库：https://raw.githubusercontent.com/Aphrora12450/Ices-Cosmic-Exploration/Main-Branch/pluginmaster.json
- 当前 Release：https://github.com/Aphrora12450/Ices-Cosmic-Exploration/releases/tag/CN-1223-1.0.0.9
- 当前 Release 附件：`Ices-Cosmic-Exploration-1.0.0.9-zh-CN-CN-1223.zip`
- 旧版 Release（1.0.0.7）：https://github.com/Aphrora12450/Ices-Cosmic-Exploration/releases/tag/CN-1223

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

输出：`artifacts\Ices-Cosmic-Exploration-1.0.0.9-zh-CN-CN-1223.zip`，内容即 Dalamud 可安装插件包（含 `ICE.dll`、`ICE.json` 和依赖）。

## 验证

- 国服 SDK Release 构建：0 错误。
- `ICE.dll` 引用 `Lumina 8.0.0.0`、`FFXIVClientStructs 7.58.1.9794`（与当前国服 Dalamud 15.0.4.3 开发库一致）。
- 使用国服 Dalamud 开发库做程序集加载烟雾测试：588 个类型加载成功，`ICE.ICE` 的 `IDalamudPlugin` 接口和构造函数可解析。
- 尚未在游戏内实测实际功能。
