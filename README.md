# HOI4 · ImGui 调试界面汉化

给《钢铁雄心 IV》的 Dear ImGui 调试窗口添加简体中文字体，翻译脚本性能分析器、角色列表、AI 策略和其他调试工具的标题、按钮及提示。主游戏的语言设置保持原样。

这个离线工具在本地生成一个独立的、未签名的 Windows x64 游戏副本。原件保留。请仅用于自己的游戏安装，不要分享输出的程序或其中的字体。仓库不含游戏程序、DLL、字体、游戏素材和原始日志。

## 快速开始

需要 Python 3.10 以上、支持的游戏原件，以及本机已有的匹配版 SimHei。补丁生成只使用 Python 标准库。先退出游戏，在解压后的项目根目录打开 PowerShell。按提示粘贴原版 hoi4.exe 的完整路径。

~~~powershell
$game = (Read-Host '原版 hoi4.exe 完整路径').Trim('"')
python -B -X utf8 .\localize.py $game --check
python -B -X utf8 .\localize.py $game
~~~

第一行 Python 命令在内存中构建并显示版本与副本哈希，第二行在原件旁新建 **hoi4_ImGui_ZH.exe**。已有同名文件时程序会停止。默认在 Windows 字体目录寻找 simhei.ttf，也可用 `--font` 指定匹配的字体，`--px` 可选 13、16、18，`--out` 可指定其他新文件名。推荐先用 18 px。

保持 Steam 运行，从游戏目录启动生成的副本，进入可用控制台的单人游戏。先输入 `imgui on`，再用 `imgui show` 列出窗口。建议逐个打开并按需调整宽度。

| 控制台命令 | 可检查的内容 |
| --- | --- |
| `imgui show profiler` | 选择“脚本”，依次点击“开始”和“停止”，检查采样结果 |
| `imgui show characters` | 滚动查看角色、职务与转换状态 |
| `imgui show ai_strategy` | 勾选“启用 AI 视图”，展开“科研”，切换排序依据 |
| `imgui show ai_theatre` | 查看 AI 战区信息 |
| `imgui hide all` | 隐藏所有调试窗口 |
| `imgui off` | 关闭 ImGui 调试层 |

**回退**　退出后从原入口启动原版。需要移除时仅删除生成的副本。Steam 更新原件后请停用旧副本，等待匹配的新清单。不要把副本改名覆盖原件。

## 版本和证据

仅支持下表中的原件 SHA-256。即使显示的游戏版本相同，文件哈希不同也会停止。Steam 版在 Windows 11、DirectX 11、18 px 下实测。样本构建只经过静态与离线测试。

| 构建 | 替换位置 | 去重原文 | 验证范围 |
| --- | ---: | ---: | --- |
| Steam v1.20.2.0.25c1 (1ca0) | 909 | 693 | 静态、字形、实机 |
| 分析样本 | 848 | 643 | 静态、字形 |

~~~text
Steam     7c0be4eabf7dff4b9f0196850587325668f383180ae27a6d50623ce307683ecf
Sample    89a2490b21bba02f95c753b30399f563ade2cfa8af4ac7068cd77a4c0637a2fd
SimHei    9b1959db3b3abeb7efdaec26edf7dfe871a6039de8d614af7248575207be629e
~~~

- 18 px 下预期 Steam 副本 SHA-256 为 `1df8f439cd59f6469bf4d03dd3187117eb5793c914f12ee10a3138b4b1a2b524`。
- [Steam 窗口命令](validation/smoke-steam.txt) 含 27 个显示请求。游戏实测包含性能分析器启停和日志写出、AI 视图切换、科研排序和角色列表滚动。飞机与舰船共用窗口名称，可按[重点命令](validation/focus-steam.txt)单独检查舰船。
- 内部枚举、科技键、国家代码和事件标识保留原样。姓名等动态数据由游戏语言决定。过窄的窗口或表格列会截断文字，可拖宽。未穷尽所有模组、战况和子界面。
- localize.py 依据 steam.json 或 sample.json 选择对应的文字和引用位置。font_codec.py 将本地字体编码为已有字体加载路径支持的格式。新增的 .imzh 节仅包含只读数据。构建时核对原始字节、格式参数及隐藏 ID。
- [独立验证方法](validation/README.md) 可用于复核输入、输出、字体完整性及译文字形。
