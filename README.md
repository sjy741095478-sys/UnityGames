# 2048 · 俊神

一个完整的 Unity 2D 竖屏手游工程：经典 2048 玩法，风景照片轮换背景，循环 BGM，界面上方带作者 **俊神** 的 logo，可直接打包 Android APK。

---

## 一、用 Unity 打开

1. Unity Hub → **Add / 添加项目** → 选中本文件夹（`2048-SJY`）。
2. 推荐 Unity **2022.3 LTS** 或更高（Unity 6 也可，会提示升级，点确认即可）。
3. 首次打开会自动完成（脚本 `Assets/Scripts/Editor/ProjectSetup.cs`）：
   - 生成场景 `Assets/Scenes/Main.unity` 并加入 Build Settings；
   - 锁定竖屏，设置包名 `com.sjy.game2048`、产品名 `2048`；
   - 校正贴图（Sprite）与音频（Vorbis）的导入设置。
4. 打开 `Main.unity`，点 **Play** 即可试玩。

> 场景没自动生成时，菜单栏点 **2048 → 应用手机打包设置并生成场景**。
> 即使打开的是空场景，`RuntimeInitializeOnLoadMethod` 也会把游戏拉起来，不会白屏。

---

## 二、打包 APK

1. **File → Build Settings** → 平台选 **Android** → **Switch Platform**。
2. 确认 **Scenes In Build** 里有 `Assets/Scenes/Main.unity`。
3. **Player Settings** 建议：Orientation = `Portrait`（已自动设置），Minimum API Level ≥ **API 23**，Scripting Backend 测试用 `Mono`、上架 Google Play 用 **IL2CPP + ARM64**。
4. 点 **Build**。

打 Android 包需要在 Unity Hub 里装 **Android Build Support**（含 SDK / NDK / JDK）。

---

## 三、功能一览

**玩法**：滑动合并、分数与最高分、拼出 2048 后继续、无路可走重开、进度自动存档。

**界面为简体中文**，主字体为 Noto Serif SC（SIL OFL 授权，可商用），分数数字用 Gelasio，方块数字用 Tinos。

**本次新增**
| 功能 | 说明 |
| --- | --- |
| 风景背景随进度切换 | 10 张竖版风景照，按**场上最大方块**切换：开局第一张，出 8 → 第二张、16 → 第三张、32 → 第四张……2048 → 第十张；撤销回退时也跟着切回去 |
| 循环 BGM | `Resources/Audio/bgm.mp3` 无限循环，进游戏淡入，可在设置里开关（与音效独立） |
| 计时 | 记录每局用时，暂停/看设置/弹窗时自动停表，写入存档 |
| 暂停 | 顶栏暂停按钮或 `Esc`，暂停面板可继续或重开 |
| 设置面板 | 音效 / 音乐 / 背景轮换三个开关 + 换一张背景 |
| 多步撤销 | 最多回退 5 步，分数与计时一起回滚 |
| 得分飘字 | 合并时在方块上方浮出 `+N` |
| 棋盘缩放 | 棋盘占屏幕宽度 74%，四周露出风景，其余面板与棋盘对齐 |
| 整体风格 | 暖色木纹棋盘 + 石板浮雕方块 + 金色描边的深色卡片；数字用衬线体，顶部为天空与雾中山谷 |

**操作**

| 操作 | 手机 | 编辑器 |
| --- | --- | --- |
| 移动方块 | 手指滑动（超过阈值立即判定） | 方向键 / WASD，或鼠标拖拽 |
| 撤销 | 无按钮，键盘 `Z` | `Z` |
| 重开 | 点「新游戏」 | `R` |
| 暂停 | 右上角暂停按钮 | `Esc` |
| 设置 | 右上角齿轮按钮 | — |

---

## 四、美术与音频来源

