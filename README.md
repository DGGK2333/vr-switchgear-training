# VR 配电柜停送电安全操作实训系统

面试作品集 Demo。**当前状态：可运行，6 步流程全通，自动化自检 26/26 通过。**

Unity **2022.3.62f3c1**（内置渲染管线）· XR Interaction Toolkit **2.6.5** · ProBuilder · 无头显（XR Device Simulator）

工程位置：`C:\Users\Administrator\配电柜`　场景：`Assets/Scenes/SampleScene.unity`

![HUD 与柜体](Screenshots/01_step1_hud.png)
![柜内元件（开门后）](Screenshots/03_interior.png)
![带电操作判死后的结算](Screenshots/02_result_panel.png)

授权与第三方素材说明见 [LICENSE-第三方说明.md](LICENSE-第三方说明.md)。

---

## 一、30 秒跑起来

1. 打开工程 `C:\Users\Administrator\配电柜`，等编译结束
2. 打开 `Assets/Scenes/SampleScene.unity`
3. 菜单 **VR Training → 一键装配 Demo 场景**（幂等，重复点不会产生重复物体）
4. 点 Play

XR Device Simulator 的按键说明面板会出现在画面里：`WASD` 平移、按住右键拖拽转头、`T/G` 左右手切换、鼠标左右键触发手柄扳机/抓取。**以面板显示的为准**。

已装配内容（一键完成，不需要手动拖字段）：

| 项 | 状态 |
|---|---|
| 环境 | 地面 / 背墙 / 侧墙 / 安全线 / 工具架 / 主光 + 补光 / 环境色 |
| 站位 | XR Origin 位于柜前 2.2 m，面朝柜门（柜门朝 +Z，所以朝向转了 180°） |
| HUD | World Space Canvas 挂在 Main Camera 下 0.6 m，SimHei 字体（中文不会变方块） |
| 结算面板 | Canvas 下半区，CanvasGroup 控显隐，`R` 键或射线点按钮重开 |
| 交互 | 铭牌 / 拨杆 / 挂钩插槽 / 3 个验电点 / 检查目标 / 复电按钮 / 门把手 全部挂好并接线 |
| 视觉反馈 | 当前步骤目标高亮（共享材质 + PropertyBlock，不掉批次）；拨杆随分合闸转动；带电绿灯 / 分闸红灯 |
| 复位 | 重新开始时自动关门、收牌、清槽、清速度 |
| 训练系统 | TrainingSession + 6 步骤 + 5 违规 已绑定 |

---

## 二、目录结构

```
Assets/
├── Scenes/SampleScene.unity           # 全部内容都在这一场景里
├── TrainingData/
│   ├── Sample/                        # 6 步骤 + 5 违规 + 1 流程（ScriptableObject）
│   ├── Materials/                     # 白模/环境材质
│   └── Fonts/simhei.ttf               # UI 中文字体（从系统复制进来）
└── Scripts/
    ├── Core/                          # 不依赖 XR 包
    │   ├── TrainingStep.cs            # 步骤（前置条件 + 验电点数）
    │   ├── TrainingProcedure.cs       # 流程（步骤列表 + 评分规则）
    │   ├── ViolationDefinition.cs     # 违规项（扣分 / 是否直接判死）
    │   ├── TrainingActionSpec.cs      # 「交互 → 训练事件」映射（9 种动作）
    │   ├── TrainingSession.cs         # 状态机 + 计时 + 违规记账 + 验电计数 + 结算
    │   ├── TrainingReport.cs          # 结算数据模型
    │   ├── TrainingHUD.cs             # 过程 HUD
    │   ├── ResultPanel.cs             # 结算面板
    │   ├── Highlightable.cs           # 单物体高亮（MaterialPropertyBlock）
    │   ├── StepHighlighter.cs         # 步骤 → 高亮目标 的路由
    │   ├── CabinetVisuals.cs          # 拨杆角度 + 指示灯
    │   └── RestartReset.cs            # 重开时复位物理现场
    ├── XR/                            # 唯一依赖 XR ITK 的一层
    │   ├── XRSelectAction.cs          # 选中/抓取 → 训练事件
    │   ├── XRSocketAction.cs          # 插槽插入/取出 → 训练事件（摘牌自动解锁）
    │   └── DoorController.cs          # 门把手开关门（绕铰链平滑摆动）
    ├── Editor/
    │   ├── DemoSceneBuilder.cs        # 一键装配（上面那个菜单）
    │   ├── CabinetBuilder.cs          # 生成配电柜白模（壳体 + 内部布置）
    │   ├── InteractionPropsBuilder.cs # 补充挂牌/验电点/复电按钮
    │   ├── TrainingSampleGenerator.cs # 生成示例资产
    │   └── TrainingProcedureValidator.cs # 资产校验
    └── Tests/DemoWalkthrough.cs       # 无头显自检：走完 6 步 + 违规分支 + 复位
```

