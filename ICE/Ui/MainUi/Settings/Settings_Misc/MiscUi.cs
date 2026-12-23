using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using ICE.Utilities.ImGuiTools;
using static ICE.ConfigFiles.Config;

namespace ICE.Ui.MainUi.Settings.Settings_Misc;

public static partial class SettingsUi
{
    private const string AutoUseCategory = "自动使用";
    private const string PostMissionCategory = "任务结束设置";
    private const string RecordCategory = "记录设置";
    private const string PostCommandsCategory = "结束后执行指令";
    private const string FunCategory = "作者彩蛋";
    private const string NotificationCategory = "Notification Master";

    #region Auto Use

    private static readonly SettingEntry AutoUse_RemoveStellar = new()
    {
        Label = "自动移除贡献之星特效",
        Category = AutoUseCategory,
        Keywords = new[] { "Stellar", "Status", "Remove", "Star Contributor", "Glow", "Buff" },
        Draw = () =>
        {
            var removeStellar = C.RemoveStellarStatus;
            if (ImGui.Checkbox("自动移除贡献之星特效", ref removeStellar))
            {
                C.RemoveStellarStatus = removeStellar;
                C.Save();
            }

            ImGui.SameLine();
            ImGuiEx.IconWithTooltip(FontAwesomeIcon.InfoCircle,
                "自动移除贡献之星的发光特效。\n" +
                "重新进入区域后会恢复。");
        }
    };

    private static readonly SettingEntry AutoUse_StartOnMoon = new()
    {
        Label = "进入宇宙探索区域时自动启动",
        Category = AutoUseCategory,
        Keywords = new[] { "Auto", "Start", "Enter", "Moon", "Cosmic Exploration", "Zone" },
        Draw = () =>
        {
            var startOnMoon = C.StartUponEnterMoon;
            if (ImGui.Checkbox("进入宇宙探索区域时自动启动", ref startOnMoon))
            {
                C.StartUponEnterMoon = startOnMoon;
                C.Save();
            }

            ImGui.SameLine();
            ImGuiEx.IconWithTooltip(FontAwesomeIcon.QuestionCircle,
                "首次进入区域时，检查当前职业是否为能工巧匠或大地使者。\n" +
                "若符合条件，将自动启动，效果与手动点击开始相同。\n" +
                "适合自动登录或希望进入区域后立即开始的玩家。\n" +
                "仅在首次进入时触发。");
        }
    };

    #endregion

    #region Post Mission Settings

    private static readonly SettingEntry Post_GoldRemover = new()
    {
        Label = "获得金星后移除任务",
        Category = PostMissionCategory,
        Keywords = new[] { "Remove", "Mission", "Gold", "Completion", "A Rank", "Keep" },
        Draw = () =>
        {
            var removeGold = C.RemoveAfterGold;
            if (ImGui.Checkbox("获得金星后移除任务", ref removeGold))
            {
                C.RemoveAfterGold = removeGold;
                C.Save();
            }

            using (ImRaii.Disabled(!removeGold))
            {
                var keepARanks = C.KeepARanks;
                if (ImGui.Checkbox("保留\"A 类\"及以下任务", ref keepARanks))
                {
                    C.KeepARanks = keepARanks;
                    C.Save();
                }
            }
        }
    };

    #endregion

    #region Record Settings

