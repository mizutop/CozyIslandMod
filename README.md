# CozyIslandMod — 舒舒服服的小岛时光多功能修改器

Cozy Island (PCD) 的 MelonLoader Mod — 游戏内修改面板，按 **F9** 打开。

![menu screenshot](Image/1.png)
![menu screenshot](Image/0.png)

## 安装方法

### 1. 安装 MelonLoader

下载 MelonLoader.Installer：

[MelonLoader.Installer.exe 直接下载](https://github.com/LavaGang/MelonLoader.Installer/releases/download/4.3.0/MelonLoader.Installer.exe)

> 或用浏览器打开 [Release 页面](https://github.com/LavaGang/MelonLoader.Installer/releases/tag/4.3.0) 自行选择版本。

打开 MelonLoader.Installer，按以下步骤操作：

1. 在列表中找到 **Cozy Island**（或手动选择游戏 exe）
2. **Install v0.7.2**（越新越好，开发环境为 v0.7.2）
3. 安装完成后，**运行一次游戏**，务必进入游戏主界面再退出（首次运行会生成必要文件）
4. 游戏根目录出现 `MelonLoader/` 和 `Mods/` 文件夹即安装成功

> **如果控制台报错或安装失败**：卸载后尝试降低 MelonLoader 版本（例如 v0.7.1）。

### 2. 安装 Mod

将 `CozyIslandMod.dll` 放入游戏根目录的 `Mods/` 文件夹。

### 3. 启动

启动游戏，进入主界面后按下 **F9** 打开修改面板。

## Steam 游戏根目录快速定位

Steam 库 → 右键 **Cozy Island** → 管理 → 浏览本地文件。

## 快捷键

| 按键 | 功能 |
|------|------|
| **F9** | 打开/关闭修改面板 |
| **F6** | 切换飞行/穿墙模式 |
| **F7** | 向前传送 20 米 |

## 功能面板

| Tab | 功能 |
|---|---|
| **延迟优化** | 状态同步间隔、强制全量同步间隔、延迟弹窗开关、高延迟阈值、自动存档提示开关 |
| **移动增强** | 基础移动速度、疾跑速度、跳跃力度、蹲下倍率、加速响应、重力倍率、最大跨步高度 |
| **自由模式** | 移动/交互/攻击锁定解除、全局动作锁定跳过、版本检测跳过、拾取/交互条件跳过 |
| **物品生成** | 浏览 ES3Prefab 物品列表、按名称/分类搜索、生成到手中/背包、支持目标玩家选择、批量生成 |
| **飞行** | 飞行模式开关 [F6]、飞行速度调节、快速传送（坐标传送/向前传送/玩家传送） |
| **无限属性** | 无限体力（消耗不掉）、自动回复体力（每秒回满）、实时显示当前体力值 |
| **采集加速** | 一击挖矿、一击切菜/采集、伤害倍率滑块（1-100x） |
| **钓鱼/任务** | 自动收杆（鱼上钩自动收线）、EasyQuest 简易任务列表与一键完成、CozyNetworkQuest 网络任务列表与一键完成 |

## 游戏技术栈

| 技术 | 用途 |
|------|------|
| **Unity 2022.3** | 游戏引擎 |
| **Mirror** | 多人联网框架 |
| **YarnSpinner** | 分支对话系统 |
| **Easy Save 3 (ES3)** | 游戏存档系统 |
| **NodeCanvas** | 可视化行为树 |

## 构建

```bash
dotnet build "CozyIslandMod/CozyIslandMod.csproj"
```

需要 .NET Framework 4.7.2 SDK + MelonLoader 依赖（`MelonLoader/net35/` 和 `Managed/`）。

## 模块列表

| 文件 | 功能 |
|------|------|
| `Main.cs` | 主入口 + 8 标签页彩色 GUI 面板 |
| `LatencyOptimizer.cs` | 同步频率、延迟判定、存档提示 |
| `MovementEnhancer.cs` | 移动速度、跳跃、重力（缓存反射优化） |
| `FreedomUnlocker.cs` | 动作解锁、版本跳过、条件跳过 |
| `ExperienceEnhancer.cs` | FPS 显示、射线距离、通知过滤 |
| `NoclipFly.cs` | 飞行/穿墙模式 [F6] |
| `TeleportHelper.cs` | 坐标传送、玩家传送、向前传送 [F7] |
| `InfiniteStats.cs` | 无限体力、自动回满 |
| `FastMining.cs` | 一击挖矿/切菜、伤害倍率 |
| `AutoFish.cs` | 自动收杆 |
| `AutoQuest.cs` | 任务列表与一键完成 |

---

**作者**: Mizuof  
**项目地址**: https://github.com/Mizuof/CozyIslandMod  

*本修改器完全免费，请勿用于商业用途。*
