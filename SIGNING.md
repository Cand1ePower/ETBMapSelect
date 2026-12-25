# Code signing policy

**ETB选图 v1.0.1 未签名。** 目前没有签名机构为本项目背书。请在[发行页](https://github.com/Cand1ePower/ETBMapSelect/releases)核对版本和 SHA-256。校验值相同只说明文件一致。

**ETB Map Select v1.0.1 is unsigned.** No signing provider has approved this project. Compare your file with the SHA-256 checksum on the [release page](https://github.com/Cand1ePower/ETBMapSelect/releases). Matching hashes verify file integrity only.

## Release process

- [Cand1ePower](https://github.com/Cand1ePower) maintains the project, reviews contributions and approves releases. Contributors outside the maintainer team submit changes for review. Signing requires multi-factor authentication on GitHub and on the signing service.
- The [Windows workflow](.github/workflows/windows-release.yml) compiles the public sources on GitHub-hosted runners and runs offline tests. The unsigned build artifact contains only the host tool. It excludes the game, game assets and test executables.
- We intend to use [SignPath.io](https://signpath.io/) for free code signing with a certificate held by [SignPath Foundation](https://signpath.org/), subject to the Foundation's approval. Each signing request requires a separate manual decision. The workflow accepts only its own build from the main branch and checks the publisher, signature, timestamp and version before staging a signed file. Publication is a separate step.
- If a release appears to differ from the published source or checksum, please [report the version and file hash](https://github.com/Cand1ePower/ETBMapSelect/issues). Keep saved games, lobby codes and personal details private.

## Privacy

工具在本机读取游戏版本、识别菜单画面，按房主选择修改游戏进程中的人数上限，并从已安装的游戏文件生成选关组件。存档和旧组件的备份保存在本机。工具不上传画面、存档或游戏数据。点击官网链接时，系统浏览器会访问该网站。移除方法见[使用说明](README.md)。

The Windows tool reads the Steam build number, samples menu pixels locally and changes the lobby limit in the running game at the host's request. It builds a route package from the user's installed game and keeps backups locally. It has no analytics or automatic uploads. It does not send screenshots, saves or game data to a server. A user action can open the project website in the default browser. See the [removal instructions](README.md#english).

The website serves static files. Map selections stay in the browser's URL fragment. Opening a website, downloading a file or following a GitHub link sends normal web requests to the chosen host. GitHub handles requests under its [privacy statement](https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement).
