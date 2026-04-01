using System;
using System.Collections.Generic;
using Dalamud.Configuration;

namespace FreeCompanyHideSpecifcLoginLogout;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 0;

    public List<string> HiddenMemberNames { get; set; } = [];

    public void Save()
    {
        Plugin.PluginInterface.SavePluginConfig(this);
    }
}
