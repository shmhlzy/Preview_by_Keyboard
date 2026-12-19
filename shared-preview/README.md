# 键盘版的预览源码

预览实现同步自 [UnifiedPeek 0.5.5](https://github.com/shmhlzy/UnifiedPeek/tree/v0.5.5/src)，对应提交为 `6726a34da4f3e27eb3a670de651ae9837039de37`。源码已包含在当前目录，构建时无需另行下载预览引擎。

与 [TrackpadForceClick 2.6.5](https://github.com/shmhlzy/MagicTrackPad_ForceClick_on_Windows/tree/v2.6.5) 共用渲染和 Peek 回退规则。[键盘版差异](../keyboard-preview.patch) 以该版同名的预览源码和测试为基准，已应用。保留了键盘选中行、Everything 定位、快捷键和便携包工具的权限检查。

相关许可见 [MIT LICENSE](../LICENSE)、[第三方授权](../THIRD-PARTY-NOTICES.txt) 和 [CAD 依赖授权](../CAD-DEPENDENCIES.txt)。
