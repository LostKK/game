# 阳台保卫战（Balcony Defense）

植物大战僵尸画风的**第一人称射击**游戏。你站在自家二楼阳台，用手枪、手机、冲锋枪、步枪、霰弹枪、机枪、狙击炮、加特林、喷火器、冰冻枪、榴弹炮、激光枪共 **12 种卡通武器**，击退一波波滑稽僵尸，守住后院！

- 引擎：Unity 2022.3.62f3c1
- 章节：第一章 · 后院风云（5 个关卡，难度循序渐进，武器随关卡解锁）
- 僵尸：普通 / 路障 / 铁桶 / 读报快尸 / 芭蕾 / 巨型胖尸 共 6 种，全部程序化建模 + 程序化骨骼动画（摇摆走路、摇头晃脑、死亡翻滚、帽子飞天）

## 怎么玩

| 操作 | 按键 |
|---|---|
| 瞄准 / 射击 | 鼠标 / 左键 |
| 切换武器 | 数字键 1~9、0、-、= 或滚轮 |
| 换弹 | R |
| 狙击开镜 | 右键 |
| 暂停 | Esc |

- **爆头双倍伤害**；手机自拍闪光有概率把僵尸闪晕（原地转圈）
- 喷火器持续灼烧、冰冻枪减速、榴弹爆炸可掀飞僵尸
- 每波清空后自动补充 50% 备弹；关卡结束按剩余护栏耐久评星（1~3★）

## 打开与运行

1. 用 Unity Hub 将本目录（`BalconyDefense`）添加为项目，用 **2022.3.62f3c1** 打开。
2. 所有资源已由流水线生成完毕（`Assets/Scenes/Chapter1.unity`）。直接点 Play 即可。
3. 如需重新生成全部资源：菜单 **Balcony Defense → Build All Assets**。
4. 打包 macOS 可执行文件：**Balcony Defense → Build macOS Player**，产物在 `Builds/BalconyDefense.app`（本仓库已附一份打好的）。

## 标准化资产流水线（编辑器脚本）

| 步骤 | 文件 | 产出 |
|---|---|---|
| 图层配置 | `Assets/Editor/AssetBuilder.cs` | Zombie / Ground 层，碰撞掩码 |
| 音频合成 | `Assets/Editor/WavSynth.cs` | 24 个程序合成 WAV（枪声/僵尸/爆炸/UI/8-bit BGM） |
| 武器建模 | `Assets/Editor/PrefabFactory.cs` | 12 个武器视模型预制体（含 Muzzle 挂点） |
| 僵尸建模 | `Assets/Editor/PrefabFactory.cs` | 6 种僵尸预制体（身体/爆头双碰撞、四肢摆动轴、道具） |
| 场景搭建 | `Assets/Editor/SceneFactory.cs` | 棋盘草坪、街道、邻屋、二楼阳台、白云大树 |

## 代码结构（运行时）

- `Game/GameManager.cs` — 章节流程、波次生成、计分、解锁
- `Game/PlayerController.cs` — 阳台定点视角（有限转角）、后坐叠加
- `Weapons/WeaponSystem.cs` — 数据驱动的 12 种武器（连发/霰弹/狙击/预热/喷火/冰冻/榴弹/激光）
- `Weapons/WeaponViewModel.cs` — 呼吸摆动、后坐、换弹下沉、枪管旋转
- `Zombies/Zombie.cs` — 行走/攻击动画、灼烧/冰冻/眩晕、滑稽死亡
- `FX/Effects.cs` — 浆液迸溅、曳光、枪口火光、爆炸焦痕（对象池）
- `UI/UIManager.cs` — 菜单/HUD/结算，全部代码生成
- `Audio/AudioManager.cs` — 2D/3D 音效与音乐

## 冒烟测试

自动测试机器人（AutoTester）只在**开发版**中生效：打包时勾选 Development Build，然后运行：

```
BalconyDefense.app/Contents/MacOS/BalconyDefense -batchmode -nographics -bdautotest
```
自动打第 1 关 35 秒，日志输出 `AUTOTEST PASSED` 即核心循环（生成→命中→击杀→计分→波次推进）正常。
正式版（默认打包）中该参数无效，游戏不会出现任何自动开火/自动切枪行为。

## Blender 高精建模流水线

项目内全部模型（13 把武器 / 6 种僵尸 / 11 种环境装饰件）由 Blender 4.2 参数化脚本重新建模，FBX 存放于 `Assets/Models/`。

- 重新生成模型：`/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P tools/blender/bd_models.py -- "$PWD/Assets/Models" all`
- 重建预制体：Unity 批处理 `-executeMethod BalconyDefense.EditorTools.AssetBuilder.BuildAll`（内部自动调用 Blender 归一化构建器，按材质名映射卡通材质、挂碰撞体与脚本组件）
- 模型画廊 QA：`-executeMethod BalconyDefense.EditorTools.ModelGallery.Run`，输出到 `gallery/`

## 第三方资产（CC0）

僵尸角色与部分枪械模型来自 Quaternius《Zombie Apocalypse Kit》（含 67 骨骼与 17 组动画），
CC0 1.0 Universal 公共领域协议，可自由商用。许可证副本见 `Assets/Models/CC0/License.txt`。
https://quaternius.com/packs/zombieapocalypsekit.html
