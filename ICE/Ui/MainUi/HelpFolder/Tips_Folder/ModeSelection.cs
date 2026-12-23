using Dalamud.Interface;
using System;
using System.Collections.Generic;
using System.Text;

namespace ICE.Ui.MainUi.HelpFolder.Tips_Folder
{
    internal class ModeSelection
    {
        public static void Draw()
        {
            ImGui.TextWrapped("目前共有 5 种模式，功能各有侧重。");
            ImGui.TextWrapped("请根据目标选择合适的模式。");

            if (ImGui.BeginTabBar("Mode Selection Info"))
            {
                if (ImGui.BeginTabItem("标准"))
                {
                    StandardMode();
                    ImGui.EndTabItem();
                }

                if (ImGui.BeginTabItem("工具强化"))
                {
                    RelicGrind();
                    ImGui.EndTabItem();
                }

                if (ImGui.BeginTabItem("练级模式"))
                {
                    LevelingMode();
                    ImGui.EndTabItem();
                }

                if (ImGui.BeginTabItem("补齐金星"))
                {
                    GoldCompletion();
                    ImGui.EndTabItem();
                }

                if (ImGui.BeginTabItem("日程模式"))
                {
                    ImGui.EndTabItem();
                }

                ImGui.EndTabBar();
            }
        }

        private static void StandardMode()
        {
            ImGui.Dummy(new(0, 5));
            ImGuiEx.IconWithText(FontAwesomeIcon.List, "标准");
            ImGui.TextWrapped(
                "标准模式最简单，只执行你为当前职业 " +
                "启用的任务。选好任务后，其余步骤由插件完成。");
            ImGui.TextWrapped("可以自由选择任务，适合以下用途：");
            ImGui.BulletText("刷技巧点 — 选择高收益任务");
            ImGui.BulletText("刷经验值");
            ImGui.BulletText("刷宇宙信用点、星球信用点或票据");
            ImGui.TextWrapped(
                "基础探索任务（D→A 类）只使用启动时的职业。 " +
                "任务间隙会检查临时探索任务（天气、限时、连续）和紧急探索任务。 " +
                "允许跨职业后，也可切换到其他职业执行这些任务。");
        }

        private static void RelicGrind()
        {
            ImGui.Dummy(new(0, 5));
            ImGuiEx.IconWithText(FontAwesomeIcon.ArrowUpRightDots, "工具强化");

            ImGui.TextWrapped(
                "根据宇宙工具的研究进度自动选择任务。 " +
                "插件会比较所有可用任务提供的研究数据， " +
                "优先选择当前阶段收益最高的任务。");
            ImGui.TextWrapped(
                "若已达到下一类任务的等级要求，但尚未解锁 " +
                "（如已完成 D 类但未解锁 C 类），请先手动解锁。");
            ImGui.TextWrapped("此模式不会自动切换星球。各星球的研究数据上限如下：");
            ImGui.BulletText("憧憬湾 — 最高 IV 型");
            ImGui.BulletText("法恩娜 — 最高 V 型");
            ImGui.BulletText("俄匊斯 — 最高 VI 型");
            ImGui.BulletText("奥克塞西亚 - 最高 VII 型");
            ImGui.TextWrapped("请根据所需的研究数据前往相应星球，" +
                "以便完成宇宙工具的强化。");
        }

        public static void GoldCompletion()
        {
            ImGui.Dummy(new(0, 5));
            ImGuiEx.IconWithText(FontAwesomeIcon.Trophy, "补齐金星");

            ImGui.TextWrapped(
                "以所有任务都获得金星评级为目标，自动挑选尚未获得金星的任务。" +
                "无需逐项勾选，插件会自动筛选 -> 按照" +
                "当前设置的优先级选择任务。");
            ImGui.TextWrapped("请注意，插件无法判断你能否完成任务，" +
                "例如属性不足或缺少食物等情况。此模式仅会\"自动选择可接取的任务\"。" +
                "如需自行指定能完成的任务，请使用标准模式并勾选相应任务。");
            ImGui.TextWrapped("此模式也遵循临时探索任务的跨职业设置。");

        }

        public static void LevelingMode()
        {
            ImGui.Dummy(new(0, 5));
            ImGuiEx.IconWithText(FontAwesomeIcon.Leaf, "练级模式");

            ImGui.TextWrapped("优先选择经验值高、耗时短的任务。" +
                "所有任务都以铜星评级交纳，尽快完成。" +
                "经验值不受评级影响。奖励为 125% 时，任何评级都能获得相同经验。");

            ImGui.Dummy(new(0, 5));
            ImGui.Text("能工巧匠");
            ImGui.BulletText("优先选择所需作业量最低的任务");
            ImGui.BulletText("无需考虑品质");
            ImGui.BulletText("达到 50 级后，请务必解锁收藏品并前往摩杜纳完成相关任务！");
            ImGui.BulletText("如果想节省装备开销，可在以下等级更换装备：");
            ImGui.BulletText("等级 10 -> 35 -> 52 -> 80");
            ImGui.BulletText("这是作者实测可行的最低换装频率。想加快进度，可更频繁地换装。");

            ImGui.Dummy(new(0, 5));
            ImGui.Text("采集");
            ImGui.BulletText("采集练级稍显繁琐，速度也较慢，但这是目前较稳妥的方式。");
            ImGui.BulletText("插件自带捕鱼人预设，园艺工和采矿工会自动套用适合快速交纳的配置。");
            ImGui.BulletText("建议每 5-7 级更换一次采集装备，50 级后约每 3 级一次，比制作职业更频繁。");
        }

        public static void CosmicAgenda()
        {
            ImGui.Dummy(new(0, 5));
            ImGuiEx.IconWithText(FontAwesomeIcon.ClipboardList, "探索日程 | 日程模式");

            ImGui.TextWrapped("将大部分模式组合成日程，设置后即可依次执行。" +
                "可以自行安排执行内容和顺序，");
            ImGui.TextWrapped("例如：");
            ImGui.BulletText("将指定职业练到目标等级");
            ImGui.BulletText("让指定职业的技巧点达到 500,000");
            ImGui.BulletText("完成所有职业的宇宙工具强化");
            ImGui.TextWrapped("为各项选择模式后，插件会持续执行该职业的任务，直至目标达成。" +
                "日程会沿用已启用的设置，你可以自由安排执行内容。");
        }
    }
}
