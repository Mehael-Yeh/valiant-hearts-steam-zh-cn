《勇敢的心：世界大战》Steam 中文资源补丁（本机自用）

把此 ZIP 解压到任意目录。在解压目录打开 PowerShell，运行：

python .\apply_patch.py 'C:\Program Files (x86)\Steam\steamapps\common\Valiant Hearts' "$env:USERPROFILE\Desktop\Valiant-Hearts-中文资源"

需要 Python 3.11 或更新版本。第二个路径必须是不存在的新目录。
脚本验证两份原始资源的 SHA-256，然后在新目录中重建并验证汉化资源。
脚本不会修改 Steam 游戏目录，也不会启动游戏、联网或写注册表。

要手动使用：先退出游戏，将新目录里的两个文件按对应相对路径覆盖游戏目录。
  Bundle_PC.ipk
  EngineData\Localisation\localisation.loc8
建议先保留原文件；也可用 Steam 的「验证游戏文件的完整性」还原。Steam 更新可能覆盖改动。
若原始文件校验不符，不要强行替换：此补丁只针对本次实测的 Steam 版本。

文本、字体和字形贴图来自用户提供的 3DM 轩辕汉化组 v3.0 补丁。
未携带 3DM 安装器、网址快捷方式、平台 DLL、游戏 EXE 或原版完整资源包。
重建文件已按沙盒输出验证；未在实际游戏中验证菜单、字幕和字体显示。
