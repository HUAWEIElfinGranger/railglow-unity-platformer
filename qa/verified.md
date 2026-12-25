# Unity 实测与复验记录

2026 年 12 月 25 日，在 Windows x64 使用已激活的 Unity 2022.3.62f3（96770f904ca7）从干净副本运行。以下操作全部由脚本驱动。Play Mode 通过场景组件的游戏规则接口逐步回放按键。窗口键盘焦点和自由操作请按[试玩评分表](playbook.md)复核。

## 可直接核对的结果

| 阶段 | 观察结果 | 复验材料 |
|---|---|---|
| 成品导入 | NightLine 主场景仅有一个 RailStation，118 项规则检查通过，480×270 画面缓冲有效 | [阶段记录](unity/checks.json) |
| 练习工程 Play Mode | 实际启动后，从标题到练习完成共 199 步，三座继电器全部点亮，零坠落 | [练习终点](unity/starter-end1.png) |
| Windows x64 构建 | Windows Standalone Mono，构建报告为 0 错误、0 警告。构建时成品工程内没有 Play Mode 测试脚本 | [构建标记](unity/checks.json) |
| Windows 成品启动 | 独立启动 Railglow.exe，核对引擎版本、场景加载日志和进程存活，然后结束该次测试 | [启动记录](unity/checks.json) |
| 成品 Play Mode | 六段 1,271 步，18 座继电器，零坠落。重玩后回到第一段，再回到标题 | [终局](unity/reference-end6.png) |

本次执行命令如下。请在解压后的 Railglow 根目录将引号内路径换成本机对应版本，运行环境需要 Python 3.9 以上和支持图形显示的 Windows 桌面。

~~~powershell
python qa/verify_unity.py "D:\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" --work .
~~~

脚本在工作目录新建独立测试副本，核对每阶段退出码和成功标记。终端末行应为 `RAILGLOW_UNITY_SUITE_PASS`。引擎日志包括本机环境信息，因此仅随包提供提取出的阶段标记及结果。checks.json 内的可执行文件摘要记录此次构建，后续构建的文件摘要可能因环境和时间不同而变化。

## Windows 窗口实测

另启动未经测试脚本改动的 Railglow.exe，以自动化工具向实际游戏窗口发送按键。默认窗口标题为 Railglow，客户区为 960×540。实测 Enter 从标题进入第一关 Foundry Row。P 暂停并显示 SERVICE PAUSED，计时为 05.05 秒。暂停时按 D 后角色位置与计时不变。再次按 P 后计时继续，D 可右移，R 令角色回到起点并重置本关时间。上述检查在第一关进行。六关通关数据来自 Unity Play Mode 逻辑回放。

## 六段输入与渲染证据

| 关卡 | 步数 | 目标 | 第 67 步 | 过关 |
|---|---:|---|---|---|
| 1 · Foundry Row | 199 | 三灯、零坠落 | [途中](unity/reference-line1.png) | [终点](unity/reference-end1.png) |
| 2 · Sky Market | 212 | 三灯、零坠落 | [途中](unity/reference-line2.png) | [终点](unity/reference-end2.png) |
| 3 · The Spires | 214 | 三灯、零坠落 | [途中](unity/reference-line3.png) | [终点](unity/reference-end3.png) |
| 4 · Cable Town | 216 | 三灯、零坠落 | [途中](unity/reference-line4.png) | [终点](unity/reference-end4.png) |
| 5 · Relay Six | 217 | 三灯、零坠落 | [途中](unity/reference-line5.png) | [终点](unity/reference-end5.png) |
| 6 · Midnight Pier | 213 | 三灯、零坠落 | [途中](unity/reference-line6.png) | [终点](unity/reference-end6.png) |

由 [RailPlayCheck.cs](RailPlayCheck.cs) 在每个临时工程的 Play Mode 里等待真实运行帧，再从 NightLine 场景中取得唯一的 RailStation。按 CSV 逐步输入按键，检查角色横纵位置、脚下平台、点灯状态、冲刺、易碎台、旗位与场景状态。每段第 18 步测试暂停和恢复。各段不写入预设角色坐标。第一段结束时，练习版进入终局，参考版继续到下一段。

图像来自该组件在 Unity 中上传的 Texture2D 回读。练习版 3 张，参考版 13 张，均为 480×270。已比较绘制缓冲和回读的 BGRA 数据，并将 PNG 解码回原始像素逐字节核对。随包的 MP4 和 qa 根目录的旧版截图使用共享规则的 Windows 预览程序生成。它们与此处的 Unity 纹理证据分开记录。

## 独立回归检查

Windows 自带 .NET Framework 4.x 编译器的 64 位环境可运行 `qa\run.cmd check`。118 项规则断言全部通过。独立重放六份 CSV 后，将 10 次冲刺逐次提前或推迟 1、2、3 步，60 种时机变化全部通过。另有 42 种缺灯门禁反例和 8 块易碎台。可查[规则输出](test.log)。

在单独的临时副本中逐个更改三个字段，校验器均在目标行报错。第二关第 55 步将按钮从 10 改成 2，角色水平位置当步偏离。第三关第 126 步将站台寿命 36 写成 35，以及第六关第 213 步将灯值 7 写成 6，均在该字段被识别。为便于记录失败，测试入口只增加捕获异常及返回非零退出码的处理。原始 CSV 未改动。详情见[复跑记录](recheck.log)。