**分层要点**：`Core` 不认识 XR。换交互方案（手势、鼠标、键控）只需替换 `XR/` 三个文件，流程和评分一行不改。

---

## 三、验收结果

### 自动化自检（已跑通 26/26）

`Assets/Scripts/Tests/DemoWalkthrough.cs` 在 Play 模式驱动真实配置走完整流程，结果打到 Console：

```
===== WALKTHROUGH  pass=26 fail=0 =====
  PASS  autoStart 已开始训练
  PASS  起始步骤 = step_01
  PASS  点击铭牌后进入 step_02
  PASS  未断电挂牌不推进步骤
  PASS  未断电挂牌记 1 次违规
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
  PASS  结算分数按扣分计算（100-10=90）
  PASS  结算评级为优秀
  PASS  结算面板已弹出
  PASS  重开后回到 step_01
  PASS  重开后挂牌回到工具架
  PASS  重开后柜门已关闭
  PASS  重开后插槽已清空
  PASS  带电触碰铜排 → 立即结束
  PASS  带电操作记为严重违规
```

跑法：Play 模式下执行

```csharp
new GameObject("Walkthrough").AddComponent<VRTraining.Tests.DemoWalkthrough>();
```

### 手动 6 条（头显/模拟器都要过）

1. HUD 显示「步骤 1/6 · 核对设备编号」，铭牌发蓝光
2. 射线点铭牌 → 跳到步骤 2，高亮移到拨杆
3. 不拉闸就挂锁 → HUD 闪「违规：操作顺序错误（-10）」，步骤不推进
4. 拉下拨杆（绿灯灭、红灯亮）→ 再挂牌 → 步骤推进
5. 三个验电点依次触碰，HUD 显示「验电 1/3」「2/3」，验满才进下一步
6. 走完 6 步 → 结算面板弹出；按 `R` 或点「重新开始」重置

**最出彩的 3 秒**：训练开始后直接点柜内铜排 → 立即「带电操作」判死，结算 0 分「不合格（严重违规）」。

### 射线可达性（已实测）

从相机向 9 个交互目标各打一条 `Physics.Raycast`（默认射线层，排除 `Ignore Raycast`），全部命中目标本体，没有一件被柜门或柜体挡住：

```
Breaker_Lever   raycastLayers=Breaker_Lever   OK
TestPoint_1     raycastLayers=TestPoint_1     OK
InspectionTarget raycastLayers=InspectionTarget OK
NamePlate / TagHook / RecloseButton / Busbar_1 / SafetyTag / Door_Handle  OK
```

---

## 四、接线表（装配器已按此写好，手动改场景时对照）

| 步骤 | 物体 | 组件 | 动作（顺序敏感） |
|---|---|---|---|
| 1 核对编号 | `NamePlate` | XRSimpleInteractable + XRSelectAction | `CompleteStep` @step_01，错步 `v_missing_check` |
| 2 断电 | `Breaker_Lever` | 同上 | ① `TogglePower` ② `CompleteStep` @step_02 ③ `CompleteStep` @step_06（后两条 silent） |
| 带电触摸 | `MainBreaker` `Busbar_1..3` | 同上 | `RaiseViolationIfLive` → `v_power_live`（带电才记，已断电只打日志） |
| 3 挂牌 | `TagHook` | XRSocketInteractor + XRSocketAction | 插入：① `LockOut` ② `CompleteStep` @step_03；取出：`Unlock` |
| 4 验电 | `TestPoint_1..3` | XRSimpleInteractable + XRSelectAction | `VerifyPoint` @step_04（按物体名去重计数，满 3 才推进） |
| 5 检查 | `InspectionTarget` | 同上 | `CompleteStep` @step_05（要求已断电 + 已上锁） |
| 6 复电 | `RecloseButton` | 同上 | ① `Unlock` ② `PowerOn` ③ `CompleteStep` @step_06 |
| 开门 | `Door_Handle` | XRSimpleInteractable + DoorController | 点一下开/关，绕 `DoorPivot` 平滑转 -100° |

`silentMismatch` 的作用：同一物体挂多条分步骤动作时，不匹配的那条静默跳过，否则步骤 2 拉杆会被步骤 6 那条误判违规。

**命名必须完全一致（含大小写）**：`SafetyTag` 是插槽白名单，`requiredObjectName` 与 GameObject 名不符就永远不触发。

