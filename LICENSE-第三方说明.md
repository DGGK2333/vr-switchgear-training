# 授权与第三方说明

本工程是个人作品集 Demo，**不要直接当商业产品交付**。逐项说明如下。

## 自己写的部分

`Assets/Scripts/**` 全部为本项目原创（含编辑器工具与自检脚本）。可以随意阅读、引用、面试讲解。

## 场景里的模型

没有任何外部模型文件。柜体、地面、工具架、挂牌、验电点全部由 `GameObject.CreatePrimitive` 在编辑器脚本里程序化生成，材质是纯色 `Standard` 材质。**无第三方授权问题**（同时也意味着观感就是白模，见 `配电柜建模参考.md`）。

## 字体

`Assets/TrainingData/Fonts/simhei.ttf` 是 Windows 自带的**中易黑体（SimHei）**。

- 随 Windows 装机能用，本机演示没问题
- 但要发布 exe / 上架 / 商用，**中易黑体的商用授权需要单独确认**（中易字库对嵌入式使用有收费条款）
- 换字体最省事的做法：`Assets/TrainingData/Fonts/` 里替换成 **Noto Sans SC** 或 **思源黑体**（SIL OFL，可商用），
  然后在 `DemoSceneBuilder.EnsureFont()` 里改字体路径，或直接把旧 Text 的 font 字段指到新字体资产

## 包

| 包 | 来源 | 授权 |
|---|---|---|
| `Unity.XR.Interaction.Toolkit` 2.6.5 | Unity Registry 官方 | Unity 官方包，随编辑器授权 |
| `Assets/Samples/XR Interaction Toolkit/2.6.5/*`（Starter Assets / XR Device Simulator） | Unity 官方 Sample | 同上 |
| `Assets/TextMesh Pro` | Unity 官方 | 同上 |
| `com.unity.probuilder` | Unity Registry 官方 | 同上 |
| `com.coplaydev.unity-mcp` | 本地 file 包（`unity-mcp-beta`） | 开发期工具，**不进最终构建**，交付时可整包删掉 |

## 声音 / 贴图

目前没有音频和贴图文件。加的时候注意：Sketchfab 要挑 CC0/CC-BY（CC-BY 需署名），国内素材站（3d66 等）授权链不清，作品集里容易被追问。
