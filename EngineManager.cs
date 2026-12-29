using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace DpsOutputSwitcher;

public enum EngineKind { Rsr, Pr, Aea4, Aea3 }

public sealed record EngineInfo(EngineKind Kind, string Name, string PluginId);

public sealed class EngineManager
{
    private sealed record PluginOperation(string PluginId, bool Enable);
    private readonly IDalamudPluginInterface pluginInterface;
    private readonly ICommandManager commandManager;
    private readonly Configuration configuration;
    private readonly Queue<PluginOperation> operations = new();
    private PluginOperation? operationInFlight;
    private DateTime operationStartedAt;
    private string? pendingUiPluginId;
    private static readonly EngineInfo[] Engines =
    [
        new(EngineKind.Rsr, "RSR", "RotationSolver"),
        new(EngineKind.Pr, "PR", "PromeRotation"),
        // The online Dalamud-installed AEAssist4 (InternalName "AEAssist4"). The local dev
        // loader (InternalName "AEAssist4.Loader") is intentionally no longer targeted.
        new(EngineKind.Aea4, "AEA4", "AEAssist4"),
        new(EngineKind.Aea3, "AEA3", "AEAssistV3"),
    ];

    public string Message { get; private set; } = "右键悬浮条切换";
    public int SelectedIndex { get; private set; }
    public bool Aea3Ready { get; private set; }

    public EngineManager(IDalamudPluginInterface pluginInterface, ICommandManager commandManager, Configuration configuration)
    {
        this.pluginInterface = pluginInterface;
        this.commandManager = commandManager;
        this.configuration = configuration;
        SelectedIndex = Math.Clamp(configuration.SelectedEngine, 0, Engines.Length - 1);
    }

    public EngineInfo Selected => Engines[SelectedIndex];
    public EngineInfo[] All => Engines;

    public bool IsInstalled(EngineInfo engine) => pluginInterface.InstalledPlugins
        .Any(p => string.Equals(p.InternalName, engine.PluginId, StringComparison.OrdinalIgnoreCase));

    public bool IsLoaded(EngineInfo engine) => pluginInterface.InstalledPlugins
        .Any(p => string.Equals(p.InternalName, engine.PluginId, StringComparison.OrdinalIgnoreCase) && p.IsLoaded);

    public string Status(EngineInfo engine)
    {
        if (!IsInstalled(engine)) return "未安装";
        if (!IsLoaded(engine)) return "已禁用";
        if (engine.Kind == EngineKind.Aea3 && Selected == engine)
            return Aea3Ready ? "已启用 · 验证已确认" : "已启用 · 需验证";
        return "已启用";
    }

    public void SwitchTo(int index)
    {
        if (index < 0 || index >= Engines.Length) return;
        var target = Engines[index];
        if (!IsInstalled(target))
        {
            Message = $"未找到 {target.Name}（{target.PluginId}），请先安装或确认卫月插件名";
            return;
        }

        operations.Clear();
        foreach (var engine in Engines)
        {
            if (engine != target && IsLoaded(engine))
                operations.Enqueue(new PluginOperation(engine.PluginId, false));
        }
        if (!IsLoaded(target))
            operations.Enqueue(new PluginOperation(target.PluginId, true));

        SelectedIndex = index;
        if (target.Kind == EngineKind.Aea3) Aea3Ready = false;
        Message = target.Kind == EngineKind.Aea3
            ? "正在启用 AEA3 Loader。请完成验证，再点击“加载 AEAssist”。"
            : $"正在通过卫月插件管理命令切换到 {target.Name}";
        ConfigurationSave();
        pendingUiPluginId = target.PluginId;
        StartNextOperation();
    }

    public void Cycle()
    {
        for (var offset = 1; offset <= Engines.Length; offset++)
        {
            var next = (SelectedIndex + offset) % Engines.Length;
            if (!IsInstalled(Engines[next])) continue;
            SwitchTo(next);
            return;
        }
        Message = "未检测到已安装的战斗插件";
    }

    private void RunNativePluginCommand(string command, string internalName)
    {
        if (!commandManager.ProcessCommand($"/{command} \"{internalName}\""))
            Message = $"卫月未处理插件管理命令：{internalName}";
    }

    private void StartNextOperation()
    {
        if (operationInFlight is not null || operations.Count == 0) return;
        operationInFlight = operations.Dequeue();
        operationStartedAt = DateTime.UtcNow;
        if (!TryRunExactPluginOperation(operationInFlight))
            RunNativePluginCommand(operationInFlight.Enable ? "xlenableplugin" : "xldisableplugin", operationInFlight.PluginId);
    }