---

## 五、系统的三个关键设计

**1. 流程 = 资产，不是代码**
步骤、前置条件、扣分、评级、标准时长全在 `Assets/TrainingData/Sample/*.asset`。换成「减速机检修」只改资产，场景物体和脚本复用。

**2. 交互层只上报事件**
`XRSelectAction` / `XRSocketAction` 把 XR 事件翻译成 `TrainingActionSpec` 列表，`TrainingSession` 是唯一状态源。所有判定集中在 `CompleteCurrentStep()`：

```csharp
if (step.requiresPowerOff && !IsPowerOff) { ReportViolation(...); return; }   // 不推进，只记账
if (step.requiresLockout && !IsLockedOut) { ReportViolation(...); return; }
StepCompleted?.Invoke(step, currentIndex); AdvanceTo(currentIndex + 1);
```

**3. 验电是逐点计数，不是点一次就过**
三相验电是安全要害。`TrainingStep.requiredVerifyPoints = 3`，`TrainingSession.VerifyPoint(pointId)` 按物体名去重、带电时不计数，满 3 点才完成步骤——否则一次点击就能跳过验电，这个 demo 的说服力会当场崩。

评分：`finalScore = clamp(100 - 违规扣分 - 超时扣分, 0, 100)`；即时判死的违规直接 0 分并终止，评级「不合格（严重违规）」。

---

## 六、审查记录（本次修掉的问题）

上手先做了一轮全量审查，下面是查出来并已经修掉的东西。**这些是面试时值得讲的"排查过程"，不是黑历史。**

| 问题 | 严重度 | 处理 |
|---|---|---|
| 柜体是**实心方块**，柜内元件全被包在里面：开门只看到一块灰板，射线也打不进去 | 致命（demo 根本没法交互） | 柜体改成五面板壳（后/左右/上下），内部件改贴安装板，实测 9 个目标射线全部直达 |
| 复电按钮按 **世界坐标当局部坐标**摆位，浮在门外 0.3 m | 高 | 修 `InteractionPropsBuilder`，装配器再加一道落位归一化兜底 |
| 挂牌原本悬在柜子旁边的半空 | 中 | 落到工具架台面上，`movementType=Kinematic`、`throwOnDetach=false`、`attachEaseInTime=0.12` |
| 重新开始只重置状态，现场留着一地残留（门开着、牌子还在插槽里） | 中 | 新增 `RestartReset`：关门、收牌、清速度、清槽 |
| 结算面板挂在自己身上又 `SetActive(false)` 自己，收不到结算事件 | 高 | 改 CanvasGroup 控 alpha，物体常驻 active |
| 一次点击就能跳过三相验电 | 高 | 改逐点计数（见上）+ 专项断言 |
| 交互目标碰撞体即视觉尺寸（验电点仅 3 cm），VR 里打不中 | 中 | 碰撞体放大 1.4–2.2 倍，视觉不动 |
| Canvas 同时挂 `GraphicRaycaster` 与 `TrackedDeviceGraphicRaycaster`，UI 射线跑两遍 | 低 | 删掉前者 |
| 高亮靠 `renderer.materials` 开关键字，每个高亮物掉一次批次 | 低 | 改共享材质 + PropertyBlock，材质关键字在装配期一次性打开 |
| 场景 0 个静态物体，白吃静态批处理 | 低 | 17 个不动件标静态；会动的（门/拨杆/挂牌）不标 |
| `com.coplaydev.unity-mcp` 是 `file:` 外部路径，换机器就报缺包 | 中 | 包已 embed 进 `Packages/`，工程自包含 |
| 缺 `.gitignore`，`Library/Temp` 会被一起提交 | 中 | 已补 |
| `productName=配电柜`、`DefaultCompany`、版本 0.1、全画质 AA=0 | 低 | 改成正式名 / 1.0 / 4x MSAA / 开垂直同步 |
| 字体用中易黑体，商用授权需确认 | 中（作品集会用到） | 写进 `LICENSE-第三方说明.md`，并给了换思源黑体的做法 |

编译 0 error、0 warning；Console 运行期 0 报错。

---

## 七、还能往哪优化（按性价比，尚未做）

**手感/表现**

1. 录音：没有音频。挂牌挂上时的"咔"、拨杆的"啪"、错误提示音，成本低、观感提升最大
2. 验电笔做成可抓物体（现在验电是空手点测试点，笔只是文字里提了一句）
3. 高亮换成描边/轮廓 shader；现在整件自发光，暗环境下能看，亮环境下偏弱

**结构**