| 资源 | 位置 | 来源与授权 |
| --- | --- | --- |
| 风景背景 ×10 | `Resources/Art/bg_1..10.jpg` | `bg_1` 来自 **Wikimedia Commons** 的 [Lago di Braies South Tyrol 6](https://commons.wikimedia.org/wiki/File:Lago_di_Braies_South_Tyrol_6.jpg)（暖色裁切）；`bg_2` 为工程旧版山云海图；`bg_3..10` 来自 **Lorem Picsum / Unsplash**（山雾、瀑布、海岸、雪山、沙漠、栈桥、草甸、森林），做统一曝光/暗角处理 |
| 首页星空背景 | `Resources/Art/home_bg.jpg` | 由 `Tools/artgen/backgrounds_v2.py` 程序化生成的深空银河图 |
| 背景音乐 | `Resources/Audio/bgm.mp3` | **OpenGameArt**「Contemplation」，**CC0** 公共领域 |
| 中文标题/正文 | `Resources/Fonts/NotoSerifSC-Bold.ttf` | **Noto Serif SC**，SIL Open Font License |
| 数字大标题/分数 | `Resources/Fonts/Gelasio-Bold.ttf` | **Gelasio**，SIL Open Font License |
| 方块数字 | `Resources/Fonts/Tinos-Bold.ttf` | **Tinos**，SIL Open Font License |
| 木纹棋盘 / 石板方块 / 金色卡片 / 圆形按钮 / 徽章 / 阴影 | `Resources/Art/*.png` | 本工程用 `Tools/artgen` 下的 Python 脚本按参考图风格程序化生成（暖木纹 + 浮雕倒角 + 金色描边），全部为原创贴图 |

界面里没有任何运行时绘制的图形——所有视觉元素都是 PNG 贴图或 TTF 字形。贴图按 1080p 手机出图：棋盘 1024px、方块 512px，缩小后边缘仍然干净。

音效（滑动、合并、胜利等）由代码实时合成，不占资源体积。

---

## 五、目录结构

```
Assets/
  Scenes/Main.unity                  游戏场景（唯一入口对象）
  Resources/
    Art/*.png / bg_*.jpg             全部界面贴图与风景背景
    Audio/bgm.mp3                    循环背景音乐
    Fonts/NotoSerifSC-Bold.ttf       中文标题与正文
    Fonts/Gelasio-Bold.ttf           数字大标题与分数
    Fonts/Tinos-Bold.ttf             方块数字
  Scripts/
    Core/     Tile.cs GameBoard.cs              纯规则层，不依赖渲染
    View/     BackgroundView BoardView TileView 背景轮换 / 棋盘 / 方块
              HudView OverlayView SettingsPanel 顶栏信息栏 / 弹窗 / 设置
              LogoBuilder LayoutPlan ArtLibrary
              UiFactory UiTheme SafeAreaFitter
    Game/     GameBootstrap                     入口，搭建整套 UI
              GameController                    串联规则/动画/输入/计时/存档
              AudioManager SaveSystem           音乐音效 / 本地存档
    Controls/ InputBridge SwipeDetector          触摸滑动 + 键盘，兼容新旧输入系统
    Editor/   ArtImporter AudioImporterSettings  导入设置
              ProjectSetup                       手机配置与场景生成
Tools/artgen/                                  UI 贴图与背景生成脚本（可选，Python）
```

**架构**：`Core/GameBoard` 是纯 C#，只算规则并返回「哪些方块从哪走到哪」；`View` 负责演出来。逻辑与表现完全解耦。

---

## 六、想调整的地方

- **棋盘占比**：`View/LayoutPlan.cs` 里的 `canvasWidth * 0.74f`。
- **背景切换节点**：`View/BackgroundView.cs` 的 `LevelToIndex`（默认 8/16/32/64/128/256/512/1024/2048 各换一张）。
- **背景图增删**：往 `Resources/Art` 放 `bg_11.jpg` 就会自动参与轮换（按序号连续加载）。
- **动画速度**：`GameController.MoveDuration`（默认 0.085 秒）。
- **撤销步数**：`GameController.UndoLimit`（默认 5）。
- **输入灵敏度**：`SwipeDetector.SwipeRatio`（屏幕短边的 4.5%）。
- **配色**：文字色在 `View/UiTheme.cs`，贴图配色改 `Resources/Art` 下的图。
- **中文文案**：分别在各 View 的 `Build*` 方法里（HudView / OverlayView / SettingsPanel / LogoBuilder）。
- **logo**：`View/LogoBuilder.cs`，徽章图是 `badge_gold.png`。