    // Dalamud's /xlenableplugin and /xldisableplugin resolve a plugin by InternalName OR display
    // Name and take the first match. The online AEAssist4 and the local dev loader share the
    // display name "AEAssist4", so the chat command can hit the wrong one when both are registered.
    // Toggle the exact installed plugin by its working-plugin GUID through Dalamud's own plugin
    // management handler; fall back to the chat command only if that internal API is unavailable.
    private bool TryRunExactPluginOperation(PluginOperation operation)
    {
        try
        {
            var dalamud = typeof(IDalamudPluginInterface).Assembly;
            var serviceOpen = dalamud.GetType("Dalamud.Service`1");
            var managerType = dalamud.GetType("Dalamud.Plugin.Internal.PluginManager");
            if (serviceOpen is null || managerType is null) return false;

            object? GetService(Type type)
            {
                var get = serviceOpen.MakeGenericType(type).GetMethod("Get", BindingFlags.Public | BindingFlags.Static);
                return get?.Invoke(null, null);
            }

            var manager = GetService(managerType);
            var installed = managerType.GetProperty("InstalledPlugins")?.GetValue(manager) as IEnumerable;
            if (installed is null) return false;

            Guid? workingId = null;
            foreach (var local in installed)
            {
                if (local is null) continue;
                var localType = local.GetType();
                var internalName = localType.GetProperty("InternalName")?.GetValue(local) as string;
                if (!string.Equals(internalName, operation.PluginId, StringComparison.OrdinalIgnoreCase)) continue;
                var idValue = localType.GetProperty("EffectiveWorkingPluginId")?.GetValue(local);
                if (idValue is Guid id && id != Guid.Empty)
                    workingId = id;
                break;
            }
            if (workingId is null) return false;

            var handlerType = dalamud.GetType("Dalamud.Plugin.Internal.Profiles.PluginManagementCommandHandler");
            if (handlerType is null) return false;
            var handler = GetService(handlerType);
            if (handler is null) return false;

            var opType = handlerType.GetNestedType("PluginCommandOperation", BindingFlags.NonPublic);
            var handle = handlerType.GetMethod("HandlePluginOperation", BindingFlags.Instance | BindingFlags.NonPublic);
            if (opType is null || handle is null) return false;
            var opValue = Enum.Parse(opType, operation.Enable ? "Enable" : "Disable");
            handle.Invoke(handler, new[] { (object)workingId.Value, opValue });
            return true;
        }
        catch
        {
            return false;
        }
    }

    public void ToggleSelected()
    {
        operations.Clear();
        if (IsLoaded(Selected))
        {
            pendingUiPluginId = null;
            operations.Enqueue(new PluginOperation(Selected.PluginId, false));
            Message = $"已请求卫月停用 {Selected.Name}";
        }
        else
        {
            pendingUiPluginId = Selected.PluginId;
            operations.Enqueue(new PluginOperation(Selected.PluginId, true));
            Message = Selected.Kind == EngineKind.Aea3
                ? "正在启用 AEA3 Loader。请在 Loader 内完成验证，再加载 AEAssist。"
                : $"已请求卫月启用 {Selected.Name}";
        }
        StartNextOperation();
    }

    public void ConfirmAea3Ready()
    {
        Aea3Ready = true;
        Message = "验证已由你确认。请在 AEA3 Loader 点击“加载 AEAssist”。";
    }

    public void UpdatePendingUi()
    {
        if (operationInFlight is not null)
        {
            var inFlight = operationInFlight;
            var engine = Engines.FirstOrDefault(e => e.PluginId == inFlight.PluginId);
            if (engine is not null && IsLoaded(engine) == inFlight.Enable)
            {
                operationInFlight = null;
                StartNextOperation();
            }
            else if ((DateTime.UtcNow - operationStartedAt).TotalSeconds > 12)
            {
                Message = $"卫月切换 {inFlight.PluginId} 超时，请检查该插件是否只属于一个插件集合";
                operationInFlight = null;
                operations.Clear();
                pendingUiPluginId = null;
            }
            return;
        }

        if (operations.Count > 0)
        {
            StartNextOperation();
            return;
        }
        if (pendingUiPluginId is null) return;
        var target = Engines.FirstOrDefault(e => e.PluginId == pendingUiPluginId);
        if (target is null || !IsLoaded(target)) return;
        pendingUiPluginId = null;
        OpenPluginUi(target);
    }

    private void OpenPluginUi(EngineInfo engine)
    {
        var plugin = pluginInterface.InstalledPlugins.FirstOrDefault(p =>
            string.Equals(p.InternalName, engine.PluginId, StringComparison.OrdinalIgnoreCase));
        if (plugin is null || !plugin.IsLoaded) return;
        try
        {
            if (plugin.HasMainUi) plugin.OpenMainUi();
            else if (plugin.HasConfigUi) plugin.OpenConfigUi();
        }
        catch { }
    }

    private void ConfigurationSave()
    {
        configuration.SelectedEngine = SelectedIndex;
        configuration.Save();
    }
}
