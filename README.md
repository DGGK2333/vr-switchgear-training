# VR 配电柜停送电安全操作实训系统

面试作品集 Demo。**当前状态：可运行，6 步流程全通，自动化自检 42/42 通过；含程序化音效 / 光影 / 材质一层。**

Unity **2022.3.62f3c1**（内置渲染管线）· XR Interaction Toolkit **2.6.5** · ProBuilder · 无头显（XR Device Simulator）

仓库：<https://github.com/DGGK2333/vr-switchgear-training>

**不想装 Unity？** 直接下 Windows 整包，解压双击 `Demo.exe`：
<https://github.com/DGGK2333/vr-switchgear-training/releases/latest>

场景：`Assets/Scenes/SampleScene.unity`

## 演示视频（46 秒）

[![点击播放：VR 配电柜停送电实训演示](demo/cover.jpg)](https://github.com/DGGK2333/vr-switchgear-training/releases/download/v1.0.0/switchgear_demo.mp4)

一条片子两条线：**正常走完 100 分 · 优秀**；另一条故意走错，系统当场判「未核对设备编号 −5」「操作顺序错误 −10」，结算 **85 分 · 违规 2 次**。

- 播放 / 下载：[switchgear_demo.mp4](https://github.com/DGGK2333/vr-switchgear-training/releases/download/v1.0.0/switchgear_demo.mp4)（46.5s · 1920×1080 · 8 MB）
- 字幕：[subtitles.srt](demo/subtitles.srt) · 作品说明：[作品说明卡.md](demo/作品说明卡.md)
- 单纯想看画面：[demo/](demo/) 目录里也有同一份 mp4

<div>

![HUD 与柜体](Screenshots/01_step1_hud.png)
![柜内元件（开门后）](Screenshots/03_interior.png)
![带电操作判死后的结算](Screenshots/02_result_panel.png)

</div>
授权与第三方素材说明见 [LICENSE-第三方说明.md](LICENSE-第三方说明.md)。

---

## 一、30 秒跑起来

1. 打开工程 `C:\Users\Administrator\配电柜`，等编译结束
2. 打开 `Assets/Scenes/SampleScene.unity`
3. 菜单 **VR Training → 一键装配 Demo 场景**（幂等；会顺带把 XR 输入绑好）
4. 点 Play，然后照下面第二节的按键操作

![img](Screenshots/01_step1_hud.png)

已装配内容（一键完成，不需要手动拖字段）：

| 项 | 状态 |
|---|---|
| 环境 | 地面 / 背墙 / 侧墙 / 安全线 / 工具架 / 主光 + 补光 / 环境色 |
| 站位 | XR Origin 位于柜前 2.2 m，面朝柜门（柜门朝 +Z，所以朝向转了 180°） |
| HUD | World Space Canvas 挂在 Main Camera 下 0.6 m，SimHei 字体（中文不会变方块） |
| 结算面板 | Canvas 下半区，CanvasGroup 控显隐，`R` 键或射线点按钮重开 |
| 交互 | 工单 / 铭牌 / 拨杆 / 挂钩插槽 / 3 个验电点 / 检查目标 / 复电按钮 / 门把手 全部挂好并接线 |
| 输入 | 双手射线、扳机、头显位姿全部绑到 `XRI Default Input Actions`（原来全是空绑定） |
| 视觉反馈 | 当前步骤目标高亮（共享材质 + PropertyBlock，不掉批次，带呼吸脉动）；拨杆随分合闸转动；带电绿灯 / 分闸红灯 + 辉光贴片 |
| 光影 | 吊顶 ×2（灯壳 + 发光扩散板 + 带 cookie 的聚光灯，柜顶那盏带软阴影）、前后冷暖双光、实时反射探针、接触阴影贴片、黄黑警示带 |
| 材质 | 14 张程序化贴图（喷塑橘皮法线 / 拉丝金属 / 铜排氧化 / 水泥孔隙 / 墙面 / 警示条）按"料"套到 17 个材质，金属度与光滑度分层 |
| 声音 | 14 条程序化合成音效 + 事件驱动的音频导演 + 手柄震动（详见第十二节） |
| 复位 | 重新开始时自动关门、收牌、收工单、清槽、清速度 |
| 训练系统 | TrainingSession + 6 步骤 + 5 违规 已绑定 |

---

## 二、模拟器怎么操作

> 场景里会浮一个「XR Device Simulator」帮助面板，**以面板显示的按键为准**（不同版本略有差异）。下面是本项目这一版的实测映射。

**头和身体**

| 动作 | 按键 |
|---|---|
| 前后左右平移 | `W` `A` `S` `D` |
| 升降 | `Q` / `E` |
| 转头 | 按住鼠标**右键**拖动 |
| 复位到初始位姿 | `V` |
| 循环切换设备 | `Tab` |
| 停止当前操控 | `Esc` |

**双手**（必须先把控制权交给某只手，否则扳机只对"当前操控的手"生效）

| 动作 | 按键 |
|---|---|
| 临时操控左手 | 按住 `Left Shift` |
| 临时操控右手 | 按住 `Space` |
| 粘住/松开左手 | `T` 切换 |
| 粘住/松开右手 | `Y` 切换 |

**手柄按键**（`deviceMode = Controller`，默认）

| 动作 | 按键 |
|---|---|
| **抓取 / 选中**（拿工单、挂牌、点交互物） | `G`（握持 Grip）**或** 鼠标**左键** |
| 点 UI（重新开始按钮） | 鼠标**左键** |
| 主键 / 次键 / Menu | `B` / `N` / `M` |

> 选中的是 **Toggle**：点一下抓住、再点一下放开，不用一直按住。
> 注意：XR ITK 官方样例把「选中」绑在 **Grip** 上，扳机只做 Activate。本工程额外把扳机和鼠标左键也接到选中上，两种按法都能用。

若按 `H` 切到**手模式**：Grab=`K`、Pinch=`M`、Poke=`N`、Fist=`P`、Open=`O`。

### 拿起工单（步骤 1 的前置）

1. 按住鼠标右键拖动，转身看向右手边的工具架——白纸印着「工作票 GGD-01」
2. 按住 `Space` 把控制权交给右手，手会跟着鼠标走
3. 射线压到工单上，**按 `G`（或点一下鼠标左键）** → 抓住（远处会被 force grab 拉到手里）
4. 保持按住 `Space` 移动手，把工单拿开；再按一次 `G`/左键即放开
5. 用射线点柜门铭牌（上面印着 GGD-01）核对编号 → 步骤 1 通过

⚠️ **先拿工单再点铭牌**。空手点铭牌会记「未核对设备编号 -5」，步骤不推进（这是设计，不是 bug）。

抓的时候如果点不动：确认已经按住 `Space`（手没被操控时扳机不作用于那只手）；确认射线端点压在工作票纸面上，而不是旁边的空处。

---

## 三、目录结构

```
Assets/
├── Scenes/SampleScene.unity           # 全部内容都在这一场景里
├── TrainingData/
│   ├── Sample/                        # 6 步骤 + 5 违规 + 1 流程（ScriptableObject）
│   ├── Materials/                     # 白模/环境/工作票材质（已套贴图）
│   ├── Textures/                      # 14 张程序化贴图（法线/水泥/拉丝/警示条/光晕/cookie）
│   ├── Audio/                         # 14 条程序化合成音效（WAV，无外部素材依赖）
│   └── Fonts/simhei.ttf               # UI 中文字体（从系统复制进来）
└── Scripts/
    ├── Core/                          # 不依赖 XR 包
    │   ├── TrainingStep.cs            # 步骤（前置条件 + 验电点数 + 是否要工单）
    │   ├── TrainingProcedure.cs       # 流程（步骤列表 + 评分规则）
    │   ├── ViolationDefinition.cs     # 违规项（扣分 / 是否直接判死）
    │   ├── TrainingActionSpec.cs      # 「交互 → 训练事件」映射（10 种动作）
    │   ├── TrainingSession.cs         # 状态机 + 计时 + 违规记账 + 验电计数 + 结算
    │   ├── TrainingReport.cs          # 结算数据模型
    │   ├── TrainingHUD.cs             # 过程 HUD
    │   ├── ResultPanel.cs             # 结算面板
    │   ├── Highlightable.cs           # 单物体高亮（MaterialPropertyBlock）
    │   ├── StepHighlighter.cs         # 步骤 → 高亮目标 的路由
    │   ├── CabinetVisuals.cs          # 拨杆角度 + 指示灯 + 灯光辉光
    │   ├── RestartReset.cs            # 重开时复位物理现场（门/牌/工单/插槽）
    │   └── ReflectionProbeRefresh.cs  # 实时反射探针的显式刷新（ViaScripting 必须自己刷）
    ├── Audio/                         # 声音层，不依赖 XR
    │   ├── TrainingAudio.cs           # 音频导演：订阅会话事件 + AudioSource 池 + 3D/2D 混播
    │   └── XRHaptics.cs               # 手柄震动（选中/插槽/电源/判死）
    ├── XR/                            # 唯一依赖 XR ITK 的一层
    │   ├── XRSelectAction.cs          # 选中/抓取 → 训练事件
    │   ├── XRSocketAction.cs          # 插槽插入/取出 → 训练事件（摘牌自动解锁）
    │   └── DoorController.cs          # 门把手开关门（绕铰链平滑摆动）
    ├── Editor/
    │   ├── DemoSceneBuilder.cs        # 一键装配（上面那个菜单）
    │   ├── XRInputBinder.cs           # 绑定手柄/头显输入动作
    │   ├── CabinetBuilder.cs          # 生成配电柜白模（壳体 + 内部布置）
    │   ├── InteractionPropsBuilder.cs # 补充挂牌/验电点/复电按钮
    │   ├── TrainingSampleGenerator.cs # 生成示例资产
    │   ├── TrainingProcedureValidator.cs # 资产校验
    │   ├── AudioBankBuilder.cs        # 程序化合成 14 条音效 → WAV（可重出，参数可调）
    │   ├── TextureFactory.cs          # 程序化生成 14 张贴图 → PNG（无缝平铺）
    │   ├── LookDevBuilder.cs          # 光影 / 材质 / 音效 一键增强（幂等）
    │   └── SceneCapture.cs            # 一键出图（RenderTexture 渲染，不依赖 Game 视图）
    └── Tests/DemoWalkthrough.cs       # 无头显自检：走完 6 步 + 违规分支 + 复位
```

**分层要点**：`Core` 不认识 XR。换交互方案（手势、鼠标、键控）只需替换 `XR/` 三个文件，流程和评分一行不改。

---

## 四、验收结果

### 自动化自检（已跑通 42/42）

`Assets/Scripts/Tests/DemoWalkthrough.cs` 在 Play 模式驱动真实配置走完整流程，结果打到 Console：

```
===== WALKTHROUGH  pass=42 fail=0 =====
  PASS  autoStart 已开始训练
  PASS  起始步骤 = step_01
  PASS  没拿工单点铭牌不推进
  PASS  没拿工单记 1 次违规
  PASS  1.2 秒内重复误触只记一次
  PASS  工单已拿起
  PASS  拿工单后点铭牌进入 step_02
  PASS  进入 step_02 柜门自动打开
  PASS  未断电挂牌不推进步骤
  PASS  未断电挂牌再记 1 次违规（累计 2）
  PASS  插槽插入后状态为上锁
  PASS  摘牌后解锁
  PASS  拉杆后断电
  PASS  断电完成 step_02
  PASS  挂牌完成 step_03
  PASS  验 1 点不推进
  PASS  重复验同一点不重复计数
  PASS  验 2 点不推进
  PASS  验满 3 点完成 step_04
  PASS  检查作业完成 step_05
  PASS  复电后训练结束
  PASS  结算报告已产生
  PASS  违规扣分累计 15（-5 未核对 + -10 顺序错误）
  PASS  分数 = 100 - 违规扣分 - 超时扣分
  PASS  评级与及格线一致
  PASS  结算面板已弹出
  PASS  模拟上一局手里还抓着挂牌
  PASS  重开后回到 step_01
  PASS  重开后已释放所有选中
  PASS  重开后没有误记违规
  PASS  重开后挂牌回到工具架
  PASS  重开后工单回到工具架
  PASS  重开后工单持有状态已清空
  PASS  重开后柜门已关闭
  PASS  重开后插槽已清空
  PASS  牌子被插槽吸住
  PASS  重开后插槽已踢空
  PASS  重开后挂牌不在挂钩上
  PASS  重开后没有因插槽误记 -10
  PASS  重开后挂牌仍在工具架
  PASS  带电触碰铜排 → 立即结束
  PASS  带电操作记为严重违规
```

分数断言不写死 85，改成 `100 - 违规扣分 - 超时扣分`，避免跑超 180 秒标准时长时误报。

跑法：Play 模式下执行

```csharp
new GameObject("Walkthrough").AddComponent<VRTraining.Tests.DemoWalkthrough>();
```

### 手动 6 条（模拟器/头显都要过）

1. HUD 显示「步骤 1/6 · 核对设备编号」，工单和铭牌发蓝光
2. 抓工单 → 点铭牌 → 跳到步骤 2，高亮移到拨杆
3. 不拉闸就挂锁 → HUD 闪「违规：操作顺序错误（-10）」，步骤不推进
4. 拉下拨杆（绿灯灭、红灯亮）→ 再挂牌 → 步骤推进
5. 三个验电点依次触碰，HUD 显示「验电 1/3」「2/3」，验满才进下一步
6. 走完 6 步 → 结算面板弹出；按 `R` 或点「重新开始」重置

**最出彩的 3 秒**：训练开始后直接点柜内铜排 → 立即「带电操作」判死，结算 0 分「不合格（严重违规）」。

### 射线可达性（已实测）

从相机向 9 个交互目标各打一条 `Physics.Raycast`（默认射线层，排除 `Ignore Raycast`），全部命中目标本体，没有一件被柜门或柜体挡住：

```
Breaker_Lever / TestPoint_1 / InspectionTarget / NamePlate /
TagHook / RecloseButton / Busbar_1 / SafetyTag / Door_Handle   全部 OK
```

视听增强加了门板压筋、百叶、螺钉、柜内线槽等装饰件后，重新实测 **11 个目标**（补 TestPoint_2/3）
仍然逐一命中——装饰件一律不带碰撞体，不会抢射线。

---

## 五、接线表（装配器已按此写好，手动改场景时对照）

| 步骤 | 物体 | 组件 | 动作（顺序敏感） |
|---|---|---|---|
| 1 核对编号 | `WorkOrder` | XRGrabInteractable + XRSelectAction | `PickWorkOrder`（拿起即置位，无步骤要求） |
| 1 核对编号 | `NamePlate` | XRSimpleInteractable + XRSelectAction | `CompleteStep` @step_01，错步 `v_missing_check`；步骤本身 `requiresWorkOrder` |
| 2 断电 | `Breaker_Lever` | 同上 | ① `TogglePower` ② `CompleteStep` @step_02 ③ `CompleteStep` @step_06（后两条 silent） |
| 带电触摸 | `MainBreaker` `Busbar_1..3` | 同上 | `RaiseViolationIfLive` → `v_power_live`（带电才记，已断电只打日志） |
| 3 挂牌 | `TagHook`（柜体右侧立沿 x=0.435 / y=1.18 / z=0.315，门面上找不到） | XRSocketInteractor + XRSocketAction | 插入：① `LockOut` ② `CompleteStep` @step_03；取出：`Unlock` |
| 4 验电 | `TestPoint_1..3` | XRSimpleInteractable + XRSelectAction | `VerifyPoint` @step_04（按物体名去重计数，满 3 才推进） |
| 5 检查 | `InspectionTarget` | 同上 | `CompleteStep` @step_05（要求已断电 + 已上锁） |
| 6 复电 | `RecloseButton`（同一立沿下方 y=1.05） | 同上 | ① `Unlock` ② `PowerOn` ③ `CompleteStep` @step_06 |
| 开门 | `Door_Handle` | XRSimpleInteractable + DoorController | 点一下开/关，绕 `DoorPivot` 平滑转 -100° |

`silentMismatch` 的作用：同一物体挂多条分步骤动作时，不匹配的那条静默跳过，否则步骤 2 拉杆会被步骤 6 那条误判违规。

**命名必须完全一致（含大小写）**：`SafetyTag` 是插槽白名单，`requiredObjectName` 与 GameObject 名不符就永远不触发。

---

## 六、系统的三个关键设计

**1. 流程 = 资产，不是代码**
步骤、前置条件（断电/上锁/拿工单）、验电点数、扣分、评级、标准时长全在 `Assets/TrainingData/Sample/*.asset`。换成「减速机检修」只改资产，场景物体和脚本复用。

**2. 交互层只上报事件**
`XRSelectAction` / `XRSocketAction` 把 XR 事件翻译成 `TrainingActionSpec` 列表，`TrainingSession` 是唯一状态源。所有判定集中在 `CompleteCurrentStep()`：

```csharp
if (step.requiresWorkOrder && !IsWorkOrderHeld) { ReportViolation(...); return; }
if (step.requiresPowerOff && !IsPowerOff) { ReportViolation(...); return; }   // 不推进，只记账
if (step.requiresLockout && !IsLockedOut) { ReportViolation(...); return; }
StepCompleted?.Invoke(step, currentIndex); AdvanceTo(currentIndex + 1);
```

**3. 验电是逐点计数，不是点一次就过**
三相验电是安全要害。`TrainingStep.requiredVerifyPoints = 3`，`TrainingSession.VerifyPoint(pointId)` 按物体名去重、带电时不计数，满 3 点才完成步骤——否则一次点击就能跳过验电，这个 demo 的说服力会当场崩。

评分：`finalScore = clamp(100 - 违规扣分 - 超时扣分, 0, 100)`；即时判死的违规直接 0 分并终止，评级「不合格（严重违规）」。

---

## 七、审查记录（修掉的问题）

| 问题 | 严重度 | 处理 |
|---|---|---|
| 柜体是**实心方块**，柜内元件全被包在里面：开门只看到一块灰板，射线也打不进去 | 致命 | 柜体改成五面板壳（后/左右/上下），内部件改贴安装板，实测 9 个目标射线全部直达 |
| XR Origin 的全部输入动作是**内联空绑定**（37 处 `m_UseReference: 0`、36 个空绑定表），射线画得出来但按键全无反应，头显位姿也不跟手 | 致命 | 新增 `XRInputBinder`，把双手射线/扳机/头显位姿绑到 `XRI Default Input Actions`；装配器自动执行，23 个动作已绑 |
| 官方样例把「选中」绑在 **Grip** 上、扳机只做 Activate，按鼠标左键永远抓不住东西 | 致命（这就是"点了没反应"） | 运行期 `XRInputDefaults` 给双手 Select 追加 `{TriggerButton}`、给右手再追加 `<Mouse>/leftButton`，并改成 **Toggle**（点一下抓住、再点一下放开） |
| 挂牌/工单的刚体被物理解算一路挤飞（几十米外，重开复位断言直接红） | 高 | 两个道具改成 **kinematic** 刚体（抓取时由 XR 驱动，不参与解算），并加阻尼、拉开两者间距、加宽工具架避开立柱 |
| 工单同时挂了 XRGrabInteractable 和 XRSimpleInteractable，同一个 Collider 被两个 Interactable 抢注册 | 中 | 只保留 XRGrabInteractable，事件直接挂到它上面 |
| 挂钩和复电按钮长在**门面上**，门一开就转到侧面正对左墙，玩家找不到（柜门挂钩） | 高 | 两者重挂到柜体右前立沿，门开门关都在视线上 |
| 落位归一化用的是门板局部坐标，重挂到柜体后又被覆盖回门上（按钮跑到门板坐标 (0.1,0.2,0.022)） | 中 | 归一化改成柜体坐标 |
| 对 kinematic 刚体写 velocity 会刷警告 | 低 | 加 `!isKinematic` 判断 |
| 门在开局就打开，步骤 1 的铭牌（在门面上）变成侧对玩家 | 中 | 改为进入 step_02 才自动开门，重开回到关门 |
| 连点同一个错误目标会**每次**扣分（试玩几下分数就归零），演示时很难看 | 中 | 同一条违规 1.2 秒内合并计数，只记一次 |
| 从未打过包，无法证明交付物能跑 | 中 | 已出 Windows 包并实机启动验证：初始化无异常，Player.log 干净 |
| 重开时牌子若**还插在挂钩里**，插槽会在复位后重新吸住它 → 误判 step_03 错步，白扣 10 分 | 高 | 重开顺序改为：放掉抓取 → 踢空插槽 → 收走道具 → 同步物理；并在 0.6 s 压位窗口内持续踢插槽、同时让插槽动作静音 |
| 通关后按 R 重开时，上一局手里的挂牌仍被射线抓着，会自己蹭进插槽触发 step_03 错步判定，白扣 10 分 | 高 | 重开时先 `SelectExit` 释放所有交互器，再复位；复位后 0.6 秒内继续压住位置 |
| 步骤 1 文案说「拿起工单」但场景里**没有工单**，只能抓挂牌 | 高 | 生成带印字的可抓工单，`requiresWorkOrder` 进前置条件，重开自动收回 |
| 复电按钮按世界坐标当局部坐标摆位，浮在门外 0.3 m | 高 | 修 builder，装配器再加落位归一化兜底 |
| 结算面板挂在自己身上又 `SetActive(false)` 自己，收不到结算事件 | 高 | 改 CanvasGroup 控 alpha，物体常驻 active |
| 一次点击就能跳过三相验电 | 高 | 改逐点计数 + 专项断言 |
| 重新开始只重置状态，现场留一地残留（门开着、牌子还在插槽、工单丢在地上） | 中 | `RestartReset`：关门、收牌、收工单、清速度、清槽 |
| 挂牌悬空、工单/铭牌纸片只有 4–6 mm 厚，近手抓不住 | 中 | 挂牌落台面；纸片碰撞体按 z 加厚到 2 cm |
| 交互目标碰撞体等于视觉尺寸（验电点仅 3 cm） | 中 | 放大 1.4–2.2 倍，视觉不动 |
| Canvas 同时挂 `GraphicRaycaster` 与 `TrackedDeviceGraphicRaycaster` | 低 | 删掉前者 |
| 高亮靠 `renderer.materials` 开关键字，掉批次 | 低 | 改共享材质 + PropertyBlock |
| 场景 0 个静态物体 | 低 | 17 个不动件标静态；会动的（门/拨杆/挂牌/工单）不标 |
| `com.coplaydev.unity-mcp` 是 `file:` 外部路径，换机器报缺包 | 中 | 包已 embed 进 `Packages/` |
| 缺 `.gitignore`、`productName` 是「配电柜」、AA=0 | 低 | 已补 `.gitignore`；改名 / 1.0 / 4x MSAA / 开 vsync |
| 字体用中易黑体，商用授权需确认 | 中 | 写进 `LICENSE-第三方说明.md`，并给了换思源黑体的做法 |

---

## 八、构建

```
菜单 File → Build Settings → Windows x86_64 → Build
或 MCP: manage_build build target=windows64 output_path=Builds/Win64/Demo.exe
```

现状：`Builds/Win64/Demo.exe`，整包 **113.6 MB**（UnityPlayer.dll 30 MB + Managed 29 MB + 场景/资源数据 74 MB，
含 14 条音效与 14 张贴图），clean build **0 error 0 warning**，实机启动 Player.log 无异常。

发布包已压成 zip 挂在 Release 上（36 MB，解压双击 `Demo.exe` 即玩）：
<https://github.com/DGGK2333/vr-switchgear-training/releases/latest>

`Builds/` 与 `*.zip` 都在 `.gitignore` 里，仓库只存源码；要重新出包就是上面那条菜单 / MCP 命令。

包里保留了 `XR Device Simulator`，所以没头显也能用同一套键鼠操作（`Space` 接管右手、`G`/鼠标左键抓取）。
线下演示直接拷 `Builds/Win64` 整个目录；线上发上面那条 Release 链接。

---

## 九、还能往哪优化（尚未做）

1. ~~录音：挂牌「咔」、拨杆「啪」、错误提示音~~ → 已完成，见第十二节（改为**程序化合成**，无需外部素材）
2. 验电笔做成可抓物体（现在验电是空手点测试点，文案里却说抓笔）
3. `Core` / `XR` / `Editor` / `Tests` 拆 asmdef，别每次改脚本都整工程重编译
4. `Tests/DemoWalkthrough` 用 `#if UNITY_EDITOR` 包起来，别进玩家构建
5. HUD 从"头盔贴纸"改为带阻尼的 lazy-follow
6. Legacy `Text` 换 TMP（需先生成中文字体图集）
7. 同一步连续误触同一物体每次都扣分，可做时间窗去重
8. 后处理（Bloom / AO / 色调映射）仍未接：内置管线要装 Post Processing v2，或迁 URP。
   现在用**辉光贴片 + 接触阴影贴片 + 实时反射**替代，视觉够用但不如真后处理
9. 烘焙 GI 没做：运行时生成的网格没有 lightmap UV2。要 Bake 得先给程序化几何生成 UV2。
   拍照级效果还得靠 [配电柜建模参考.md](配电柜建模参考.md) 里的倒角与真实模型
10. 音效是"程序化拟音"，能听但不是实录。要更真就换成录音/素材库，`AudioBankBuilder` 换掉即可，接线不动

---

## 十、这段经历怎么写进简历

> **VR 配电柜停送电安全操作实训系统** | 独立开发 | 2026.11 - 2026.12
> · 基于 **XR Interaction Toolkit** 实现射线拾取、手柄抓取、Socket 装配三类交互，覆盖工单核对、断路器分合闸、挂牌上锁、三相逐点验电、设备检查与复电全流程
> · 设计**配置化训练框架**：以 **ScriptableObject** 描述步骤、前置条件、验电点数与评分规则，新增设备或流程**无需修改代码**
> · 实现 **5 类违规判定**，支持带电操作**即时判死**与扣分结算，输出用时、违规明细、评级报告
> · 编写**编辑器一键装配工具链**（白模 / 交互物件 / 场景装配 / 输入绑定 / 资产校验 / 光影材质音效），把搭建变成可复现的一步操作
> · 用 **代码程序化合成音效与贴图**（14 条 WAV + 14 张 PNG）：无外部素材依赖、可参数化重出，配合事件驱动的音频导演与手柄震动补齐多模态反馈
> · 在**无头显条件**下用 **XR Device Simulator** 开发，写**无头自检脚本**走完 6 步（42 项断言全绿）验证状态机、违规分支与现场复位
> · 审查中修掉 15 项缺陷，含柜体实心导致射线进不去、XR 输入全空绑定导致按键无响应

⚠️ 别写「真机验证」「72 FPS」——没有头显，写了面试官会让你当场演示。

---

## 十一、常见问题

| 现象 | 原因 | 解决 |
|---|---|---|
| 射线画得出来但点击没反应 | XR Origin 的输入动作是空绑定 | 执行 **VR Training → 绑定 XR 手柄输入**（装配器会自动跑一次） |
| 手不跟鼠标走 | 没把控制权交给那只手 | 按住 `Space`（右）或 `Left Shift`（左），或 `Y`/`T` 粘住 |
| 头不动 / 画面是死的 | 头显位姿没绑 | 同上，绑定工具会一起修 `TrackedPoseDriver` |
| 抓不住工单或挂牌 | 射线端点没压在纸上 | 纸片碰撞体已加厚到 2 cm，仍要压在纸面中心；近距离可改用直接抓 |
| HUD 空白 / 中文变方块 | Legacy Text 默认字体无 CJK | 装配器会复制 `simhei.ttf` 并赋给所有 Text |
| 结算面板不弹 | 面板把自己 `SetActive(false)` 关掉 | 已改 CanvasGroup |
| 面板盖住 HUD | 面板全屏拉伸 | 已锚到画布下半区 |
| 点不到柜内拨杆/验电点 | 柜门挡射线 / 柜体实心 | 门板放 `Ignore Raycast` 层；柜体用壳 |
| 重开后交互点没反应 | `onlyOnce` 标记没复位 | 订阅 `session.Started` 自动复位 |
| Console 报 `找不到 XRBaseInteractable` | 装成 XR ITK 3.x（要 Unity 6） | 锁 2.6.5 |
| 场景丢了 | —— | 删掉 `DistributionCabinet` 后重新执行一键装配即可全量重建 |
| 一点声音都没有 | `AudioDirector` 被删 / `TrainingAudio` 没拿到 clip | 执行 **VR Training → 应用光影·材质·音效增强**；或 **生成音效资源** 后重装 |
| 金属/铜排发闷、发黑 | 实时反射探针没刷（编辑模式下不自动渲染） | 运行时由 `ReflectionProbeRefresh` 刷；编辑模式出图用 **截图** 菜单（会先刷探针） |
| 画面偏暗 / 过曝 | 没有后处理与自动曝光，全靠灯的强度 | 调 `LookDevBuilder.TweakLightsAndQuality()` 里的强度与三层环境色，重跑一次 |
| 觉得音效太吵 | 提示音要走 2D、事件音走 3D | `TrainingAudio.bank` 每条的 `spatialBlend` 与 `volume` 可直接在 Inspector 改 |

---

## 十二、视听增强（音效 / 光影 / 材质）

原来的状态：**0 个 AudioSource、0 个反射探针、17 个纯色 Standard 材质、两盏灯、只有两面墙**。
白模能跑流程，但"一眼像 demo"。这一层把三件事补上，全部**幂等可重跑**。

一键入口：**VR Training → 应用光影·材质·音效增强**（`一键装配 Demo 场景` 末尾也会自动调用，
所以整场景重建不会丢这些内容）。细分菜单：生成音效资源 / 生成材质贴图 / 截图：README 三连图。

### 12.1 音效：14 条，代码合成，没有一条外部素材

`AudioBankBuilder` 直接写 44.1 kHz / 16-bit PCM WAV，固定种子、结果可复现。分层合成：

| 音效 | 合成方式 |
|---|---|
| 拉闸 `Breaker_Off` | 98→48 Hz 扫频闷响（机构弹簧）+ 1.8 kHz 带通噪声脉冲（触头撞击）+ 1.6/2.5/3.9 kHz 非谐波余振（金属）+ 三段 5 kHz 以上窄脉冲（电弧） |
| 合闸 `Breaker_On` | 同上但去掉闷响、余振更短 |
| 开关门 `Door_Open/Close` | 520–2100 Hz 带通噪声 × 12.5 Hz 与 37 Hz 粗糙度调制（铰链摩擦）+ 132 Hz 低吟；关门另加锁舌双响 |
| 挂牌/摘牌 | 3.2 kHz 以上噪声脉冲 + 3.1/4.4 kHz 薄片余振 |
| 验电蜂鸣 | 1046 Hz 正弦 + 22% 二次谐波，tanh 轻过载，10 ms 起音 |
| 步骤完成 / 训练结束 | C5-E5-G5 / E5-G5-C6 铃音（基频 + 2.01× + 3.02×，指数衰减） |
| 违规 / 严重违规 | 116/155/58 Hz 锯齿 + 6.5 Hz 门控 + 带通噪声脏化；严重违规是 900→430 Hz 下行方波警报两遍 |
| 车间底噪 `Ambient_Hum` | 50/100/150/250/350 Hz 整数周期正弦 + 周期化房间噪声，**4.000 s 严格无缝** |

两个容易踩的点，都用测量验证过：

- **循环接缝**：只把尾部淡进开头不行（环回点两侧仍无相关性，会"咔"一声）。
  改成把多生成的 400 ms 尾巴按 `(1-k, k)` 填进开头，接缝跳变 0.0811 → **0.0045**（峰值的 0.5%）。
- **响度**：只按峰值归一，撞击类（能量集中在几毫秒）会比持续音小 30 dB，一个听不见一个炸耳朵。
  改成按"最响 20 ms 窗口的 RMS"归一到每条的目标响度，再峰值限幅到 0.92，实测各条落在 -26…-13 dBFS 的设计区间内。

运行时由 `TrainingAudio` 统一发声：订阅 `Started / PowerChanged / LockoutChanged / StepCompleted /
ViolationRaised / VerifiedPointsChanged / Finished`，8 个 `AudioSource` 池轮转，事件音 3D（按距离衰减）、
提示音混 2D。交互组件不持有 clip，只调 `TrainingAudio.Play(SfxCue.Xxx, 位置)`，换音效不碰代码。
手柄震动：选中/插槽/电源切换/判死分别给了不同强度（`XRHaptics`，`SendHapticImpulse`）。

### 12.2 光影：从"两盏灯"到有反弹关系的房间

- **补全房间**：吊顶 + 右墙 + 玩家背后的前墙 + 墙上线槽/接线盒/桥架。原来只有地板和两面墙，转头就能看到虚空
- **吊顶灯 ×2**：灯壳 + 发光扩散板 + 带 cookie 的聚光灯。柜顶那盏开软阴影作为主影，另一盏只做填充
- **冷暖分离**：主光从玩家后上方 0.9 强度、暖白色；补光是 6 m 半径的冷蓝点光；环境光分天空/赤道/地面三层喂不同朝向的面
- **围合面不投影**：定向光是无限远的，吊顶一挡就把整个房间罩进阴影。真实明暗交给带阴影的聚光灯，墙体只当反光和构图
- **实时反射探针**（128，Realtime + ViaScripting）：没有它，`Metallic` 只是在算一个死黑环境，拉丝和铜排全发闷。
  编辑模式下 Unity 不会自动刷，`ReflectionProbeRefresh` 显式 `RenderProbe()` 几次
- **辉光贴片**：内置管线没有 Bloom，用加法混合的径向贴片顶替指示灯/按钮/灯管的柔光；断电时绿灯的辉光是真灭的
- **接触阴影贴片**：没有 SSAO 时，"物体压在地上"全靠这一笔
- 顺手收短阴影距离（150 → 22 m）、2 级级联、VeryHigh 分辨率——小场景不用把分辨率浪费在看不见的地方

### 12.3 材质：14 张程序化贴图，按"料"而不是"色"分配

`TextureFactory` 在环面上采样值噪声，所以全部**无缝平铺**。生成的是中性灰图，颜色仍由 `_Color` 决定，一套贴图复用到所有表面。

| 料 | 贴图 | 金属度 / 光滑度 |
|---|---|---|
| 喷塑钢板（柜体/柜门/安装板） | 橘皮法线（12 周期 fBm 转法线）+ 极淡色差铝粉颗粒 | 0.16–0.35 / 0.30–0.34 |
| 镀锌钢（底座/铰链/把手/挂钩） | 拉丝（U 慢 V 快各向异性）+ 刷痕法线 | 0.85 / 0.55 |
| 铜排 | 拉丝 + 氧化斑块 + 铜绿点 | 1.00 / 0.45 |
| 深色工程塑料（断路器/线槽） | 细密橡胶颗粒法线 | 0 / 0.42 |
| 水泥地 | 大块污渍 + 砂粒 + 气孔（法线里气孔往下凹） | 0 / 0.14 |
| 墙面/吊顶 | 抹灰色差 + 细橘皮 | 0 / 0.18 |
| 安全线 | 黄黑斜条纹（永久磨损叠加） | 0.10 / 0.35 |

几何细节补了：门板横向压筋 ×2、下部百叶 ×5、铭牌四角螺钉、厂家铭牌、柜内两侧布线槽（含齿口）、
铜排支柱绝缘子、接线端子、接地铜排。**装饰件一律不带碰撞体**，不抢射线。

### 12.4 怎么验收的（没法用眼睛看，就用数字）

改了材质和灯，最容易的自欺是"看着差不多就行"。这里用 `SceneCapture` 固定机位渲染 + 统计量核对，
两张图都在仓库里：[改造前](Screenshots/00_before_lookdev.png) / [改造后](Screenshots/04_after_lookdev.png)。

| 指标 | 改造前 `00_before_lookdev.png` | 改造后 `04_after_lookdev.png` |
|---|---|---|
| 平均亮度 | 144.1 | 82.5 |
| 对比度（亮度 std） | 24.6 | **46.6** |
| 高光起点（p99） | 240.0 | 249.9 |
| 细节能量 ÷ 平均亮度（Laplacian 均值） | 0.0204 | **0.0330**（约 1.6×） |
| 过曝像素占比 | 0.02% | 0.93%（集中在灯管与辉光贴片，属预期） |

对比度从 24.6 到 46.6 就是"平光"变"有明暗关系"；细节能量按亮度归一后仍有 1.6 倍，是贴图法线 + 反射探针的贡献。
需要说明口径：前图是编辑器场景视图（自带上方向光 + 平光），后图是玩家机位、实时探针已生效、**隐藏 HUD**
（避免 UI 文字边缘污染细节指标）。两张不是同一台相机，所以看的是趋势与量级，不是像素级 A/B。

流程侧不受影响：`DemoWalkthrough` **42/42 全绿**（每次改完都重跑）。

出图不用 Game 视图：`SceneCapture` 用临时相机渲染到 RenderTexture 再存 PNG，
编辑模式就能出干净画面（README 顶部那三张就是它出的；菜单 **截图：README 三连图**）。