4. `Core` / `XR` / `Editor` / `Tests` 拆 asmdef：现在任何脚本改动都整工程重编译，改了十几次工具链后这点很磨人
5. `Tests/DemoWalkthrough` 用 `#if UNITY_EDITOR` 包起来，别进玩家构建（现在只有 8 KB，进不进都不影响）
6. HUD 现在是硬挂在相机上的"头盔贴纸"，可改成 lazy-follow（转头时带阻尼跟随）
7. Legacy `Text` 换 TextMeshPro：需要先生成中文字体图集，工作量比现在这套大，但排版和清晰度会好一截

**评分逻辑**

8. 同一步里连续误触同一物体，每次都会记一条违规（连点 3 次铭牌扣 3 次 -5）。可按"违规 ID + 步骤"做时间窗去重，但要先定清楚教学口径
9. 只记流水不算统计：可以加"同一违规重复次数"汇总，结算里显示"未核对设备 ×3"

**观感**

10. 没有烘焙 GI、没有 AO、没有后处理。标了静态之后已经可以直接 Bake，缺光照贴图这一步
11. 柜体倒角 + 通风百叶 + 铭牌贴图，见 [配电柜建模参考.md](配电柜建模参考.md) 第三节，约 1 小时

---

## 八、这段经历怎么写进简历

> **VR 配电柜停送电安全操作实训系统** | 独立开发 | 2026.11 - 2026.12
> · 基于 **XR Interaction Toolkit** 实现射线拾取、手柄抓取、Socket 装配三类交互，覆盖设备编号核对、断路器分合闸、挂牌上锁、三相逐点验电、设备检查与复电全流程
> · 设计**配置化训练框架**：以 **ScriptableObject** 描述步骤、前置条件、验电点数与评分规则，新增设备或流程**无需修改代码**；核心逻辑与交互层解耦，交互方案可替换
> · 实现 **5 类违规判定**（带电操作 / 未挂牌上锁 / 未验电 / 操作顺序错误 / 未核对设备），支持带电操作**即时判死**与扣分结算，输出用时、违规明细、评级报告
> · 编写**编辑器一键装配工具链**（白模生成 / 交互物件生成 / 场景装配 / 资产校验），把场景搭建从手工拖字段变成可复现的一步操作
> · 在**无头显条件**下用 **XR Device Simulator** 开发，并写**无头自检脚本**驱动真实配置走完 6 步流程（26 项断言全绿）验证状态机、违规分支与现场复位
> · 审查中修掉柜体实心导致射线进不去、按钮按世界坐标误摆、重开残留等 14 项缺陷，逐条做过射线可达性与状态回归验证

⚠️ 别写「真机验证」「72 FPS」——没有头显，写了面试官会让你当场演示。上面这套写法反而能讲：怎么在受限环境里保证质量（自检脚本和审查表就是答案）。

---

## 九、常见问题（都是实际踩到的）

| 现象 | 原因 | 解决 |
|---|---|---|
| HUD 一片空白 / 中文变方块 | Legacy Text 默认字体无 CJK | 装配器会把系统 `simhei.ttf` 复制到 `Assets/TrainingData/Fonts/` 并赋给所有 Text |
| 结算面板不弹 | `ResultPanel` 挂在自己身上、Awake 里 `SetActive(false)` 把自己关掉 | 用 CanvasGroup 控制 alpha，物体始终 active |
| 面板一弹就盖住 HUD | 面板做成全屏拉伸 | 锚到画布下半区，HUD 条留在顶部 |
| 点不到柜内拨杆/验电点 | 柜门 Collider 挡射线；或柜体是实心方块 | 门板件放 `Ignore Raycast` 层；柜体用壳不用实心 |
| 摘牌后状态还停在「已上锁」 | 早期只处理了插入事件 | `XRSocketAction` 增加 `exitActions`，摘牌自动 `Unlock` |
| 重开后部分交互点没反应 | `onlyOnce` 的 fired 标记没复位 | 订阅 `session.Started` 自动复位 |
| 重新训练后分数「100 分但不合格」 | 即时判死只改评级不改分 | 即时判死强制 0 分 |
| Console 报 `找不到 XRBaseInteractable` | 装成 XR ITK 3.x（要 Unity 6） | 锁 2.6.5 |
| 场景里点 Play 黑屏 | 相机朝向反了（柜门朝 +Z） | XR Origin 转 180° |
| 打开工程报缺 `com.coplaydev.unity-mcp` | 曾经的 `file:` 外部包路径失效 | 包已 embed，若仍报错删掉该依赖即可（只影响 MCP 工具，不影响运行） |
| 场景丢了想重来 | —— | 删掉 `DistributionCabinet` 后重新执行一键装配即可全量重建 |
