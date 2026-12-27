using Dalamud.Interface;
using ICE.Utilities.Cosmic_Helper;
using ICE.Utilities.GatheringHelper;
using Lumina.Excel.Sheets;
using static Dalamud.Interface.Utility.Raii.ImRaii;

namespace ICE.Ui.Debug_Tabs.Debug_Tables
{
    internal class Table_GatheringInfo
    {
        private static string MissionSearchText = "";

        public static unsafe void Draw()
        {
            ImGui.SetNextItemWidth(250);
            ImGui.InputText("按名称搜索", ref MissionSearchText, 100);

            ImGuiTableFlags tableFlags = ImGuiTableFlags.RowBg |
                            ImGuiTableFlags.Borders |
                            ImGuiTableFlags.SizingFixedFit |
                            ImGuiTableFlags.Resizable |           // Allow column resizing
                            ImGuiTableFlags.Reorderable |         // Allow column reordering
                            ImGuiTableFlags.Hideable;             // Allow hiding columns via right-click

            if (ImGui.BeginTable("Mission_GatheringInfo", 10, tableFlags))
            {
                ImGui.TableSetupColumn("键");
                ImGui.TableSetupColumn("任务名称");
                for (int i = 1; i < 4; i++)
                {
                    ImGui.TableSetupColumn($"采集物品 [{i}]");
                    ImGui.TableSetupColumn($"数量 [{i}]");
                }
                ImGui.TableSetupColumn("任务半径");
                ImGui.TableSetupColumn("紧急任务位置");
                ImGui.TableHeadersRow();

                foreach (var entry in CosmicHelper.SheetMissionDict.Where(x => x.Value.Jobs.Intersect(CosmicHelper.GatheringJobList).Any()))
                {
                    if (!string.IsNullOrEmpty(MissionSearchText) && !entry.Value.Name.Replace(" ", "").Contains(MissionSearchText.Replace(" ", ""), StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    ImGui.TableNextRow();

                    ImGui.TableSetColumnIndex(0);
                    ImGui.Text($"[{entry.Key}]");

                    ImGui.TableNextColumn();
                    ImGui.Text($"{entry.Value.Name}");

                    foreach (var item in entry.Value.Gathering_Min)
                    {
                        ImGui.TableNextColumn();
                        var itemName = Svc.Data.GetExcelSheet<Item>().GetRow(item.Key).Name;
                        ImGui.Text($"{itemName}");
                        if (ImGui.IsItemHovered())
                        {
                            ImGui.BeginTooltip();
                            ImGui.Text($"ID：{item.Key}");
                            ImGui.EndTooltip();
                        }

                        ImGui.TableNextColumn();
                        ImGui.Text($"{item.Value}");
                    }

                    ImGui.TableSetColumnIndex(8);
                    if (entry.Value.MarkerId != 0)
                    {
                        ImGui.PushFont(UiBuilder.IconFont);
                        ImGui.Text(FontAwesomeIcon.Flag.ToIconString());
                        ImGui.PopFont();
                        if (ImGui.IsItemClicked())
                        {
                            var missionInfo = entry.Value;
                            Utils.SetGatheringRing(missionInfo.TerritoryId, (int)missionInfo.MapPosition.X, (int)missionInfo.MapPosition.Y, missionInfo.Radius, missionInfo.Name);
                        }
                    }

                    ImGui.TableNextColumn();
                    if (GatheringUtil.CriticalSpots.TryGetValue(entry.Value.Critical_MapKey, out var criticalInfo))
                    {
                        ImGuiEx.Icon(FontAwesomeIcon.FlagCheckered);
                        if (ImGui.IsItemHovered())
                        {
                            ImGui.BeginTooltip();
                            ImGui.Text($"世界坐标：{criticalInfo.WorldCords.X:N2}, {criticalInfo.WorldCords.Y:N2}, {criticalInfo.WorldCords.Z:N2}");
                            ImGui.EndTooltip();
                        }
                        if (ImGui.IsItemClicked())
                        {
                            if (Movement.Installed)
                            {
                                if (Movement.IsReady())
                                {
                                    var missionInfo = entry.Value;
                                    IceLogging.DestinationLogs.Log(criticalInfo.WorldCords);
                                    P.TaskManager.Enqueue(() => Movement.Start(criticalInfo.WorldCords));
                                }
                                else
                                {
                                    Utils.VnavBuildInfo();
                                }
                            }
                        }
                    }
                }

                ImGui.EndTable();
            }
        }
    }
}
