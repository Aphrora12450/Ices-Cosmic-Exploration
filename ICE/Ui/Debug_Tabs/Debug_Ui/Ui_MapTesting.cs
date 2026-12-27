using ECommons.GameHelpers;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using ICE.Utilities.Cosmic_Helper;
using ICE.Utilities.Sheets;

namespace ICE.Ui.Debug_Tabs.Debug_Ui
{
    internal class Ui_MapTesting
    {
        private static int TableRow = 1;
        private static int posX = 0;
        private static int posY = 0;
        private static int posRadius = 0;

        public static unsafe void Draw()
        {
            ImGui.InputInt("表 ID", ref TableRow);

            var MapInfo = ExcelHelper.MarkerSheet;

            if (ImGui.Button($"测试半径"))
            {
                var agent = AgentMap.Instance();

                int _x = MapInfo.GetRow((uint)TableRow).X.ToInt() - 1024;
                int _y = MapInfo.GetRow((uint)TableRow).Y.ToInt() - 1024;
                int _radius = MapInfo.GetRow((uint)TableRow).Radius.ToInt();
                IceLogging.Debug($"X: {_x} Y: {_y} 半径：{_radius}");

                // In cosmic zone use where you are; otherwise Sinus so debug tools still work out of hub.
                var territoryId = PlayerHelper.IsInCosmicZone()
                    ? Player.Territory.RowId
                    : CosmicMoonRegistry.Sinus.TerritoryId;
                Utils.SetGatheringRing(territoryId, _x, _y, _radius);
            }
            ImGui.SetNextItemWidth(125);
            ImGui.InputInt("地图 X（数据表）", ref posX);
            ImGui.SameLine();
            ImGui.SetNextItemWidth(125);
            ImGui.InputInt("地图 Y（数据表）", ref posY);
            ImGui.SameLine();
            ImGui.SetNextItemWidth(125);
            ImGui.InputInt("地图半径", ref posRadius);
            if (ImGui.Button($"按坐标测试地图标记"))
            {
                var agent = AgentMap.Instance();
                int _x = posX - 1024;
                int _y = posY - 1024;
                IceLogging.Debug($"X: {_x} Y: {_y}");

                Utils.SetGatheringRing(agent->CurrentTerritoryId, _x, _y, posRadius);
            }
        }
    }
}
