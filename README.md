# SGT 的 Dalamud 插件仓库

给国服卫月（DalamudCN，API 15）用的第三方插件仓库，`repo.json` 里列出了 SGT 的插件。

## 安装

国服卫月（DalamudCN），在 `/xlsettings` → **Experimental / 自定义插件仓库** 里添加（国内直连用镜像链接）：

```text
https://gh-proxy.com/https://raw.githubusercontent.com/SlunyuGuiT-L/DpsOutputSwitcher/main/repo.json
```

有代理或国外可用原始链接：

```text
https://raw.githubusercontent.com/SlunyuGuiT-L/DpsOutputSwitcher/main/repo.json
```

保存后在 `/xlplugins` 的可用插件里搜索插件名安装。需要 Dalamud API 15（7.5 版本线）。

## 仓库里的插件

| 显示名 | InternalName | 版本 | 说明 |
| --- | --- | --- | --- |
| SGT 战斗引擎切换 | `DpsOutputSwitcher` | 0.1.0.0 | 在 RSR、PromeRotation、AEAssist4、AEAssist3 之间快捷切换 |
| SGT 生产规划 | `SGTProductionBox` | 1.0.0.4 | 多清单生产规划：配方树、材料分类、一键 Artisan 制作 |
| SGT 快速丢弃 | `SGTQuickDiscard` | 1.2.3.0 | 背包网格框选，一键丢掉一片区域 |
| SGT 金币账簿 | `GilLedger` | 0.2.0.0 | 自动记录金币收支并按场景归类 |
| SGT自动喊话 | `DutyAnnounce` | 0.7.2.0 | 进本、通关、T 盾姿、残血自动喊话 |
| SGT 称号搜索 | `TitleSearch` | 0.2.0.0 | 搜索已获得称号并一键佩戴 |
| AEAssist V3 自动加载 | `AEAssistV3` | 7.5.0.0 | 自动加载 AEAssist V3，并用已保存的卡密自动完成验证 |

## SGT 战斗引擎切换（DpsOutputSwitcher）

Dalamud 悬浮窗原型，用于快捷选择 RotationSolver Reborn（RSR）、PromeRotation（PR）、AEAssist4（AEA4）和 AEAssist3（AEA3）。

## 使用方法

- 插件加载后会显示无标题栏悬浮条，拖动可调整位置。
- 鼠标悬停显示引擎列表，右键按 RSR → PR → AEA4 → AEA3 的顺序循环切换。
- 点击“切换”按顺序切换，点击“启用/停用”使用卫月原生命令操作当前插件。
- 输入 `/acrswitch` 可切换悬浮条显示。
- AEA3 若使用官方 Loader，需要在其界面手动验证，再点击“加载 AEAssist”；若安装本仓库的 AEAssist V3 自动加载（`AEAssistV3`），切换到 AEA3 时会自动加载并完成验证。

## 兼容性说明

切换器调用 Dalamud 内置的 `/xldisableplugin` 和 `/xlenableplugin` 命令，按卫月原生的生命周期卸载当前插件并加载目标插件，不依赖各战斗插件自定义启停 IPC。卫月只允许对恰好属于一个插件集合的插件逐个操作，请确保这些插件都处于同一个集合中。切换请求经卫月异步处理，因此状态会在随后更新。AEA3 若使用官方 Loader 仍需手动验证并加载 AEAssist；使用 AEAssist V3 自动加载时由 loader 自动处理。

## AEAssist V3 自动加载（AEAssistV3）

- 这是 `AEAssistLoader7.5` 的替换 loader，安装后由卫月直接加载：自动载入 `D:\D01\03\AEAssistCNVersion\AEAssist\AEAssist.dll`。
- 角色登录后，自动用 `pluginConfigs\AEAssistV3.json` 里保存的卡密连接验证服务器；验证成功后 AE3 主界面显示「已连接」。
- 需要本机已安装 AEAssist V3 本体；目录不是默认路径时，在启动游戏前设置环境变量 `AEASSIST3_DIR`。
- 它与手动安装的 `AEAssistLoader7.5` 使用同一个 InternalName `AEAssistV3`，不要同时安装两份。
- 卡密无效或网络失败时会停在 AE3 验证页并显示服务器错误，可由用户手动重试。
- 源码在 [AE3AutoLoader](AE3AutoLoader/)，发布包：`AEAssistV3-v7.5.0.0.zip`。

## 构建

使用 .NET SDK 和 Dalamud SDK 15。可通过 `DALAMUD_HOME` 指向卫月 `Hooks\dev` 目录，再执行 `dotnet build`。

## 发布新版本

**DpsOutputSwitcher**：

1. 改 `DpsOutputSwitcher.csproj` 里的 `<Version>`（例如 `0.1.1.0`）。
2. 本地打包并生成 `repo.json`：`.\publish.ps1`（自动找 `XIVLauncherCN` / `XIVLauncher` 的 dev 目录，也可用 `-DalamudHome` 指定；`-Owner` / `-Repo` 可覆盖仓库地址，`-Mirror` 传空字符串可去掉镜像前缀）。脚本会保留 `repo.json` 里其它插件的条目，只更新 DpsOutputSwitcher 这一条。
3. 提交并打 tag：`git commit` → `git tag v0.1.1.0` → `git push origin main` → `git push origin v0.1.1.0`。

推送 tag 后，`.github/workflows/release.yml` 会用国服 Dalamud（`ottercorp/dalamud-distrib`）编译、把 zip 上传到对应 GitHub Release，并用 `update-repo.ps1` 自动更新、提交 `repo.json`。`DownloadLink` 默认走 `gh-proxy.com` 镜像；镜像失效时改 `publish.ps1` 的 `-Mirror` 或直接改 `repo.json`。

**其它插件**（源码在各自目录，不在这一个仓库里）：

1. 改对应 `.csproj` 的 `<Version>` 并 `dotnet build -c Release`，产物是 `bin\Release\<InternalName>\latest.zip`。
2. 在本仓库建 Release，tag 用 `<InternalName>-v<版本>`，把 zip 上传为 `<InternalName>-v<版本>.zip`。
3. 把 `repo.json` 里对应条目的 `AssemblyVersion`、`DownloadLink*`、`LastUpdate` 改成新值并提交。
