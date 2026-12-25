# ETB选图v1.0.1 · ETB Map Select

[MIT License](LICENSE) · [Code signing policy](SIGNING.md) · [Windows build](https://github.com/Cand1ePower/ETBMapSelect/actions/workflows/windows-release.yml)

[官网](https://etbmapselect.candlepower.cool/) · [Windows x64 下载](https://github.com/Cand1ePower/ETBMapSelect/releases/download/v1.0.1/ETBMapSelect-v1.0.1.exe) · [English](#english)

[在线查路线](https://etbmapselect.candlepower.cool/?lang=zh#level=8b)无需下载。点一个层级，网页会标出落点和步行路线。把地址栏里的链接发给队友，他们打开就能看到同一条路线。

《逃离后室》非官方房主工具，适配 Steam 版 **1.6.0 (5424)**。单文件运行，无需安装 Cheat Engine。中文 Windows 显示简体中文，其他显示语言使用英文。

1. 首次使用时先退出游戏，再双击工具。启动弹窗会在 10 秒后自动关闭，也可以点「知道了」立即关闭。工具会留在系统托盘。
2. 打开游戏，点击「玩游戏」。选择 5–16 人，点击「修改并建房」。默认 8 人，故事房沿用游戏里的公开或私人设置。
3. 房主在大厅或关卡中按 `=` 打开路线图。实线框可传送。选中虚线框会高亮黄色落点和后续步行路线。核对按钮上的层级名后再确认。`=` 或 `Esc` 关闭地图。

![选中 LEVEL 8 · II 后高亮 LEVEL 8 和步行路线](site/zh-walk.png)

地图有 49 个节点、32 个传送点。人数设置指房间容量，实际联机人数受游戏和网络影响。跳转可能改变存档进度，建议先用私人测试档。只在队友同意的房间内使用。

### 运行和移除

工具检查本机安装的 Steam 构建号。只有高于 `27108562` 时才提示查看更新。同版、旧版和未知版本都不会弹更新框。修改人数前还会独立校验游戏程序。工具仅在本地识别游戏界面，检查模式选择页并修改游戏进程中的人数设置。点击托盘图标或菜单里的软件名会打开官网。

首次准备选关时，工具使用已安装的游戏文件在本机生成 `CDPW_Routes_P.pak`。仓库和可执行文件均不含游戏资源包。安装前的存档和已识别的旧组件备份在 `%LOCALAPPDATA%\CDPW\ETB\Backups`。如需移除，退出工具和游戏，删除游戏目录下的 `EscapeTheBackrooms\Content\Paks\CDPW_Routes_P.pak` 和工具本身。保留自己的存档。

## English

[Website](https://etbmapselect.candlepower.cool/?lang=en) · [Windows x64 download](https://github.com/Cand1ePower/ETBMapSelect/releases/download/v1.0.1/ETBMapSelect-v1.0.1.exe)

[Browse the map](https://etbmapselect.candlepower.cool/?lang=en#level=8b) without installing anything. Pick a level to see where to warp and what to walk. Share the URL to send your group the same route.

An unofficial host utility for Escape the Backrooms on Steam **1.6.0 (5424)**. One executable, with Simplified Chinese for Chinese Windows display languages and English for other locales.

1. Close the game before the first run. The startup window closes after 10 seconds. Click **OK** to dismiss it sooner. The utility stays in the system tray.
2. Launch the game and click **Play**. Choose a limit of 5–16 players (default 8), then click **Host Story**. The game keeps your public or private setting.
3. As host, press `=` in a lobby or level. Solid borders mark warp points. Choose a dashed level to highlight its yellow starting point and the route to walk. Check the destination before you confirm. Press `=` or `Esc` to close.

![LEVEL 8 is the warp point for LEVEL 8 · II](site/en-walk.png)

There are 49 nodes and 32 warp points. Capacity is a lobby setting. Actual multiplayer sessions depend on the game and network. Travel may change save progress. Try a private test save first and get your group's agreement.

The utility reads the local Steam manifest and offers to check the website only for installed builds above `27108562`. It independently verifies the game executable before changing the player limit. It samples the on-screen mode cards locally and updates the limit in the game process. Click the tray icon or its version entry to open the website.

The utility builds its route package locally from your installed game. No game packages are distributed. Save and recognized legacy file backups are under `%LOCALAPPDATA%\CDPW\ETB\Backups`. To remove it, exit the utility and game, then delete `EscapeTheBackrooms\Content\Paks\CDPW_Routes_P.pak` inside the install folder and the utility itself. Keep your saves.

## 本地构建 · Build

Windows x64 · .NET Framework 4.8 · PowerShell

```powershell
.\build.ps1 -Test
```

输出文件为 `dist\ETBMapSelect-v1.0.1.exe`。离线测试检查语言、菜单、版本边界与路线落点，不访问游戏或存档。

The executable is written to `dist\ETBMapSelect-v1.0.1.exe`. Tests cover languages, menu actions, version boundaries and route targets without touching a game session or save. The static website is in `site/`. Its download directory is populated separately during deployment.

### 发行文件 · Release files

v1.0.1 未签名，Windows SmartScreen 可能提示「无法识别的应用」。可用 `Get-FileHash .\ETBMapSelect-v1.0.1.exe -Algorithm SHA256` 对照[发行页](https://github.com/Cand1ePower/ETBMapSelect/releases/tag/v1.0.1)的 `SHA256SUMS.txt`。哈希一致仅说明文件与发布版本相同。

v1.0.1 is unsigned. Windows SmartScreen may flag it as unrecognized. Compare the SHA-256 hash with `SHA256SUMS.txt` on the [release page](https://github.com/Cand1ePower/ETBMapSelect/releases/tag/v1.0.1). A match verifies file consistency only.

发布者可用 Windows SDK SignTool 签名。指定当前用户证书存储中的受信任代码签名证书指纹和 RFC 3161 时间戳服务地址。签名、时间戳或验证失败会中止构建。
Publishers with a trusted code signing certificate in the current user's personal store can use SignTool and an RFC 3161 timestamp service. The build checks the signature and timestamp before generating checksums.

```powershell
.\build.ps1 -Test -SigningThumbprint $publisherThumbprint -TimestampUrl $timestampUrl
```

### 网页路线图 · Web map

修改工具中的路线或插画后，运行 `./export-map.ps1` 同步网页素材。导出用到 Windows、.NET Framework 和 FFmpeg，不需要启动游戏。网站只供查路线，无法操作游戏或存档。

After changing the selector's routes or illustrations, run `./export-map.ps1` on Windows with .NET Framework and FFmpeg on PATH. The exporter reads the selector's layout, links and destinations offline. The web map never interacts with a game or save. Run `node tests/map.mjs` with Node.js 22.7 or later to check paths and responsive layouts.
