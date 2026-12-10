# 键盘文件预览 0.2.1

适用于 Windows x64。完整解压 ZIP 后运行 `KeyboardPeek.exe`，并保留同目录下的 `tools\7-Zip`。程序在任务栏通知区域运行。双击托盘图标可打开设置。

1. 在资源管理器、桌面或标准 Windows「打开／另存为」对话框的文件列表里选中一个文件或文件夹。
2. 按默认快捷键 **Ctrl + Alt + Space**。默认按住显示，松开任意一个必要按键即收起。
3. 选择「按下预览，松开保留」后，再按一次快捷键或点击预览右上角的关闭按钮可以收起。勾选「保留的预览失焦时自动关闭」后，切换窗口或在预览窗外点击也会收起。

在设置中点「编辑快捷键」，按下新的组合，再点「完成」应用。组合键需要包含 Ctrl、Alt 或 Shift 和一个主键。程序会拦截已知的 Windows 和文件窗口组合，也可点「检测冲突」检查当前是否有其他程序通过 Windows 注册了此组合。输入法和应用自己处理的快捷键有各自的绑定。程序在支持预览的前台窗口及预览窗口内注册快捷键，切回时会重新检查占用。

勾选「登录 Windows 后自动启动」并点「保存」后，程序会在当前用户登录时直接进托盘。默认关闭。若移动了便携版的目录，在新位置运行程序并点一次「保存」，即可更新启动路径。

底部的「保存」应用预览模式、失焦和登录启动选项。「恢复默认设置」恢复 `Ctrl+Alt+Space`、松开收起，并关闭失焦和登录启动选项。

内置预览同步至 TrackpadForceClick 2.3.0，支持图片、文本、PDF、Office、Visio、压缩包目录、文件夹与文件属性。新增 RTF、HTML／HTM、MHT／MHTML，以及 Office 97–2003 的 DOC、XLS、PPT、PPS。网页使用本地静态预览。Word 显示带格式的首页，Excel 显示首个可见工作表的前 60 行、12 列，并保留可读取的格式和合并单元格。仅联机的云文件显示同步状态和属性。PowerToys Peek 是可选组件。

设置保存到 EXE 旁的 `KeyboardPeek.settings`。从托盘菜单选择「退出」可结束程序。更新版本时把设置文件复制到新版目录即可继续使用。

## 从源码构建

安装包含 `Windows.winmd` 的 Windows SDK，在仓库根目录运行 `.\build.ps1 -Tests`。构建使用系统自带的 .NET Framework x64 C# 编译器。预览源码随仓库提供，编译生成的程序位于 `release\KeyboardPeek.exe`。

构建便携包时，将 7-Zip 26.06 x64 的 `7z.exe`、`7z.dll`、`License.txt`、`LGPL-2.1.txt` 和对应源码归档 `7z2606-src.7z` 放入 `tools\7-Zip`，再运行 `.\package.ps1 -Tests`。也可通过 `-SevenZipDirectory` 指定该目录。同工作区有 TrackpadForceClick 2.3.0 便携包时，脚本可以直接从中取得这些组件。 [7-Zip 26.06](https://github.com/ip7z/7zip/releases/tag/26.06) · [GNU LGPL 2.1](https://www.gnu.org/licenses/old-licenses/lgpl-2.1.html)

## 许可证

项目采用 [MIT 许可证](LICENSE)。共用的文件预览代码来自 TrackpadForceClick 2.3.0。源码版本和键盘适配记录见 [shared-preview](shared-preview/README.md)，第三方授权见 [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)。
