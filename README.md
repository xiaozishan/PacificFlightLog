# 太平洋飞行日志 · Pacific Flight Log

从邦克山号的飞行甲板出发，驾驶 F4U-1D 随第 84 战斗机中队飞向东海。玩家可以手动飞行，也可以交给僚机 AI 带队，观察编队和海况。

[下载 Windows 和 Android 版本](https://github.com/xiaozishan/PacificFlightLog/releases/latest) · [历史资料与推定](research/行动史料与考证.md) · [海况重建](research/海况考证.md)

## 飞行日志

| 场景 | 飞机 | 任务 |
| --- | --- | --- |
| 珍珠港 · 1941 | B5N2 | 从日方视角进入港区 |
| 杜立特空袭 · 1942 | B-25B | 从大黄蜂号起飞 |
| 拉包尔 | B-25 | 低空进入港湾 |
| 天一号作战 · 1945 | F4U-1D、SB2C、TBM | 从航母起飞，编队接敌 |

剧情序章描写退役飞行教练与学员遭遇风暴。此后的历史场景可以独立进入。对白、故事人物、个别机号、出击间距和部分重建细节属于创作或推定。

## 开始飞行

在 Windows 上完整解压 ZIP，运行 `TenGo/TenGo.exe`。Android 版使用 ARM64，最低系统为 Android 9。手机默认采用性能档，想优先提高帧率可以在设置中试用均衡档。

选择「天一号作战」和 F4U-1D，点「甲板出击」。用 W 或屏幕左侧的油门推至满功率，等甲板员挥手。离舰后保持浅爬升，按 G 和 F 收起落架和襟翼。V 切换视角，Y 切换托管，J 跳到接敌点。手机端对应按钮在屏幕两侧。「全程托管」可观赏整个中队放飞。

1.2.0 以飞行任务为主。帮助页提前列出了膝板选岗，这一版本还不能接管舰艇。

## 从源码构建

1. 用 Unity Hub 打开 **Unity** 目录。工程版本为 **Unity 6000.7.1f1**，场景为 `Assets/Strait.unity`。
2. Windows 选择 **TenGo → Build Windows**。在项目根目录下的 `dist/TenGo/` 中运行 `TenGo.exe`，保留同目录的所有文件和子目录。
3. Android 需要该版本的 Android Build Support、SDK、NDK 和 OpenJDK。将构建目标切到 Android，选择 **TenGo → Build Android**。默认生成本地调试签名的 ARM64 APK。
4. `Unity/Assets/StreamingAssets` 已包含模型、纹理和字体授权。直接构建游戏不需要 Node 或外部建模工具。若要修改舰机生成器，见 `src/` 和 `work/pack*.cjs`。先用 `npm ci` 安装依赖，并按本机 Chrome 路径调整 `work/test.cjs`。

### 复现 Android 的精简纹理包

先在 Unity 编辑器外把 Unity 目录下的 Assets、Packages 和 ProjectSettings 复制到独立的 `Player` 目录。装好 Python 3 和 Pillow 后，在仓库根目录运行以下命令。命令会就地改动副本中的纹理。保持原工程的 Assets 不变，Windows 版继续使用全尺寸纹理。

```sh
python work/MobileAssets.py --assets Player/Assets --aliases
```

最后在 Unity 中打开该副本，按上面的 Android 步骤构建。公开发行的 APK 使用独立签名，源码自行构建的调试包无法直接覆盖它。

## 技术与考证

- [飞行器](research/aircraft.md)、[邦克山号等航母](research/carriers.md)、[大和号](research/yamato.md)、[护航舰](research/escorts.md)
- [人物与衣装](research/人物.md)、[甲板人员骨架](research/crew.md)、[舰炮](research/舰炮操作与射界.md)、[轮机与潜航](research/轮机与潜航.md)
- 部分人体基础网格、肤质与发型采用 MakeHuman 社区的 CC0 核心图形素材。字体为 Noto Sans SC 子集，见 [OFL 授权](Unity/Assets/StreamingAssets/LogCJK-LICENSE.txt)。项目包含由 OpenAI Sound 生成的虚构角色配音、音效和原创配乐。

本项目为历史题材游戏。海况由历史资料和程序模型估算，部分舰机外形与仪表采用可得图纸和尺寸近似。
