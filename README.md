# Railglow · 末班巡灯

**Unity 2D 平台跳跃开发题　/　中等　/　桌面键盘　/　1.0**

夜班检修员要让最后一班电车恢复供电。踩亮沿线三座继电器，抓住穿越光束的时机，再赶在橙色站台断电前跃向下一栋楼。六段路线分别穿过铸造街、高架市场、尖塔群、缆索镇、中继站和午夜码头。

![高架市场 · 第二关第 67 步，来自共享 C# 桌面预览](qa/line2-67.png)

## 验收速览

在已激活的 Unity 2022.3.62f3 完成全套复验。练习版 199 步，参考版 1,271 步，六段零坠落。Windows x64 成品构建 0 错误、0 警告并完成窗口输入测试。查看[实测记录](qa/verified.md)、[阶段结果](qa/unity/checks.json)或[最终完成画面](qa/unity/reference-end6.png)。

## 先选用途

- 出题时仅下发 [原始需求](01-brief.md) 和 [starter](starter/Assets/Scenes/NightLine.unity)。起始关已可独立游玩。它只提供单关基础移动、点灯和终点，未实现冲刺、扫描器拦截和平台崩落。
- 验收方保留 [reference](reference/Assets/Scenes/NightLine.unity)、[试玩评分表](qa/playbook.md)、[诊断记录](qa/test.log)、[设计与迭代](02-notes.md)、[来源说明](03-rights.md) 和文件校验清单。六关均属于同一题。
- [qa/run.cmd](qa/run.cmd) 是 Windows 共享代码预览和独立测试入口。它直接编译 Unity 项目中的规则和绘图源文件，使用 Windows 窗体接收按键和显示画面。预览和 Unity 共用数据，但窗口、输入与贴图上传由各自的程序处理。

## 在 Unity 运行

1. 用 Windows x64 和已激活的 Unity 2022.3.62f3（96770f904ca7）。无需第三方包。使用内置渲染管线，输入选择 Input Manager (Old) 或 Both。请把两个项目分别加到 Hub，选包含 Assets、Packages 和 ProjectSettings 的那层目录。首次导入会生成本地 Library。
2. 打开 Assets/Scenes/NightLine.unity，按 Play，点击 Game 视图获得键盘焦点。首屏按 Enter。Game 视图用 16∶9，建议 960 × 540 或更高。非等比窗口用黑边保持 480 × 270 的构图。
3. 成品工程的 Railglow 菜单提供 Verify reference 和 Build Windows 64。前者打开主场景、检查唯一的 RailStation 组件、运行规则与像素检查，成功标记为 RAILGLOW_EDITOR_PASS。后者将 Windows x64 玩家生成到 Build/Railglow.exe，检查构建报告。先保存自己改动过的场景。
4. 也可从题包根目录用 PowerShell 调用下列命令。把第一行改成本机已安装的编辑器。参数使用新解压副本，勿与已打开的工程争用同一目录。

```powershell
$unity = 'D:\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$project = (Resolve-Path -LiteralPath '.\reference').Path
& $unity -batchmode -nographics -quit -projectPath $project -executeMethod Railglow.EditorTools.RailBuild.Verify -logFile "$project\verify.log" | Out-Host
Select-String -LiteralPath "$project\verify.log" -Pattern 'RAILGLOW_EDITOR_PASS','error CS'
```

## 可重复的编辑器检查

在 Windows x64 使用有许可的 Unity 2022.3.62f3、支持图形显示的桌面环境和 Python 3.9 以上版本。建议在有足够空间的可写目录工作。请将编辑器路径改为本机对应版本。执行前不要在编辑器中打开测试用临时副本。

~~~powershell
python qa/verify_unity.py "D:\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" --work .
~~~

[启动脚本](qa/verify_unity.py) 会先核对文件摘要，创建独立临时工程。先对原始成品执行场景和规则校验，再在练习工程的临时副本进入 Play Mode。随后构建没有注入测试代码的 Windows x64 成品并检查其启动日志。最后在成品临时副本进入 Play Mode，检查六条路线。可用 `--skip-build` 单独检验场景和 Play Mode。

[Play Mode 检查脚本](qa/RailPlayCheck.cs) 只复制到临时工程的 Assets/Editor 中。先等待原场景的 RailStation 在运行中生成画面，再在同一组件的规则对象上输入逐步操作，复核位置、点灯、重生旗位及站台倒计时。检查暂停恢复、重新游玩、返回标题，并比对程序画面与 Texture2D 回读数据。动作使用逻辑按键记录，真实键盘焦点和最终画面仍可按[试玩表](qa/playbook.md)另行复核。

**预期判据**　退出码为 0，日志出现 RAILGLOW_EDITOR_PASS、RAIL_PLAY_PASS starter、RAIL_PLAY_PASS reference 和 RAILGLOW_UNITY_SUITE_PASS。若含构建，另需 RAILGLOW_BUILD_PASS 和 WINDOWS_PLAYER_BOOT_PASS。脚本把检查日志、逐阶段 checks.json 和 480×270 BGRA 纹理保存在输出的临时目录内。日志可能含本地路径和授权环境信息，请勿将原始日志直接对外发送。可加 `--prepare-only` 仅检查材料和建立测试目录。

以上为复验步骤，实际完成范围参见[验证记录](qa/verified.md)。

## 在 Windows 复核

Windows x64 和 .NET Framework 4.x 自带的 Framework64/v4.0.30319/csc.exe 即可。使用文件管理器双击 qa/run.cmd 可试玩六关。或进入 qa 后在终端运行下列命令。脚本把本次编译结果放到单独临时目录，未在题包中放置预编译程序。

| 命令 | 预期 |
|---|---|
| `./run.cmd starter` | 用练习工程的 Game.cs 与 Canvas.cs 试玩第一关，抵达后显示 TRAINING COMPLETE |
| `./run.cmd check` | 检查 118 个规则断言，逐列核对 1,271 行操作记录，另跑 60 组时间扰动。异常时退出状态为非零 |
| `./run.cmd starter-check` | 在练习工程通过按键处理器绘制 199 个逻辑步并输出截图目录 |
| `./run.cmd capture` | 通过实际预览窗口的按键处理器逐步绘制六关，按场景输出预览图。不会模拟真人玩家反应时间 |

## 操作和画面

| 操作 | 键位与反馈 |
|---|---|
| 开始、下一关、重新值班 | Enter |
| 左右与起跳 | A / D 或方向左右。空格或上方向键起跳，按住不会连跳 |
| 冲刺 | X。空中按一次，按当前朝向水平推进，落地后充能。穿过红色光束的整个危险区都要在冲刺状态内 |
| 点灯与重生 | 站上黄色菱形平台即可点亮。第二座带旗，激活后失误回到这里，保留灯数。橙色台面踏上后仅维持 36 步 |
| 恢复 | P 暂停和恢复。R 重开当前关。Esc 返回标题。失去焦点后可按 P 继续 |

优先看脚下光带。第一关向右，第四和第六关向左。顶部的 RELAYS 对应三个开关。DASH OK 表示有一次冲刺，CHARGING 表示要重新着地。终点由红锁变绿后再进门。

## 代码与证据

- Game.cs 负责每秒 60 步的固定点规则。RailStation.cs 在 Unity 中采集按键、缓存按下沿并把像素送入 Texture2D。Canvas.cs 绘制城市、列车、角色、像素字形和全部状态。
- RouteTest.cs 根据关卡布局产生一条预设操作带并复跑。qa/route1.csv 到 route6.csv 为锁定的对照记录，qa/Audit.cs 独立读取这些记录逐步复算并比较。每行对应执行完该步的状态。tick 从 1 开始，buttons 位值是左 1、右 2、起跳 4、冲刺 8，同时按则相加。x16、y16 除以 16 得到逻辑像素坐标，原点在左上，人物位置指脚底中心。ground 为站台序号，−1 表示空中。lit 为 1、2、4 三个继电器位的和。boost 是剩余冲刺步数，fuse 是站台寿命，−1 表示尚未触发。checkpoint 为重生站台。state 取 1、3、4 时分别为游玩、过关、全程完成。
- [首屏](qa/title.png)、[逆向终关](qa/line6-99.png)、[完成画面](qa/end.png) 从真实 Windows 预览程序导出。实测边界见 [验证记录](qa/verified.md)。

## 预览录像

[六段完整回放](qa/Railglow-play.mp4) 由同一份 Game.cs 与 Canvas.cs 按六份 CSV 在 Windows 独立渲染，960 × 540、60 帧每秒、29 秒。每个游戏步均核对横纵坐标，在标题和过关处留有阅读时间。此片展示共享绘图模块，Unity 环境验证范围单列。
