# 键盘文件预览 0.3.0

[下载 Windows x64 便携版](https://github.com/shmhlzy/Preview_by_Keyboard/releases/latest)

适用于 Windows x64。完整解压 ZIP 后运行 `KeyboardPeek.exe`，并保留同目录下的 CAD DLL 和 `tools\7-Zip`。程序在任务栏通知区域运行。双击托盘图标可打开设置。

1. 在资源管理器、桌面、标准 Windows「打开／另存为」对话框或 Everything 结果列表里选中一个文件或文件夹。
2. 按默认快捷键 **Ctrl + Alt + Space**。默认按住显示，松开任意一个必要按键即收起。
3. 选择「按下预览，松开保留」后，再按一次快捷键或点击预览右上角的关闭按钮可以收起。勾选「保留的预览失焦时自动关闭」后，切换窗口或在预览窗外点击也会收起。

在设置中点「编辑快捷键」，按下新的组合，再点「完成」应用。组合键需要包含 Ctrl、Alt 或 Shift 和一个主键。程序会拦截已知的 Windows 和文件窗口组合，也可点「检测冲突」检查当前是否有其他程序通过 Windows 注册了此组合。输入法和应用自己处理的快捷键有各自的绑定。程序在支持预览的前台窗口及预览窗口内注册快捷键，切回时会重新检查占用。

使用 Alt 时还需搭配 Ctrl 或 Shift。已有的单 Alt 绑定会恢复为默认快捷键，预览模式等设置可继续沿用。

勾选「登录 Windows 后自动启动」并点「保存」后，程序会在当前用户登录时直接进托盘。默认关闭。若移动了便携版的目录，在新位置运行程序并点一次「保存」，即可更新启动路径。

底部的「保存」应用预览模式、失焦和登录启动选项。「恢复默认设置」恢复 `Ctrl+Alt+Space`、松开收起，并关闭失焦和登录启动选项。

## 文件预览

内置预览同步至 TrackpadForceClick 2.6.2，支持图片、文本、PDF、Office、Visio、CAD、压缩包目录、文件夹与文件属性。网页使用本地静态预览。PowerToys Peek 是可选组件。

- Word 模板 `.dot`、`.dotx`、`.dotm`，Excel 模板 `.xlt`、`.xltx`、`.xltm` 和 PowerPoint 模板 `.pot`、`.potx`、`.potm` 使用相应文档的详细预览。新版空白 PowerPoint 模板可读取版式或母版。
- Visio 模板 `.vstx`、`.vstm` 可显示图纸并翻页，模具 `.vssx`、`.vssm` 可预览母版形状。旧版 `.vst`、`.vsd`、`.vss` 可显示文件自带的预览图。
- CAD 的 `.dwg`、`.dwt` 先显示可用的内嵌图，再后台重绘高清预览。DWG 和 DXF 会优先使用可重绘的图纸布局或保存视图，并在适用时按主体范围取景。文本和二进制 `.dxf` 直接绘制图元，`.dwf`、`.dwfx` 可翻看包内保存的图纸页。超过 128 MiB 的 DWG／DWT 使用可用的内嵌图或文件属性。

### Everything 搜索结果

在结果列表按快捷键，预览锚定选中行。建议在 Everything 1.4 或 1.5 中显示「名称」和「路径」列。若路径列隐藏，程序会尝试核对状态栏或焦点项的完整路径。Everything 1.3 可启用「状态栏显示选中内容」，让第一栏显示完整文件路径。

焦点在搜索框时，先按方向键或点击文件列表，让列表获得焦点。已选项滚出视口时，能核实路径的项目仍可预览。

### 文件对话框搜索结果

系统文件对话框里的搜索结果也可用快捷键预览。程序优先使用选中行的「文件夹」列核实路径，包括 Windows 显示的本地化文件夹名称。只有文件名时，会在可安全枚举的本地范围内核实唯一匹配，超出核验上限时会提示。仅联机的云文件显示同步状态和属性。

焦点在文件名输入框时，先把焦点移到文件列表。

设置保存到 EXE 旁的 `KeyboardPeek.settings`。从托盘菜单选择「退出」可结束程序。更新版本时把设置文件复制到新版目录即可继续使用。

日常可按普通权限启动。以管理员身份运行时，PowerToys Peek 回退只读取 Program Files 下的安装，压缩包列表由系统 `tar.exe` 读取。

## 从源码构建

安装包含 `Windows.winmd` 的 Windows SDK，在仓库根目录运行 `.\build.ps1 -Tests`。构建使用系统自带的 .NET Framework x64 C# 编译器。首次构建会从 NuGet 恢复固定版本的 CAD 依赖并核对 SHA-256。编译输出为 `release\KeyboardPeek.exe` 和同目录下的 CAD DLL。

构建便携包时，将 7-Zip 26.06 x64 的 `7z.exe`、`7z.dll`、`License.txt`、`LGPL-2.1.txt` 和对应源码归档 `7z2606-src.7z` 放入 `tools\7-Zip`，再运行 `.\package.ps1 -Tests`。也可通过 `-SevenZipDirectory` 指定该目录。同工作区有对应版本的 TrackpadForceClick 2.6.2 便携包时，脚本可以直接从中取得这些组件。 [7-Zip 26.06](https://github.com/ip7z/7zip/releases/tag/26.06) · [GNU LGPL 2.1](https://www.gnu.org/licenses/old-licenses/lgpl-2.1.html)

## 许可证

项目采用 [MIT 许可证](LICENSE)。共用的文件预览代码来自 TrackpadForceClick 2.6.2。源码版本和键盘适配记录见 [shared-preview](shared-preview/README.md)，第三方授权见 [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt) 和 [CAD-DEPENDENCIES.txt](CAD-DEPENDENCIES.txt)。
