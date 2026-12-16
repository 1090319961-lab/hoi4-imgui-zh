# 独立核对

按上级说明生成副本，再从仓库根目录运行。验证程序不加载或执行游戏。

~~~powershell
python -m pip install -r .\validation\requirements.txt
$copy = Join-Path (Split-Path $game) 'hoi4_ImGui_ZH.exe'
python -B -X utf8 .\validation\verify.py $game $copy
~~~

程序依据输入 SHA-256 选择清单，独立解码嵌入的字体并核对字节差异、节表、重定位、格式符和 UTF-8。退出码 0 表示静态核对通过。若要单独测试字体图集，使用本地的 Dear ImGui v1.89.9 源码、MinGW-w64 和相同的字体。以下示例要求环境变量 IMGUI_DIR 指向源码根目录。

~~~powershell
Push-Location validation
python -B -X utf8 .\catalog.py ..\sample.json ..\steam.json
$i = $env:IMGUI_DIR
g++ -std=c++17 -O2 "-I$i" fontcheck.cpp "$i\imgui.cpp" "$i\imgui_draw.cpp" "$i\imgui_tables.cpp" "$i\imgui_widgets.cpp" -o fontcheck.exe -lgdiplus -lgdi32 -lole32
.\fontcheck.exe "$env:WINDIR\Fonts\simhei.ttf" preview.png steam.txt
Pop-Location
~~~

本次离线基线在两个清单、三种字号下均未检出缺失或空白的译文字形。Steam 版为 650 个不同的非空白字符，样本为 620 个。这里的 ImGui 版本标明离线验证所用的库。实际游戏内置版本未据此推定。

验证游戏时可以逐条输入 smoke-steam.txt 中的命令。重点检查脚本采样启停与保存、AI 视图和科研排序、角色列表滚动。两个设计器共用标题时请分开显示。
