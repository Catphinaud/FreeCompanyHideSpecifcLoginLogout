using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.Command;
using Dalamud.Game.Gui;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FreeCompanyHideSpecifcLoginLogout.Windows;

namespace FreeCompanyHideSpecifcLoginLogout;

public sealed class Plugin : IDalamudPlugin
{
    private const string CommandName = "/fcllhide";
    private const int MaxLogEntries = 200;

    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;
    [PluginService] private static IChatGui ChatGui { get; set; } = null!;
    [PluginService] private static ICommandManager CommandManager { get; set; } = null!;

    public Configuration Configuration { get; }

    private readonly WindowSystem _windowSystem = new("FreeCompanyHideSpecifcLoginLogout");
    private readonly ConfigWindow _configWindow;
    private readonly HashSet<string> _blockedMemberNames = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _sessionLog = [];
    private int _fcLoginLogoutSeenCount;
    private int _fcLoginLogoutHiddenCount;

    public IReadOnlyList<string> HiddenMemberNames => this.Configuration.HiddenMemberNames;
    public int FcLoginLogoutSeenCount => this._fcLoginLogoutSeenCount;
    public int FcLoginLogoutHiddenCount => this._fcLoginLogoutHiddenCount;

    public Plugin()
    {
        this.Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        this._configWindow = new ConfigWindow(this);
        this._windowSystem.AddWindow(this._configWindow);
        this.RebuildBlockedMemberNameCache();

        ChatGui.CheckMessageHandled += this.OnChatMessageHandled;
        PluginInterface.UiBuilder.Draw += this._windowSystem.Draw;
        PluginInterface.UiBuilder.OpenConfigUi += this.OpenConfigUi;

        CommandManager.AddHandler(CommandName, new CommandInfo(this.OnCommand)
        {
            HelpMessage = "Open FreeCompanyHideSpecifcLoginLogout configuration.",
        });

        Log.Information($"Loaded {PluginInterface.Manifest.Name}");
    }

    public void Dispose()
    {
        ChatGui.CheckMessageHandled -= this.OnChatMessageHandled;
        PluginInterface.UiBuilder.Draw -= this._windowSystem.Draw;
        PluginInterface.UiBuilder.OpenConfigUi -= this.OpenConfigUi;
        CommandManager.RemoveHandler(CommandName);

        this._windowSystem.RemoveAllWindows();
        this._configWindow.Dispose();

        Log.Information($"Disposed {PluginInterface.Manifest.Name}");
    }

    public bool AddHiddenMemberName(string inputName)
    {
        var displayName = SanitizeDisplayName(inputName);
        if (string.IsNullOrEmpty(displayName))
        {
            return false;
        }

        var normalized = NormalizeCharacterName(displayName);
        if (this._blockedMemberNames.Contains(normalized))
        {
            return false;
        }

        this.Configuration.HiddenMemberNames.Add(displayName);
        this.Configuration.HiddenMemberNames.Sort(StringComparer.OrdinalIgnoreCase);
        this.Configuration.Save();
        this.RebuildBlockedMemberNameCache();
        this.AppendLog($"Added hidden member '{displayName}'.");
        return true;
    }

    public bool RemoveHiddenMemberName(string inputName)
    {
        var normalized = NormalizeCharacterName(inputName);
        if (string.IsNullOrEmpty(normalized))
        {
            return false;
        }

        var index = this.Configuration.HiddenMemberNames.FindIndex(
            existing => NormalizeCharacterName(existing) == normalized);
        if (index < 0)
        {
            return false;
        }

        this.Configuration.HiddenMemberNames.RemoveAt(index);
        this.Configuration.Save();
        this.RebuildBlockedMemberNameCache();
        this.AppendLog($"Removed hidden member '{inputName.Trim()}'.");
        return true;
    }

    public void ResetSessionStats()
    {
        this._fcLoginLogoutSeenCount = 0;
        this._fcLoginLogoutHiddenCount = 0;
    }

    public IReadOnlyList<string> GetSessionLogSnapshot()
    {
        return this._sessionLog.ToList();
    }

    public void ClearSessionLog()
    {
        this._sessionLog.Clear();
    }

    private void OnCommand(string command, string args)
    {
        this.OpenConfigUi();
    }

    private void OpenConfigUi()
    {
        this._configWindow.IsOpen = true;
        this._configWindow.BringToFront();
    }

    private void OnChatMessageHandled(
        XivChatType type,
        int senderId,
        ref SeString sender,
        ref SeString message,
        ref bool isHandled)
    {
        _ = senderId;
        _ = sender;

        if (isHandled)
        {
            return;
        }

        if (!type.IsFreeCompanyLoginLogout())
        {
            return;
        }

        this._fcLoginLogoutSeenCount++;

        if (this._blockedMemberNames.Count == 0)
        {
            return;
        }

        var messageText = message.TextValue;
        if (string.IsNullOrWhiteSpace(messageText))
        {
            return;
        }

        foreach (var configuredName in this.Configuration.HiddenMemberNames)
        {
            if (string.IsNullOrWhiteSpace(configuredName))
            {
                continue;
            }

            if (messageText.Contains(configuredName.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                this._fcLoginLogoutHiddenCount++;
                isHandled = true;
                this.AppendLog($"Hidden login/logout message for '{configuredName.Trim()}'.");
                return;
            }
        }
    }

    private void RebuildBlockedMemberNameCache()
    {
        this._blockedMemberNames.Clear();
        foreach (var name in this.Configuration.HiddenMemberNames)
        {
            var normalized = NormalizeCharacterName(name);
            if (!string.IsNullOrEmpty(normalized))
            {
                this._blockedMemberNames.Add(normalized);
            }
        }
    }

    private static string NormalizeCharacterName(string rawName)
    {
        var sanitized = SanitizeDisplayName(rawName);
        return string.IsNullOrEmpty(sanitized)
            ? string.Empty
            : sanitized.ToLowerInvariant();
    }

    private static string SanitizeDisplayName(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
        {
            return string.Empty;
        }

        return rawName.Trim();
    }

    private void AppendLog(string text)
    {
        var line = $"{DateTime.Now:HH:mm:ss} {text}";
        this._sessionLog.Add(line);
        if (this._sessionLog.Count > MaxLogEntries)
        {
            this._sessionLog.RemoveAt(0);
        }
    }
}
