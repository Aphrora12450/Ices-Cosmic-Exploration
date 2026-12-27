using Dalamud.Interface.ImGuiFileDialog;
using Dalamud.Interface.Textures;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.WKS;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using ICE.Utilities.Cosmic_Helper;
using ICE.Utilities.Sheets;
using Lumina.Excel.Sheets;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ICE.Ui.Debug_Tabs.Debug_Tables
{
    internal class Table_MissionInfo
    {
        private static string CraftingTableSearchText = "";
        private static string AttributeSearchText = "";
        private static uint RankSearch = 0;
        private static uint jobSearch = 7;
        private static string exportPath = "";
        private static string statusMessage = "";

        private static readonly Dictionary<uint, string> JobAbbreviations = new()
        {
            [8] = "CRP",   // Carpenter
            [9] = "BSM",   // Blacksmith
            [10] = "ARM",  // Armorer
            [11] = "GSM",  // Goldsmith
            [12] = "LTW",  // Leatherworker
            [13] = "WVR",  // Weaver
            [14] = "ALC",  // Alchemist
            [15] = "CUL",  // Culinarian
            [16] = "MIN",  // Miner
            [17] = "BTN",  // Botanist
            [18] = "FSH",  // Fisher
        };

        private static FileDialogManager fileDialogManager = new FileDialogManager();

        public static unsafe void Draw()
        {
            var itemSheet = ExcelHelper.ItemSheet;
            ImGui.SetNextItemWidth(250);
            ImGui.InputText("按名称搜索", ref CraftingTableSearchText, 100);
            ImGui.SetNextItemWidth(250);
            ImGui.InputText("按属性搜索", ref AttributeSearchText, 100);
            ImGui.SetNextItemWidth(250);
            ImGui.SliderUInt("类别 ID", ref RankSearch, 0, 6);
            ImGui.SetNextItemWidth(250);
            ImGui.SliderUInt("职业选择", ref jobSearch, 7, 18);
            if (ImGui.Button("复制分值"))
            {
                ImGui.SetClipboardText(GenerateMissionScoreDictionaryCode());
            }
            ImGui.SameLine();

            if (ImGui.Button("复制缺失的 CSV 行"))
            {
                var text = MissionScoresGenerator.BuildCsvText(includeHeader: true);
                var count = MissionScoresGenerator.CountMissing();
                if (count > 0)
                {
                    ImGui.SetClipboardText(text);
                    statusMessage = $"已将 MissionScores 缺失的 {count} 条铜星记录复制到剪贴板";
                }
                else
                    statusMessage = "无缺失记录，内嵌 CSV 已覆盖所有有铜星分值的任务。";
            }
            if (ImGui.IsItemHovered())
            {
                ImGui.BeginTooltip();
                ImGui.Text("对 MissionScores.csv 缺失的任务使用数据表中的 BronzeScore。");
                ImGui.Text("粘贴到 Resources/MissionScores.csv 末尾");
                ImGui.EndTooltip();
            }

            ImGui.SameLine();

            if (ImGui.Button("复制奥克塞西亚 CSV"))
            {
                var text = MissionScoresGenerator.BuildCsvText(CosmicMoonRegistry.Auxesia.TerritoryId, includeHeader: false);
                var count = MissionScoresGenerator.CountMissing(CosmicMoonRegistry.Auxesia.TerritoryId);
                if (count > 0)
                {
                    ImGui.SetClipboardText(text);
                    statusMessage = $"已将 {count} 条奥克塞西亚记录复制到剪贴板";
                }
                else
                    statusMessage = "奥克塞西亚的 MissionScores 无缺失记录。";
            }

            ImGui.SameLine();

            if (ImGui.Button("导出钓鱼任务"))
            {
                var fishingMissions = CosmicHelper.SheetMissionDict
                    .Where(kvp => kvp.Value.Attributes.HasFlag(MissionAttributes.Fish)) // Adjust flag name as needed
                    .OrderBy(kvp => kvp.Key) // Optional: sort by mission ID
                    .Select(kvp => $"    [{kvp.Key}] = \"\",")
                    .ToArray();

                if (fishingMissions.Length > 0)
                {
                    var result = string.Join(Environment.NewLine, fishingMissions);

                    // Copy to clipboard
                    ImGui.SetClipboardText(result);

                    // Optional: Show a tooltip or notification
                    // You could also use a popup or status message here
                    ImGui.SetTooltip($"已将 {fishingMissions.Length} 个钓鱼任务复制到剪贴板！");
                }
                else
                {
                    ImGui.SetTooltip("未找到钓鱼任务！");
                }
            }

            ImGui.SameLine();

            if (ImGui.Button("清空已保存的分值"))
            {
                C.ScoreKeeper.Clear();
                C.Save();
            }

            ImGui.SetNextItemWidth(200);
            ImGui.InputText("##ExportPath", ref exportPath, 500);

            ImGui.SameLine();
            if (ImGui.Button("浏览..."))
            {
                fileDialogManager.SaveFileDialog(
                    "选择导出位置",
                    ".csv",
                    "mission_scores.csv",
                    ".csv",
                    (success, path) =>
                    {
                        if (success)
                        {
                            exportPath = path;
                        }
                    }
                );
            }

            ImGui.SameLine();
            if (ImGui.Button("导出缺失的 CSV 行"))
            {
                if (string.IsNullOrWhiteSpace(exportPath))
                    statusMessage = "请先设置导出路径（或使用“复制缺失的 CSV 行”）";
                else if (MissionScoresGenerator.TryExportMissingRows(exportPath, out var msg))
                    statusMessage = msg;
                else
                    statusMessage = msg;
            }

            ImGui.SameLine();
            if (ImGui.Button("导出 CSV"))
            {
                ExportToCsv();
            }

            if (!string.IsNullOrEmpty(statusMessage))
            {
                ImGui.TextColored(
                    statusMessage.Contains("Success") ? new System.Numerics.Vector4(0, 1, 0, 1) : new System.Numerics.Vector4(1, 0, 0, 1),
                    statusMessage
                );
            }

            ImGuiTableFlags tableFlags = ImGuiTableFlags.RowBg |
                            ImGuiTableFlags.Borders |
                            ImGuiTableFlags.SizingFixedFit |
                            ImGuiTableFlags.Resizable |           // Allow column resizing
                            ImGuiTableFlags.Reorderable |         // Allow column reordering
                            ImGuiTableFlags.Hideable;             // Allow hiding columns via right-click

            if (ImGui.BeginTable("Moon Mission Information Table", 35, tableFlags)) // Increased column count by 1
            {
                ImGui.TableSetupColumn("ID");
                ImGui.TableSetupColumn("职业");

                ImGui.TableSetupColumn("任务名称");
                ImGui.TableSetupColumn("职业");
                ImGui.TableSetupColumn("第 2 职业");
                ImGui.TableSetupColumn("类别");
                ImGui.TableSetupColumn("目标 ID");
                ImGui.TableSetupColumn("铜星");
                ImGui.TableSetupColumn("银星");
                ImGui.TableSetupColumn("金星");
                ImGui.TableSetupColumn("属性标记");

                IOrderedEnumerable<KeyValuePair<int, string>> orderedExp = CosmicHelper.ExpDictionary.ToList().OrderBy(exp => exp.Key);
                var agent = AgentMap.Instance();
                var wk = WKSManager.Instance();

                foreach (var exp in orderedExp)
                {
                    ImGui.TableSetupColumn($"{exp.Value}", ImGuiTableColumnFlags.WidthFixed, -1);
                }

                ImGui.TableSetupColumn("测试标记");

                ImGui.TableSetupColumn("技巧点");

                ImGui.TableSetupColumn("主要物品 1");
                ImGui.TableSetupColumn("数量 #1");
                ImGui.TableSetupColumn("主要物品 2");
                ImGui.TableSetupColumn("数量 #2");
                ImGui.TableSetupColumn("主要物品 3");
                ImGui.TableSetupColumn("数量 #3");
                ImGui.TableSetupColumn("中间素材");
                ImGui.TableSetupColumn("中间素材数量");
                ImGui.TableSetupColumn("导出"); // New column for export button
                for (int i = 1; i < 4; i++)
                {
                    ImGui.TableSetupColumn($"采集 [{i}]");
                    ImGui.TableSetupColumn($"数量 [G-{i}]");
                }
                ImGui.TableSetupColumn("完成情况");
                ImGui.TableSetupColumn("启用任务");

                ImGui.TableHeadersRow();

                foreach (var entry in CosmicHelper.SheetMissionDict)
                {
                    // Case-insensitive name search
                    if (!string.IsNullOrEmpty(CraftingTableSearchText) &&
                        !entry.Value.Name.ToLower().Contains(CraftingTableSearchText.ToLower()))
                        continue;

                    // Case-insensitive attribute search
                    string attributedText = entry.Value.Attributes.ToString().ToLower();
                    if (!string.IsNullOrEmpty(AttributeSearchText) &&
                        !attributedText.Contains(AttributeSearchText.ToLower()))
                        continue;

                    if (RankSearch != 0 && entry.Value.Rank != RankSearch)
                        continue;

                    if (jobSearch != 7)
                    {
                        var jobs = entry.Value.Jobs;

                        if (!jobs.Contains(jobSearch))
                            continue;
                    }

                    ImGui.TableNextRow();

                    ImGui.PushID(entry.Key);

                    // Mission ID
                    ImGui.TableSetColumnIndex(0);
                    if (ImGui.Button($"{entry.Key}"))
                    {
                        ImGui.SetClipboardText($"{entry.Key}");
                    }

                    // Job Icons (for quick reference)
                    ImGui.TableNextColumn();

                    Vector2 size = new Vector2(20, 20);

                    int index = 0;
                    foreach (var jobId in entry.Value.Jobs)
                    {
                        ISharedImmediateTexture? icon = CosmicHelper.ClassInfoDict[jobId].JobIcon;
                        ImGui.Image(icon.GetWrapOrEmpty().Handle, size);

                        if (index < entry.Value.Jobs.Count - 1) // Not the only job, adding a sameline for it
                            ImGui.SameLine();

                        index++;
                    }

                    // Mission Name
                    ImGui.TableNextColumn();
                    ImGui.Text(entry.Value.Name);
                    if (ImGui.IsItemClicked())
                    {
                        ImGui.SetClipboardText(RemovePrivateUseChars(entry.Value.Name));
                    }

                    // JobId Attached to it
                    ImGui.TableNextColumn();
                    ImGui.Text($"{entry.Value.Jobs.First()}");

                    // 2nd Job for quest
                    ImGui.TableNextColumn();
                    if (entry.Value.Jobs.Count > 1)
                    {
                        ImGui.Text($"{entry.Value.Jobs.Last()}");
                    }
                    else
                    {
                        ImGui.Text($"0");
                    }

                    // Rank of the mission
                    ImGui.TableNextColumn();
                    string rank = "";
                    if (entry.Value.Rank == 1)
                        rank = "D";
                    else if (entry.Value.Rank == 2)
                        rank = "C";
                    else if (entry.Value.Rank == 3)
                        rank = "B";
                    else if (entry.Value.Rank == 4)
                        rank = "A";
                    else if (entry.Value.Rank == 5)
                        rank = "EX";
                    else if (entry.Value.Rank == 6)
                        rank = "EX+";
                    else
                    {
                        rank = entry.Value.Rank.ToString();
                    }
                    ImGui.Text($"{rank}");

                    ImGui.TableNextColumn();
                    ImGui.Text($"{entry.Value.ToDoId}");

                    ImGui.TableNextColumn();
                    ImGui.Text($"{entry.Value.BronzeScore}");

                    ImGui.TableNextColumn();
                    ImGui.Text($"{entry.Value.SilverScore}");

                    ImGui.TableNextColumn();
                    ImGui.Text($"{entry.Value.GoldScore}");

                    ImGui.TableNextColumn();
                    ImGui.Text($"{entry.Value.Attributes}");

                    foreach (var expType in orderedExp)
                    {
                        var type = expType.Key;
                        ImGui.TableNextColumn();
                        if (entry.Value.RelicXpInfo.TryGetValue(type, out var amount))
                        {
                            ImGui.Text($"{amount}");
                        }
                        else
                        {
                            ImGui.Text($"-");
                        }
                    }

                    ImGui.TableNextColumn();
                    if (entry.Value.MarkerId != 0)
                    {
                        if (ImGui.Button($"标记###Flag-{entry.Key}"))
                        {
                            Utils.SetGatheringRing(entry.Value.TerritoryId, (int)entry.Value.MapPosition.X, (int)entry.Value.MapPosition.Y, entry.Value.Radius);
                        }
                        if (ImGui.IsItemHovered())
                        {
                            ImGui.BeginTooltip();
                            ImGui.Text($"X: {entry.Value.MapPosition.X} | Y: {entry.Value.MapPosition.Y}");
                            ImGui.EndTooltip();
                        }
                        ImGui.SameLine();
                        if (ImGui.Button($"复制标记##Flag-{entry.Key}"))
                        {
                            ImGui.SetClipboardText($"{entry.Value.MapPosition.X}, {entry.Value.MapPosition.Y}");
                        }
                        if (ImGui.IsItemHovered())
                        {
                            ImGui.BeginTooltip();
                            ImGui.Text($"X: {entry.Value.MapPosition.X} | Y: {entry.Value.MapPosition.Y}");
                            ImGui.EndTooltip();
                        }
                    }

                    ImGui.TableNextColumn();
                    uint missionScore = entry.Value.ClassScore;
                    ImGui.SetNextItemWidth(100);
                    if (ImGui.InputUInt($"##MissionScore", ref missionScore))
                    {
                        entry.Value.ClassScore = missionScore;
                    }

                    // 27-29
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

                    ImGui.TableSetColumnIndex(33);
                    var manager = WKSManager.Instance();
                    var isCompleted = manager->IsMissionCompleted(entry.Key);
                    var isGold = manager->IsMissionGolded(entry.Key);
                    Completion(entry.Key);

                    ImGui.TableSetColumnIndex(34);
                    if (CosmicHelper.CurrentLunarMission != 0)
                    {
                        if (ImGui.Button("交纳"))
                        {
                            ReportMission();
                        }
                        ImGui.SameLine();
                        if (ImGui.Button("放弃"))
                        {
                            AbandonMission();
                        }
                    }
                    else
                    {
                        if (ImGui.Button("开始"))
                        {
                            InitiateMission(entry.Key);
                        }
                    }

                    ImGui.PopID();
                }

                ImGui.EndTable();
            }

            // IMPORTANT: Add this at the end of your Draw() method, before the last closing brace
            fileDialogManager.Draw();
        }

        public static string GenerateMissionScoreDictionaryCode()
        {
            var sb = new StringBuilder();
            sb.AppendLine("public static Dictionary<uint, uint> MissionScoreDict = new Dictionary<uint, uint>");
            sb.AppendLine("{");

            foreach (var kvp in CosmicHelper.SheetMissionDict)
            {
                sb.AppendLine($"    [{kvp.Key}] = {kvp.Value.ClassScore},");
            }

            sb.AppendLine("};");

            return sb.ToString();
        }

        public static string RemovePrivateUseChars(string input)
        {
            var result = new StringBuilder();
            foreach (char c in input)
            {
                int code = (int)c;
                // Skip Private Use Areas where games often store custom symbols
                if (!(code >= 0xE000 && code <= 0xF8FF) &&    // Private Use Area
                    !(code >= 0xF0000 && code <= 0xFFFFD) &&  // Supplementary Private Use Area A
                    !(code >= 0x100000 && code <= 0x10FFFD))  // Supplementary Private Use Area B
                {
                    result.Append(c);
                }
            }
            return result.ToString();
        }

        private static unsafe void Completion(uint id)
        {
            var manager = WKSManager.Instance();
            var isCompleted = manager->IsMissionCompleted(id);
            var isGold = manager->IsMissionGolded(id);

            if (isCompleted)
            {
                if (isGold)
                {
                    var starTex = Svc.Texture.GetFromGame("ui/uld/linkshell_hr1.tex").GetWrapOrEmpty();
                    Vector2 uvMin = new Vector2(0.027825013f, 0.04166667f);
                    Vector2 uvMax = new Vector2(0.305575f, 0.4583333f);

                    ImGui.Image(starTex.Handle, new Vector2(18, 18), uvMin, uvMax);
                }
                else
                {
                    FontAwesome.Print(EColor.Green, FontAwesome.Check);
                }
            }
            else
            {
                FontAwesome.Print(EColor.Red, FontAwesome.Cross);
            }
        }

        private static void ExportToCsv()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(exportPath))
                {
                    statusMessage = "错误：请指定导出路径";
                    return;
                }

                if (!exportPath.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                    exportPath += ".csv";

                var directory = Path.GetDirectoryName(exportPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                var csv = new StringBuilder();
                csv.AppendLine("MissionID,Class,MissionName,Score");

                foreach (var mission in CosmicHelper.SheetMissionDict)
                {
                    uint missionId = mission.Key;
                    var info = mission.Value;

                    string classes = info.Jobs != null && info.Jobs.Any()
                        ? string.Join(";", info.Jobs.Select(jobId =>
                            JobAbbreviations.TryGetValue(jobId, out var abbr) ? abbr : jobId.ToString()))
                        : "无";

                    string missionName = EscapeCsvField(RemovePrivateUseChars(info.Name ?? ""));

                    csv.AppendLine($"{missionId},{classes},{missionName},{info.ClassScore}");
                }

                File.WriteAllText(exportPath, csv.ToString(), Encoding.UTF8);
                statusMessage = $"Success: 已将 {CosmicHelper.SheetMissionDict.Count} 个任务导出至 {exportPath}";
            }
            catch (Exception ex)
            {
                statusMessage = $"错误：{ex.Message}";
            }
        }

        private static string EscapeCsvField(string field)
        {
            // If field contains comma, newline, or quote, wrap in quotes and escape internal quotes
            if (field.Contains(",") || field.Contains("\"") || field.Contains("\n"))
            {
                return $"\"{field.Replace("\"", "\"\"")}\"";
            }
            return field;
        }

        private static unsafe void InitiateMission(uint missionId)
        {
            var WKSInstance = WKSManager.Instance();
            WKSInstance->MissionModule->InitiateMission((ushort)missionId);
        }

        private static unsafe void AbandonMission()
        {
            var WKSInstance = WKSManager.Instance();
            WKSInstance->MissionModule->AbandonMission();
        }

        private static unsafe void ReportMission()
        {
            var WKSInstance = WKSManager.Instance();
            WKSInstance->MissionModule->ReportMission();
        }
    }
}