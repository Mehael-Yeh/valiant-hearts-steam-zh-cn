# 《勇敢的心：世界大战》Steam 纯净汉化补丁

这是一个自用的资源补丁项目。它从匹配的 Steam 原文件重建 `Bundle_PC.ipk` 和 `EngineData/Localisation/localisation.loc8`，不运行 3DM 安装程序，不写注册表，不主动联网，也不修改游戏 EXE 或 Steam／Ubisoft DLL。

## 使用方法

1. 下载并解压 [Valiant-Hearts-CHS-clean.zip](Valiant-Hearts-CHS-clean.zip)。需要 Python 3.11 或以上。
2. 在解压目录打开 PowerShell，运行：

   ```powershell
   python .\apply_patch.py 'C:\Program Files (x86)\Steam\steamapps\common\Valiant Hearts' "$env:USERPROFILE\Desktop\Valiant-Hearts-中文资源"
   ```

   第二个路径必须是尚不存在的目录，且不能位于游戏目录内。安装路径不同时，改用你的实际路径。脚本会校验原文件版本并验证重建结果，不会自动覆盖 Steam 里的文件。
3. 退出游戏后，把生成的两个文件按相对路径复制进游戏目录。恢复原版可使用 Steam 的「验证游戏文件的完整性」。

ZIP 的 SHA-256：`4F4440446CCE63005AEA17E03C67E1B5470DB648497379DA168E696FD701EEE6`。

## 构建与验证

`tools/` 只包含比对、构建和重建工具。构建依赖本地原版游戏目录，以及自行采集的 `before.json`、`after.json` 和 `resources/`（保留两项资源的相对路径）。这些原始资源和监控日志不在仓库中。

```powershell
python .\tools\build-pure-patch.py '原版游戏目录' '本地采集目录' '新建补丁.zip'
```

两份输出与断网沙盒中的汉化结果通过了 SHA-256 对比。未在实际游戏中验证菜单、字幕及字体渲染。只支持已验证的同一 Steam 文件版本。

汉化文本、字体和字形贴图来自 3DM 轩辕汉化组 v3.0。本项目不主张这些素材的版权，也不随附原安装器、平台组件或完整游戏资源。请保留本项目私有并仅作个人使用。
