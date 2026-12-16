# AE3AutoLoader（AEAssist V3 自动加载 + 自动验证）

替换 `D:\D01\03\AEAssistLoader7.5\AEAssistLoader.dll` 的 Dalamud 开发插件壳。
游戏启动 → Dalamud 按现有开发插件配置（`AEAssistV3`，`StartOnBoot=true`）加载本 DLL →
立即加载 `D:\D01\03\AEAssistCNVersion\AEAssist\AEAssist.dll` → 角色登录后，自动用配置里保存的卡密
走 AE3 自己的验证流程连接验证服务器。

不再需要点旧窗口里的「加载」或验证页的「验 证」按钮，也不会出现跳过验证导致的 `未连接` 状态。

## 原理

AEAssist V3 的启动与验证链：

1. Dalamud 加载开发插件 `AEAssistLoader.dll`（清单 `AEAssistLoader.json` 的 `InternalName` 是 `AEAssistV3`）。
2. 旧 loader 在窗口里显示「加载」按钮，点击后才用独立 `AssemblyLoadContext` 加载
   `AEAssist.dll`，反射调用 `AEAssist.Plugin(string folder, AssemblyLoadContext, IDalamudPluginInterface, IPluginLog)`。
3. `AEAssist.Plugin` 构造时初始化 DI，并订阅 `Framework.Update` / `UiBuilder.Draw`。
4. 每帧的两个门：
   - `AEAssist.Verify.jRg90ZtzYcw5aUeluWF.Verified`
   - `AEAssist.Verify.vhmJmdtbVx7JlyV07SJ.ExamCompleted`
   任一为 false 时 `Plugin.ub1yamsR9V` 直接 return；`MainUi` 也会在 `!Verified` 时只画验证页。
5. 原验证流程：输入 `AEAssist-<32 hex>` 卡密 → `WatsonTcp` 连接验证服务器 → 服务器回
   `Level / ExpireTime / FirstLoginTime / InviteRecords` → `UGRgeEquiI` 写 `Verified = true`、
   `Share.VIP`、启动网络服务、`Check()` 处理 3 天后的评测题。
6. 窗口标题栏的 `• 未连接 / 已连接` 由验证网络服务 `IsConnected`（WatsonTcp 连接）决定，
   因此只伪造 `Verified` 而不建立连接会显示 `未连接`。

本 loader 的做法：

- 自动加载 AE3，不运行旧 loader 的更新窗口。
- 订阅 Dalamud `IFramework.Update`，等 `ClientState.IsLoggedIn && ObjectTable.LocalPlayer != null` 后，
  解析 `AEAssist.Verify` 服务，用配置里保存的 `Password`（卡密）调用 AE3 原生验证入口：
  - 3.0.x：验证服务的 `vtVgvUWjP6()`（即验证页「验 证」按钮调用的方法）
  - 找不到该方法时退回直接调用验证网络服务的 `Start()`
- 验证结果完全由真实验证服务器返回：成功后 AE3 自己置 `Verified`、启动网络服务并显示 `已连接`。
- 真实验证通过后，loader 再把 `ExamCompleted` 置 true，跳过 3 天后的评测题，保证直接进主界面。
- 类名在 AE3 的不同发行版里会变（当前安装版是 `jRg90...` / `vhmJ...`），所以 loader 按命名空间与
  成员名（`Verified`/`ActiveKey`/`ExamCompleted`）查找，不写死混淆类名。
- 文件 `pluginConfigs\AEAssistV3.json` 里的原配置（卡密、历史、设置）继续沿用。

## 构建

```powershell
cd E:\dshku\AE3AutoLoader
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

产物在 `dist\AEAssistLoader\`：`AEAssistLoader.dll`、`AEAssistLoader.deps.json`、`AEAssistLoader.json`、`AEAssistLoader.pdb`。
SDK 从 `%APPDATA%\XIVLauncherCN\addon\Hooks\dev` 取 Dalamud 15；也可先设 `DALAMUD_HOME`。

## 安装（先关游戏）

```powershell
cd E:\dshku\AE3AutoLoader
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

脚本把旧文件备份到 `backup\<时间戳>\`，然后覆盖到 `D:\D01\03\AEAssistLoader7.5\`。
现有 Dalamud 开发插件位置和 `StartOnBoot=true` 保持不变，**不需要改 `/xlsettings`**。
开发插件开着自动重载时，覆盖文件后游戏内会自动卸载并重新加载 AE3。

若 AE3 安装目录变了，设环境变量 `AEASSIST3_DIR` 指向包含 `AEAssist.dll` 的目录（需在游戏启动前设置）。

## 验证

启动游戏后看 `%APPDATA%\XIVLauncherCN\dalamud.log`，应出现：

```
[AE3Auto] AEAssist V3 loaded from D:\D01\03\AEAssistCNVersion\AEAssist
[AE3Auto] auto verification armed; waiting for a logged-in character.
[AE3Auto] auto verification requested with the saved key.
[AE3Auto] server verification succeeded; AE3 is verified and connected.
```

然后打开 AE3 窗口（`/aea`）：标题栏显示 `AEAssist v3.0.166 Release  • 已连接`，直接是主界面。
若卡密无效/过期，验证页会显示服务器返回的错误，不会进入主界面。

## 回滚

旧 loader 备份目录：

- `backup\20261216-161348\`：最初的官方 AEAssistLoader7.5
- `backup\20261216-164400\`：上一版“本地注入验证”的 loader

关闭游戏后，把需要的备份文件拷回 `D:\D01\03\AEAssistLoader7.5\` 即可。

```powershell
Copy-Item E:\dshku\AE3AutoLoader\backup\20261216-161348\* 'D:\D01\03\AEAssistLoader7.5\' -Force
```

## 说明

- 本 loader 有意不运行旧的更新检查；这样它不会把本地 `AEAssist.dll` 覆盖回官方版本。
  要更新 AE3：先回滚旧 loader 更新，再重新安装本 loader。
- 自动验证只在插件加载后执行一次；若首次因网络问题失败，可在 AE3 验证页手动点一次「验 证」。
- 评测题（`ExamCompleted`）仍是自动完成；卡密验证本身不再本地伪造。
