# 键盘文件预览 · KeyboardPeek

在 Windows 里选中一个文件，按住 <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>空格</kbd> 就能看内容，松手收起。

比如给邮件加附件时，几份报价单的名字只差一个日期。你可以在「打开」窗口里逐个预览，用方向键换文件，找到要发的那份再点「打开」。

**[下载 0.3.1 便携版（Windows x64）](https://github.com/shmhlzy/Preview_by_Keyboard/releases/download/v0.3.1/KeyboardPeek-0.3.1-Windows-x64-Portable.zip)** · [最新版本](https://github.com/shmhlzy/Preview_by_Keyboard/releases/latest) · [更新日志](https://github.com/shmhlzy/Preview_by_Keyboard/releases)

## 第一次用

1. 把下载的 ZIP **完整解压**到一个固定的文件夹，保留里面的 DLL 和 `tools` 文件夹。
2. 双击 `KeyboardPeek.exe`。默认设置就能用，关掉设置窗口后，程序会留在任务栏右下角的托盘里。
3. 在资源管理器、桌面、Everything 搜索结果或 Windows 的「打开」「另存为」窗口中，选中**一个**文件或文件夹，按住快捷键试试。

双击托盘图标可以再打开设置。想彻底关掉程序，右键点击图标，选「退出」。

## 想松开手慢慢看？

双击托盘图标，选「按下预览，松开保留」，再点「保存」。以后按一次快捷键就能腾出手来翻 PDF。看完再按一次，或点预览窗口右上角的 ×。

如果你想一切换窗口就收起预览，勾选「保留的预览失焦时自动关闭」。如果要对着图纸往表格里填数据，就把这项关掉。改完记得点「保存」。

## 能看到哪些内容？

| 文件 | 预览里能看到什么 |
| --- | --- |
| 图片、文本、网页 | 查看图片、纯文本和 RTF 文档。保存在本地的 HTML、MHT、MHTML 会显示为静态页面。 |
| PDF | 可以逐页查看。 |
| Word、Excel、PowerPoint | Word 看首页，Excel 看第一个可见工作表（最多 60 行、12 列），PowerPoint 看第一张幻灯片。也支持相应的模板文件。 |
| Visio | 查看图纸、模板和模具里的形状。旧版文件会尝试显示自带的预览图。 |
| CAD | DWG、DWT 有缩略图时会先显示，高清图画好后自动替换。DXF 可以直接看图，DWF、DWFx 可以翻看文件里保存的图纸页。 |
| 压缩包、文件夹 | 压缩包可以看目录，文件夹可以看大小以及包含多少个文件和子文件夹。 |

这些格式都能用内置预览查看。PowerToys Peek 是可选的，装好后可以接手部分其他文件的预览。

## 常用设置

- **换快捷键**　点「编辑快捷键」，按下想用的组合，再点「完成」就生效。录错了可以按 Esc 取消。选一个主键，搭配 Ctrl 或 Shift，也可以再加 Alt。
- **检查占用**　点「检测冲突」可以查这组键有没有被其他程序注册。有些应用会自己处理按键，这类冲突可能查不到。
- **开机自启**　勾选「登录 Windows 后自动启动」，点「保存」。下次登录时程序会直接进托盘。默认关闭。
- **恢复默认设置**　点左下角的「恢复默认设置」，快捷键会回到 `Ctrl + Alt + 空格`，预览改回松手收起。失焦关闭和登录自启也会一起关掉。

## 常见问题

**按了没反应？**

先确认只选中了一项。如果光标还在搜索框、文件名框里，或者正在重命名，请先点击文件列表再按快捷键。还没反应的话，双击托盘图标，点「检测冲突」。

**搜到了文件，为什么还提示要显示路径？**

不同文件夹里可能有同名文件。KeyboardPeek 要先确认你选中的是哪一份。

- Everything 1.4 和 1.5 建议同时显示「名称」和「路径」列。隐藏了路径列时，程序会尝试从状态栏或当前焦点项读取完整路径。
- Everything 1.3 可以开启「状态栏显示选中内容」，确认窗口底部显示的是含文件名的完整路径。
- 在 Windows「打开」或「另存为」窗口里搜索时，遇到同名文件，可以切到「详细信息」视图，勾选「文件夹」列。

**手机拍的两亿像素照片能看吗？**

可以。比如 16,320 × 12,240 的照片约有 2 亿像素。只要文件大小也在 100 MB 以内，程序就会尝试按窗口大小解码。

单张图片最多 **2.56 亿像素**，文件最大 **100 MB**（100,000,000 字节）。刚好达到上限也能预览。超出其中一项，窗口会显示「图片过大」，并说明超出的是像素数还是文件大小。

如果 RAW 原片超限，程序会尝试显示相机存进文件里的 JPEG 预览图，成功时会在底部标注「仅显示内嵌图」。内嵌图最多 24 MiB、8,000 万像素。

**为什么有时只能看到缩略图或文件属性？**

- **云文件**　只保存在云端时，预览会显示同步状态和属性。想看内容，先把文件下载到本机。
- **大图纸**　超过 128 MiB 的 DWG 或 DWT 会使用文件自带的缩略图，找不到缩略图时显示文件属性。

**升级时怎么保留设置？**

先从托盘退出旧版。把新版完整解压到新文件夹，再把旧版 EXE 旁边的 `KeyboardPeek.settings` 复制过去。用过登录自启的话，在新位置运行后确认自启选项已勾选，再点一次「保存」来更新启动路径。

从早期版本升级时，如果快捷键只用了 Alt 这一个修饰键（例如 `Alt + Q`），程序会把它换回默认的 `Ctrl + Alt + 空格`，其他预览设置照旧。

<details>
<summary>支持的模板格式和运行权限</summary>

- Word 支持 `.dot`、`.dotx`、`.dotm`，Excel 支持 `.xlt`、`.xltx`、`.xltm`，PowerPoint 支持 `.pot`、`.potx`、`.potm`。新版 PowerPoint 模板里没有幻灯片时，会尝试显示版式或母版。
- Visio 模板 `.vstx`、`.vstm` 可以翻页，模具 `.vssx`、`.vssm` 可以查看母版形状。旧版 `.vst`、`.vsd`、`.vss` 的预览取决于文件自带的预览图。
- 日常使用普通权限即可。如果看到搜索窗口权限提示，可以把搜索工具也改为普通权限运行。以管理员身份启动时，KeyboardPeek 只从 Program Files 查找 PowerToys Peek。需要外部工具读取压缩包目录时，会调用系统的 `tar.exe`。

</details>

<details>
<summary>从源码构建和打包</summary>

在 Windows x64 上安装包含 `Windows.winmd` 的 Windows SDK，然后在仓库根目录打开 PowerShell，运行以下命令。

```powershell
.\build.ps1 -Tests
```

脚本使用系统的 .NET Framework x64 C# 编译器。首次构建会从 NuGet 获取指定版本的 CAD 依赖并核对 SHA-256。编译好的 EXE 和所需的 DLL 都在 `release` 文件夹中。

要生成便携包，把 7-Zip 26.06 x64 的 `7z.exe`、`7z.dll`、`License.txt`、`LGPL-2.1.txt` 和源码归档 `7z2606-src.7z` 放到 `tools\7-Zip`，然后运行以下命令。也可以用 `-SevenZipDirectory` 指定这五个文件所在的目录。[7-Zip 26.06](https://github.com/ip7z/7zip/releases/tag/26.06) · [GNU LGPL 2.1](https://www.gnu.org/licenses/old-licenses/lgpl-2.1.html)

```powershell
.\package.ps1 -Tests
```

</details>

## 源码与许可

KeyboardPeek 采用 MIT 许可证。预览代码来自 TrackpadForceClick 2.6.3，已随本仓库提供。[MIT 许可证](LICENSE) · [预览源码说明](shared-preview/README.md) · [第三方许可](THIRD-PARTY-NOTICES.txt) · [CAD 依赖](CAD-DEPENDENCIES.txt)
