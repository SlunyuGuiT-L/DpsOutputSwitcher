using Dalamud.Configuration;
using System;

namespace DpsOutputSwitcher;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 2;
    public int SelectedEngine { get; set; } = 0;
    public bool ShowDetails { get; set; }
    public float PosX { get; set; } = 40;
    public float PosY { get; set; } = 80;

    public void Save() => Plugin.PluginInterface.SavePluginConfig(this);
}