    private static readonly SettingEntry Record_TimeHistory = new()
    {
        Label = "保留的耗时记录数",
        Category = RecordCategory,
        Keywords = new[] { "Time", "History", "Average", "Records", "Logs", "Limit" },
        Draw = () =>
        {
            var timeHistory = C.TimeHistoryLimit;
            ImGui.SetNextItemWidth(100);
            if (ImGui.InputInt("保留的耗时记录数", ref timeHistory))
            {
                C.TimeHistoryLimit = timeHistory;
                C.Save();
            }

            ImGui.SameLine();
            ImGui.TextDisabled("?");
            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip("小于 0 时保留所有记录。\n" +
                                 "大于 0 时只保留指定条数。");
            }
        }
    };

    #endregion

    #region Post Mission Commands

    private static readonly SettingEntry Post_Commands = new()
    {
        Label = "结束后执行指令",
        Category = PostCommandsCategory,
        Keywords = new[] { "Post", "Mission", "Commands", "Script", "Delay", "SND", "Macro" },
        Draw = DrawPostMissionCommands
    };

    private static void DrawPostMissionCommands()
    {
        ImGui.TextWrapped("在下方输入本轮运行结束后要执行的指令。\n" +
                          "可依次安排插件未内置的操作。\n" +
                          "复杂的操作可写成 SND 脚本，再用此处的指令调用。");

        if (ImGui.Button("添加指令"))
        {
            C.PostMissionCommands.Add(new MissionCommand
            {
                command = "",
                Delay = 0,
            });
            C.Save();
        }

        if (!ImGui.BeginTable("Mission Commands", 3, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.Borders))
            return;

        ImGui.TableSetupColumn("指令");
        ImGui.TableSetupColumn("延迟");
        ImGui.TableSetupColumn("移除");
        ImGui.TableHeadersRow();

        MissionCommand? toRemove = null;
        var entryCounter = 0;

        foreach (var entry in C.PostMissionCommands)
        {
            ImGui.TableNextRow();
            ImGui.TableSetColumnIndex(0);
            ImGui.SetNextItemWidth(200);

            ImGui.PushID($"{entryCounter}_MissionCommand");

            var command = entry.command;
            if (ImGui.InputText("##Command", ref command))
            {
                entry.command = command;
                C.SaveDebounced();
            }

            ImGui.TableNextColumn();
            ImGui.SetNextItemWidth(100);
            var delay = entry.Delay;
            if (ImGui.InputInt("###Delay", ref delay))
            {
                entry.Delay = delay;
                C.SaveDebounced();
            }

            ImGui.TableNextColumn();
            if (ImGuiEx.IconButton(FontAwesomeIcon.Trash, $"remove{entryCounter}"))
                toRemove = entry;

            ImGui.PopID();
            entryCounter++;
        }

        if (toRemove != null)
        {
            C.PostMissionCommands.Remove(toRemove);
            C.Save();
        }

        ImGui.EndTable();
    }

    #endregion

    #region Dev Favorites

    private static readonly SettingEntry Fun_CrazyTaxi = Toggle(
        "自动寻路时显示疯狂出租车方向箭头", FunCategory,
        new[] { "Crazy Taxi", "Arrow", "Navmesh", "Fun" },
        () => C.CrazyTaxiArrow,
        v => C.CrazyTaxiArrow = v);

    private static readonly SettingEntry Fun_Placebo = new()
    {
        Label = "加快采集与制作",
        Category = FunCategory,
        Keywords = new[] { "Gathering", "Crafting", "Speed", "Placebo", "Fun" },
        Draw = () =>
        {
            var placebo = C.PlaceboCheckbox;
            if (ImGui.Checkbox("加快采集与制作", ref placebo))
            {
                C.PlaceboCheckbox = placebo;
                C.Save();
            }

            ImGui.SameLine();
            ImGui_Ice.IconWithTooltip(FontAwesomeIcon.QuestionCircle,
                "这个选项其实没有任何效果。\n" +
                "总会有人不看提示就勾选，所以开个小玩笑。\n" +
                "谢谢你使用我的插件，这对我意义重大 <3", false);
        }
    };

    private static readonly SettingEntry Fun_FakeFisher = new()
    {
        Label = "加快钓鱼",
        Category = FunCategory,
        Keywords = new[] { "Fishing", "Speed", "Clown", "Glamourer", "Fun", "Joke" },
        Draw = () =>
        {
            var fakeFishing = C.FakeIncreaseFisher;
            if (ImGui.Checkbox("加快钓鱼", ref fakeFishing))
            {
                C.FakeIncreaseFisher = fakeFishing;
                C.SaveDebounced();
            }

            ImGui.SameLine();
            ImGui_Ice.IconWithTooltip(FontAwesomeIcon.QuestionCircle,
                "请注意，此项会通过 Glamourer 每隔约一分钟给你换上小丑头饰。\n" +
                "100% 是个玩笑，我可没有加速钓鱼的本事。", false);
        }
    };

    #endregion

    #region Notification Master IPC

    private static readonly SettingEntry Notification_Foreground = new()
    {
        Label = "Notification Master：置于前台",
        Category = NotificationCategory,
        Keywords = new[] { "Notification", "Master", "Notification Master", "Foreground" },
        Draw = () =>
        {
            var v = C.Notification_Foreground;
            if (ImGui.Checkbox("将游戏切到前台", ref v))
            {
                C.Notification_Foreground = v;
                C.Save();
            }
            if (!P.NotificationIPC.Installed)
            {
                ImGui.SameLine();
                ImGui_Ice.IconWithTooltip(FontAwesomeIcon.ExclamationTriangle, "需要安装 Notification Master", false);
            }
        }
    };

    private static readonly SettingEntry Notification_Toast = new()
    {
        Label = "Notification Master：弹出通知",
        Category = NotificationCategory,
        Keywords = new[] { "Notification", "Master", "Notification Master", "Toast", "Notification" },
        Draw = () =>
        {
            var v = C.Notification_Toast;
            if (ImGui.Checkbox("停止时弹出通知", ref v))
            {
                C.Notification_Toast = v;
                C.Save();
            }
            if (!P.NotificationIPC.Installed)
            {
                ImGui.SameLine();
                ImGui_Ice.IconWithTooltip(FontAwesomeIcon.ExclamationTriangle, "需要安装 Notification Master", false);
            }
        }
    };

    private static readonly SettingEntry Notification_Flash = new()
    {
        Label = "Notification Master：图标闪烁",
        Category = NotificationCategory,
        Keywords = new[] { "Notification", "Master", "Notification Master", "Flash", "Notification" },
        Draw = () =>
        {
            var v = C.Notification_FlashTaskbar;
            if (ImGui.Checkbox("闪烁任务栏图标", ref v))
            {
                C.Notification_FlashTaskbar = v;
                C.Save();
            }
            if (!P.NotificationIPC.Installed)
            {
                ImGui.SameLine();
                ImGui_Ice.IconWithTooltip(FontAwesomeIcon.ExclamationTriangle, "需要安装 Notification Master", false);
            }
        }
    };

    #endregion
}
