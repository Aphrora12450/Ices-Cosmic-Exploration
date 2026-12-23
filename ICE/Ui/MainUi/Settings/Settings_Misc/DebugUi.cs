using Dalamud.Game.Text;
using Dalamud.Interface.Utility.Raii;
using ECommons.GameHelpers;
using ICE.Utilities.Cosmic_Helper;
using System;
using System.Collections.Generic;
using System.Text;

namespace ICE.Ui.MainUi.Settings.Settings_Misc;

public static partial class SettingsUi
{
    private const string DebugCategory = "调试";

    private static readonly SettingEntry Debug_Forecast = new()
    {
        Label = "天气预报",
        Category = DebugCategory,
        Keywords = new[] { "Weather", "Forecast", "Hub", "Refresh", "Echo", "Chat" },
        Draw = () =>
        {
            if (ImGui.Button("获取当前基地天气预报"))
                PrintHubForecast();

            using (ImRaii.Disabled(!PlayerHelper.IsInCosmicZone()))
            {
                if (ImGui.Button("刷新预报"))
                    WeatherForecastHandler.GetForecast();
            }
        }
    };

    private static readonly SettingEntry Debug_GatherInfo = Toggle(
        "显示采集调试信息", DebugCategory,
        new[] { "Gather", "Debug", "Info" },
        () => C.ShowDebugGatherInfo,
        v => C.ShowDebugGatherInfo = v);

    private static readonly SettingEntry Debug_HighlightMissions = Toggle(
        "高亮可见任务", DebugCategory,
        new[] { "Highlight", "Visible", "Missions", "Table" },
        () => C.HighlightVisibleMissions,
        v => C.HighlightVisibleMissions = v);

    private static readonly SettingEntry Debug_OnlyGrab = Toggle(
        "仅接取任务", DebugCategory,
        new[] { "Only", "Grab", "Mission" },
        () => C.OnlyGrabMission_Debug,
        v => C.OnlyGrabMission_Debug = v);

    private static void PrintHubForecast()
    {
        var territoryId = PlayerHelper.IsInCosmicZone()
            ? Player.Territory.RowId
            : CosmicMoonRegistry.Sinus.TerritoryId;

        List<WeatherForecast> forecast = WeatherForecastHandler.GetTerritoryForecast((ushort)territoryId);
        if (forecast.Count == 0)
            return;

        var hubName = CosmicMoonRegistry.GetDisplayName(territoryId);
        Echo($"{hubName} 天气 - {forecast[0].Name}");

        // i < forecast.Count: keep looping while i is still smaller than Count.
        // Starts at 1 because index 0 was the header line above.
        for (var i = 1; i < forecast.Count; i++)
        {
            var time = WeatherForecastHandler.FormatForecastTime(forecast[i].Time);
            Echo($"{forecast[i].Name} 倒计时 {time}");
        }
    }

    private static void Echo(string message)
    {
        Svc.Chat.Print(new XivChatEntry
        {
            Message = message,
            Type = XivChatType.Echo,
        });
    }
}
