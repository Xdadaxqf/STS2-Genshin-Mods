# 杀戮尖塔 2 · 雷电影与钟离

两个可独立安装的非官方角色模组。下载请前往 [Releases](https://github.com/Xdadaxqf/STS2-Genshin-Mods/releases/latest)，选择带角色名的 ZIP 安装包。GitHub 自动生成的 Source code 只供开发使用。

| 角色 | 安装包 | 核心玩法 |
| --- | --- | --- |
| 一心净土 · 雷电影 | [RaidenMod 0.5.0](https://github.com/Xdadaxqf/STS2-Genshin-Mods/releases/download/characters-01/RaidenMod-0.5.0.zip) | 积攒愿力拔刀，搭配雷眼追击、反制与寄存 |
| 磐契 · 钟离 | [GeoMod 0.9.7](https://github.com/Xdadaxqf/STS2-Genshin-Mods/releases/download/characters-01/GeoMod-0.9.7.zip) | 岩脊共鸣、玉璋护盾、天星与契约 |

## 安装

1. 退出游戏，备份存档。模组清单要求游戏版本至少为 0.115.0，请先安装并启用 STS2-RitsuLib。
2. 解压所选安装包，把 RaidenMod 或 GeoMod 文件夹放进游戏目录下的 mods 文件夹。升级钟离前请备份自定义的 effects.json。
3. 确认路径形如 mods/RaidenMod/RaidenMod.json 或 mods/GeoMod/GeoMod.json，同级应有 DLL 和 PCK。启动游戏后启用模组并新开一局。

联机请保持所有玩家的模组和版本一致。多人火堆显示效果仍待实机验证。

## 角色预览

![雷电影](Projects/RaidenMod/Poster.png)

![钟离](Projects/GeoMod/Poster.png)

## 开发

使用 Windows、PowerShell 7、Node.js 和 .NET 9 SDK。按本机目录配置项目中的 GameDir 与 RitsuDir。游戏本体和依赖程序集需自行安装。

- [雷电影](Projects/RaidenMod) 在项目目录运行 ./build.ps1，再运行 node check.cjs 校验资源与部分卡牌逻辑。
- [钟离](Projects/GeoMod) 在仓库根目录运行 ./build.ps1。构建需要 FFmpeg 和自行准备的匹配语音源，参见 extract.ps1 和 voices.json。仓库不包含完整语音源。

本项目是玩家创作，与《原神》和《杀戮尖塔 2》官方无关联。相关角色、名称及素材归各自权利人所有。
