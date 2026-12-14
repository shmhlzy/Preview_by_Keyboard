# 共用预览源码

这些源码和测试取自 [TrackpadForceClick 2.6.2](https://github.com/shmhlzy/MagicTrackPad_ForceClick_on_Windows/tree/v2.6.2)，上游 Git 提交为 `3133b6841fe8a0d7c67d928954c9e76ad8330999`。对应公开版 Windows x64 便携包的 SHA-256 为 `417D40171C7BE91AE68A200B6826C9FFE82322184DF81116BF3C9E514C4C9F7A`。

此目录已应用 [键盘版适配补丁](../keyboard-preview.patch)。在 Everything 中，快捷键会从当前结果列表读取唯一选中行，并按该行位置摆放预览。其余适配处理键盘选区、保留模式下的失焦行为和便携包自带的 7-Zip。

相关许可见 [MIT LICENSE](../LICENSE)、[第三方授权](../THIRD-PARTY-NOTICES.txt) 和 [CAD 依赖授权](../CAD-DEPENDENCIES.txt)。
