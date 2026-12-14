# 自动战斗引擎切换器

Dalamud 悬浮窗原型，用于快捷选择 RotationSolver Reborn（RSR）、PromeRotation（PR）、AEAssist4（AEA4）和 AEAssist3（AEA3）。

## 安装

国服卫月（DalamudCN），在 `/xlsettings` → **Experimental / 自定义插件仓库** 里添加（国内直连用镜像链接）：

```text
https://gh-proxy.com/https://raw.githubusercontent.com/SlunyuGuiT-L/DpsOutputSwitcher/main/repo.json
```

有代理或国外可用原始链接：

```text
https://raw.githubusercontent.com/SlunyuGuiT-L/DpsOutputSwitcher/main/repo.json
```

保存后在 `/xlplugins` 的可用插件里搜索「自动战斗引擎切换器」安装。需要 Dalamud API 15（7.5 版本线）。

## 使用方法

- 插件加载后会显示无标题栏悬浮条，拖动可调整位置。
- 鼠标悬停显示引擎列表，右键按 RSR → PR → AEA4 → AEA3 的顺序循环切换。
- 点击“切换”按顺序切换，点击“启用/停用”使用卫月原生命令操作当前插件。
- 输入 `/acrswitch` 可切换悬浮条显示。
- AEA3 需要在其 Loader 界面手动验证，再点击“加载 AEAssist”。本插件不会自动提交或绕过验证。

## 兼容性说明

切换器调用 Dalamud 内置的 `/xldisableplugin` 和 `/xlenableplugin` 命令，按卫月原生的生命周期卸载当前插件并加载目标插件，不依赖各战斗插件自定义启停 IPC。卫月只允许对恰好属于一个插件集合的插件逐个操作，请确保这些插件都处于同一个集合中。切换请求经卫月异步处理，因此状态会在随后更新。AEA3 仍需要用户手动完成验证并在 Loader 界面加载 AEAssist。

## 构建

使用 .NET SDK 和 Dalamud SDK 15。可通过 `DALAMUD_HOME` 指向卫月 `Hooks\dev` 目录，再执行 `dotnet build`。

## 发布新版本

1. 改 `DpsOutputSwitcher.csproj` 里的 `<Version>`（例如 `0.1.1.0`）。
2. 本地打包并生成 `repo.json`：`.\publish.ps1`（自动找 `XIVLauncherCN` / `XIVLauncher` 的 dev 目录，也可用 `-DalamudHome` 指定；`-Owner` / `-Repo` 可覆盖仓库地址，`-Mirror` 传空字符串可去掉镜像前缀）。
3. 提交并打 tag：`git commit` → `git tag v0.1.1.0` → `git push origin main` → `git push origin v0.1.1.0`。

推送 tag 后，`.github/workflows/release.yml` 会用国服 Dalamud（`ottercorp/dalamud-distrib`）编译、把 zip 上传到对应 GitHub Release，并用 `update-repo.ps1` 自动更新、提交 `repo.json`。`DownloadLink` 默认走 `gh-proxy.com` 镜像；镜像失效时改 `publish.ps1` 的 `-Mirror` 或直接改 `repo.json`。
