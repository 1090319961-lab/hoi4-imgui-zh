# 钢铁雄心 IV · ImGui 调试界面汉化

[**下载 Windows 玩家版 v1.0.0（ZIP，12.7 MiB）**](https://github.com/jllkstea/hoi4-imgui-zh/releases/download/v1.0.0/HOI4-ImGui-ZH-v1.0.0-win-x64.zip)　·　[所有版本与校验值](https://github.com/jllkstea/hoi4-imgui-zh/releases)

用简体中文查看脚本性能、AI 策略、角色列表等 Dear ImGui 调试窗口。主游戏语言保持原样。工具离线运行，无需安装 Python、字体或创意工坊模组。

![玩家版工具预览，示例安装路径](player-preview.png)

## 使用条件

| 项目 | 要求 |
| --- | --- |
| 系统 | Windows 10 / 11 x64，.NET Framework 4.8，建议有中文显示支持 |
| 游戏 | 自有 Steam 版 **v1.20.2.1.0f3f** 或 **v1.20.2.0.25c1 (1ca0)**，仅支持下方指定的原件哈希。其他版本会停在检查阶段 |
| 字体 | 随包附带原版霞鹜文楷 Medium。可选本机匹配版 Windows 黑体 `simhei.ttf`，无需额外下载黑体 |
| 空间 | 游戏目录可写，建议至少留出 100 MB |
| 使用范围 | 可打开控制台的单人局。尚未验证联机、所有渲染后端和长期运行 |

## 三步启动

1. 从上方下载 **HOI4-ImGui-ZH-v1.0.0-win-x64.zip**。完整解压到固定文件夹，双击 **HOI4-ImGui-ZH.exe**。GitHub 的 Source code 和 Code → Download ZIP 供开发者使用。
2. 保持 Steam 运行，退出游戏，等待更新和迁移结束。确认自动检测的安装路径。找不到时点「手动选择」，选中原版 `hoi4.exe`。可在 Steam 库中右键游戏，选择「管理 → 浏览本地文件」。
3. 推荐霞鹜文楷 18 px，点「生成汉化版」再点「启动汉化版」。可选「桌面快捷方式」，创建后请保留工具目录。启动前会重新验证原版和副本。

工具在原版旁边生成独立的 `hoi4_ImGui_ZH.exe`。工具和生成的副本均未签名，请核对来源与 SHA-256。请勿关闭安全防护或分发生成的游戏程序。本项目为非官方玩家工具，下载包不含游戏程序、游戏素材、微软字体或玩家存档。

## 在游戏里打开调试窗口

进入可用控制台的单人局，打开控制台，依次输入 `imgui on` 和 `imgui show`。每次按回车确认。再按需打开下表中的窗口。窗口过窄时拖动右下角放大。


| 控制台命令 | 可检查的内容 |
| --- | --- |
| `imgui show profiler` | 选择“脚本”，依次点击“开始”和“停止”，检查采样结果 |
| `imgui show characters` | 滚动查看角色、职务与转换状态 |
| `imgui show ai_strategy` | 勾选“启用 AI 视图”，展开“科研”，切换排序依据 |
| `imgui show ai_theatre` | 查看 AI 战区信息 |
| `imgui hide all` | 隐藏所有调试窗口 |
| `imgui off` | 关闭 ImGui 调试层 |

## 常见问题

- **为什么还是英文？** 从工具启动副本。Steam 原入口继续运行原版。主菜单和动态数据沿用游戏自己的语言。
- **字体不匹配怎么办？** 选用随包字体，将 ZIP 中的 TTF 和工具放在同一目录。黑体选项只读取通过校验的本机字体。
- **已有副本怎么换字体？** 退出游戏，点「移除副本」，调整字号或字体后重新生成。只有可识别的副本可以移除。遇到未知同名文件先核对和备份。
- **Steam 更新或移盘怎么办？** 等 Steam 操作完成后重新打开工具，核对安装目录和版本。若提示旧版副本，请先移除再重新生成。搬家后重建快捷方式。若原件不匹配，请使用原版并等待适配，切勿把旧副本改名覆盖原版。
- **如何恢复？** 从 Steam 原入口启动。需要完全移除时用工具移除副本，再自行删除创建的快捷方式和解压目录。

## 发布包校验与字体

```text
v1.0.0 ZIP    5ecadae33c8816221da09e8adb5a4cb000c0ece2df302add06f47e63a87a4396
工具 EXE      4370842812fef3100611e30ca182e68904d1dad28f8065d56e24880ce66f0104
文楷 Medium   f4b8a34d1f838fe411540cb7c97b1c384ac9738a876c4104500bc42508b2312a
```

随包提供未修改的 [LXGWWenKai-Medium.ttf v1.530](https://github.com/lxgw/LxgwWenKai/releases/tag/v1.530)，版权声明和 SIL Open Font License 1.1 见 [OFL.txt](OFL.txt)，该许可适用于字体。微软黑体由玩家本机提供。

## 开发者构建

图形版仅接受下表中两个 Steam 版本。使用 Windows PowerShell 5.1 或 PowerShell 7，在仓库根目录运行下面的命令。先从上游获取经过校验的同版字体。构建脚本使用 .NET Framework 的 x64 C# 编译器，输出到新的 work 子目录。

```powershell
.\build.ps1 -FontPath .\LXGWWenKai-Medium.ttf -Tests
```

可运行生成的 `PlayerTests.exe` 并传入原版文件完整路径。退出游戏后再测，测试在临时目录创建独立副本，保留本地核验用文件，请勿上传。生成物的完整哈希与 Python 参考实现交叉核对。

### Python 命令行工具

仅源码模式需要 Python 3.10 以上。退出游戏后在项目根目录运行下列命令。可选字体为玩家包内的文楷或指定版本的本机黑体。使用黑体时可省略两条命令中的 `--font` 参数。

```powershell
$game = (Read-Host '原版 hoi4.exe 完整路径').Trim('"')
$font = (Read-Host 'LXGWWenKai-Medium.ttf 完整路径').Trim('"')
python -B -X utf8 .\localize.py $game --font $font --check
if ($LASTEXITCODE -eq 0) { python -B -X utf8 .\localize.py $game --font $font }
```

可用 `--px` 选择 13、16 或 18，默认 18。可用 `--out` 指定新的输出路径，已有文件不会覆盖。


## 版本和证据

仅支持下表中的原件 SHA-256。即使显示的游戏版本相同，文件哈希不同也会停止。v1.20.2.0.25c1 本机黑体 18 px 在 Windows 11、DirectX 11 下完成游戏内抽测。文楷 13 / 16 / 18 px 完成离线 ImGui 字形测试和模拟交互，尚未在游戏内实测。样本构建只经过静态与离线测试。

| 构建 | 替换位置 | 去重原文 | 验证范围 |
| --- | ---: | ---: | --- |
| Steam v1.20.2.1.0f3f · Build 27391996 | 909 | 693 | 静态、离线字形、生成与移除，尚未进游戏复测 |
| Steam v1.20.2.0.25c1 (1ca0) | 909 | 693 | 静态、字形、实机 |
| 分析样本 | 848 | 643 | 静态、字形 |

~~~text
0f3f      d4584fdaf6593ca08696715c8fb773a87bde28727c92b6b7f796c9b01aab16fe
25c1      7c0be4eabf7dff4b9f0196850587325668f383180ae27a6d50623ce307683ecf
Sample    89a2490b21bba02f95c753b30399f563ade2cfa8af4ac7068cd77a4c0637a2fd
SimHei    9b1959db3b3abeb7efdaec26edf7dfe871a6039de8d614af7248575207be629e
~~~

- 新版 0f3f 文楷 18 px 副本 SHA-256 为 `b2336c97004ba5903e26ed9878ff8932e725bf6806c9420c8f6bd23a47d2a7c1`。
- 旧版 25c1 文楷 18 px 的 Steam 副本 SHA-256 为 `427cff250dec631537c8aa8b3e82d3ff016024f0b4f54f4d00cb68abffaf5b2a`。黑体 18 px 的 Steam 副本 SHA-256 为 `1df8f439cd59f6469bf4d03dd3187117eb5793c914f12ee10a3138b4b1a2b524`。
- [Steam 窗口命令](validation/smoke-steam.txt) 含 27 个显示请求。游戏实测包含性能分析器启停和日志写出、AI 视图切换、科研排序和角色列表滚动。飞机与舰船共用窗口名称，可按[重点命令](validation/focus-steam.txt)单独检查舰船。
- 内部枚举、科技键、国家代码和事件标识保留原样。姓名等动态数据由游戏语言决定。过窄的窗口或表格列会截断文字，可拖宽。未穷尽所有模组、战况和子界面。
- localize.py 依据 postern.json、steam.json 或 sample.json 选择对应的文字和引用位置。font_codec.py 将本地字体编码为已有字体加载路径支持的格式。新增的 .imzh 节仅包含只读数据。构建时核对原始字节、格式参数及隐藏 ID。
- [独立验证方法](validation/README.md) 可用于复核输入、输出、字体完整性及译文字形。
