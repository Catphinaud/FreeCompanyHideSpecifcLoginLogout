using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace FreeCompanyHideSpecifcLoginLogout.Windows;

public sealed class ConfigWindow : Window, IDisposable
{
    private readonly Plugin _plugin;
    private string _newMemberName = string.Empty;
    private string _statusLine = string.Empty;
    private bool _autoScrollLog = true;

    public ConfigWindow(Plugin plugin)
        : base("FC Hide Login/Logout###fcll_config")
    {
        this._plugin = plugin;
        this.SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(520f, 380f),
            MaximumSize = new Vector2(2000f, 2000f),
        };
    }

    public void Dispose()
    {
    }

    public override void Draw()
    {
        ImGui.TextWrapped("Hide Free Company login/logout chat lines for specific members.");
        ImGui.Separator();

        if (ImGui.BeginTabBar("##fcll_tab_bar"))
        {
            DrawConfigTab();
            DrawStatsTab();
            DrawLogTab();
            ImGui.EndTabBar();
        }
    }

    private void DrawConfigTab()
    {
        if (!ImGui.BeginTabItem("Config##fcll_tab_config"))
        {
            return;
        }

        DrawAddSection();
        ImGui.Spacing();
        DrawListSection();
        ImGui.EndTabItem();
    }

    private void DrawStatsTab()
    {
        if (!ImGui.BeginTabItem("Stats##fcll_tab_stats"))
        {
            return;
        }

        DrawStatsSection();
        ImGui.EndTabItem();
    }

    private void DrawLogTab()
    {
        if (!ImGui.BeginTabItem("Log##fcll_tab_log"))
        {
            return;
        }

        var logs = this._plugin.GetSessionLogSnapshot();
        ImGui.TextUnformatted($"Log entries: {logs.Count}");
        ImGui.SameLine();
        ImGui.Checkbox("Auto-scroll", ref this._autoScrollLog);
        ImGui.SameLine();
        if (ImGui.SmallButton("Clear Log##fcll_clear_log"))
        {
            this._plugin.ClearSessionLog();
            this._statusLine = "Session log cleared.";
            logs = this._plugin.GetSessionLogSnapshot();
        }

        ImGui.Separator();
        if (ImGui.BeginChild("##fcll_log_child", new Vector2(0f, 0f), true))
        {
            foreach (var line in logs)
            {
                ImGui.TextUnformatted(line);
            }

            if (this._autoScrollLog && ImGui.GetScrollY() >= ImGui.GetScrollMaxY() - 10f)
            {
                ImGui.SetScrollHereY(1f);
            }
        }
        ImGui.EndChild();

        ImGui.EndTabItem();
    }

    private void DrawStatsSection()
    {
        ImGui.TextUnformatted("Session Stats");
        ImGui.TextDisabled($"Seen FC login/logout messages: {this._plugin.FcLoginLogoutSeenCount}");
        ImGui.TextDisabled($"Hidden FC login/logout messages: {this._plugin.FcLoginLogoutHiddenCount}");

        if (ImGui.SmallButton("Reset Session Stats##fcll_reset_stats"))
        {
            this._plugin.ResetSessionStats();
            this._statusLine = "Session stats reset.";
        }
    }

    private void DrawAddSection()
    {
        ImGui.TextUnformatted("Member Name");
        ImGui.SetNextItemWidth(-120f);
        var pressedEnter = ImGui.InputTextWithHint(
            "##fcll_member_input",
            "First Last",
            ref this._newMemberName,
            64,
            ImGuiInputTextFlags.EnterReturnsTrue);
        ImGui.SameLine();

        if (ImGui.Button("Add##fcll_member_add") || pressedEnter)
        {
            var added = this._plugin.AddHiddenMemberName(this._newMemberName);
            if (added)
            {
                this._statusLine = "Added member to hidden list.";
                this._newMemberName = string.Empty;
            }
            else
            {
                this._statusLine = "Name is empty or already in the list.";
            }
        }

        if (!string.IsNullOrEmpty(this._statusLine))
        {
            ImGui.TextDisabled(this._statusLine);
        }
    }

    private void DrawListSection()
    {
        var hiddenNames = this._plugin.HiddenMemberNames.ToList();
        ImGui.TextUnformatted($"Hidden members: {hiddenNames.Count}");

        if (hiddenNames.Count == 0)
        {
            ImGui.TextDisabled("No names configured.");
            return;
        }

        if (!ImGui.BeginTable("##fcll_hidden_names_table", 2,
                ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.SizingStretchProp))
        {
            return;
        }

        string? toRemove = null;

        ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch);
        ImGui.TableSetupColumn("Action", ImGuiTableColumnFlags.WidthFixed, 88f);
        ImGui.TableHeadersRow();

        for (var i = 0; i < hiddenNames.Count; i++)
        {
            var name = hiddenNames[i];

            ImGui.TableNextRow();
            ImGui.TableSetColumnIndex(0);
            ImGui.TextUnformatted(name);

            ImGui.TableSetColumnIndex(1);
            if (ImGui.SmallButton($"Remove##fcll_remove_{i}"))
            {
                toRemove = name;
            }
        }

        ImGui.EndTable();

        if (toRemove != null && this._plugin.RemoveHiddenMemberName(toRemove))
        {
            this._statusLine = $"Removed '{toRemove}'.";
        }
    }
}
