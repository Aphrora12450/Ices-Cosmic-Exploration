using ICE.Utilities.Cosmic_Helper;
using ICE.Utilities.Sheets;

namespace ICE.Ui.Debug_Tabs.Debug_Tables
{
    internal class Table_MoonRecipies
    {
        private static string RecipeTableSearchText = "";

        public static unsafe void Draw()
        {
            ImGui.SetNextItemWidth(250);
            ImGui.InputText("按名称搜索", ref RecipeTableSearchText, 100);

            ImGuiTableFlags tableFlags = ImGuiTableFlags.RowBg |
                            ImGuiTableFlags.Borders |
                            ImGuiTableFlags.SizingFixedFit |
                            ImGuiTableFlags.Resizable |           // Allow column resizing
                            ImGuiTableFlags.Reorderable |         // Allow column reordering
                            ImGuiTableFlags.Hideable;             // Allow hiding columns via right-click

            if (ImGui.BeginTable("Mission Info List", 14, tableFlags))
            {
                ImGui.TableSetupColumn("键");
                ImGui.TableSetupColumn("任务名称");
                ImGui.TableSetupColumn("主配方 1");
                ImGui.TableSetupColumn("数量 [1]");
                ImGui.TableSetupColumn("主配方 2");
                ImGui.TableSetupColumn("数量 [2]");
                ImGui.TableSetupColumn("主配方 3");
                ImGui.TableSetupColumn("数量 [3]");
                ImGui.TableSetupColumn("中间素材 [1]");
                ImGui.TableSetupColumn("数量 [1]");
                ImGui.TableSetupColumn("中间素材 [2]");
                ImGui.TableSetupColumn("数量 [2]");
                ImGui.TableSetupColumn("中间素材 [3]");
                ImGui.TableSetupColumn("数量 [3]");

                ImGui.TableHeadersRow();

                foreach (var entry in CosmicHelper.SheetMissionDict)
                {
                    if (entry.Value.Jobs.Any(x => CosmicHelper.CrafterJobList.Contains(x)))
                    {
                        if (!string.IsNullOrEmpty(RecipeTableSearchText) &&
                            !entry.Value.Name.ToLower().Contains(RecipeTableSearchText.ToLower()))
                            continue;

                        ImGui.TableNextRow();
                        ImGui.TableSetColumnIndex(0);
                        ImGui.Text($"{entry.Key}");

                        ImGui.TableNextColumn();
                        var missionName = CosmicHelper.SheetMissionDict.First(x => x.Key == entry.Key).Value.Name;
                        ImGui.Text($"{missionName}");

                        // Column #2
                        foreach (var mainCraft in entry.Value.Crafts_Main)
                        {
                            ImGui.TableNextColumn();
                            ImGui.Text($"{mainCraft.Value.ItemId}");
                            if (ImGui.IsItemHovered())
                            {
                                ImGui.BeginTooltip();
                                ImGui.Text($"配方 ID：{mainCraft.Key}");
                                string itemName = ExcelHelper.ItemSheet.GetRow(mainCraft.Value.ItemId).Name.ToString();
                                ImGui.Text($"物品名称：{itemName}");
                                ImGui.Separator();
                                ImGui.Text($"物品 ID：{mainCraft.Value.ItemId}");
                                ImGui.Text($"所需数量：{mainCraft.Value.RequiredAmount}");
                                ImGui.Text($"配方 ID：{mainCraft.Value.RecipeId}");
                                ImGui.Text($"高难制作：{mainCraft.Value.ExpertCraft}");
                                ImGui.Separator();
                                ImGui.Text($"所需物品");
                                foreach (var item in mainCraft.Value.RequiredItems)
                                {
                                    ImGui.Text($"ID：{item.Key}");
                                    ImGui.Text($"数量：{item.Value}");
                                }

                                ImGui.EndTooltip();
                            }

                            ImGui.TableNextColumn();
                            ImGui.Text($"{mainCraft.Value.RequiredAmount}");
                        }

                        ImGui.TableSetColumnIndex(7);
                        if (entry.Value.Crafts_Pre.Count > 0)
                        {
                            foreach (var preCraft in entry.Value.Crafts_Pre)
                            {
                                ImGui.TableNextColumn();
                                ImGui.Text($"{preCraft.Value.ItemId}");
                                if (ImGui.IsItemHovered())
                                {
                                    ImGui.BeginTooltip();
                                    ImGui.Text($"配方 ID：{preCraft.Key}");
                                    string itemName = ExcelHelper.ItemSheet.GetRow(preCraft.Value.ItemId).Name.ToString();
                                    ImGui.Text($"物品名称：{itemName}");
                                    ImGui.Separator();
                                    ImGui.Text($"物品 ID：{preCraft.Value.ItemId}");
                                    ImGui.Text($"所需数量：{preCraft.Value.RequiredAmount}");
                                    ImGui.Text($"配方 ID：{preCraft.Value.RecipeId}");
                                    ImGui.Text($"高难制作：{preCraft.Value.ExpertCraft}");
                                    ImGui.Separator();
                                    ImGui.Text($"所需物品");
                                    foreach (var item in preCraft.Value.RequiredItems)
                                    {
                                        string itemNameC = ExcelHelper.ItemSheet.GetRow(item.Key).Name.ToString();
                                        ImGui.Text($"{itemNameC}");
                                        ImGui.Text($"ID：{item.Key}");
                                        ImGui.Text($"数量：{item.Value}");
                                    }

                                    ImGui.EndTooltip();
                                }

                                ImGui.TableNextColumn();
                                ImGui.Text($"{preCraft.Value.RequiredAmount}");
                            }
                        }
                    }
                }

                ImGui.EndTable();
            }
        }
    }
}
