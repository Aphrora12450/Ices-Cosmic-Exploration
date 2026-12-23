using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ICE.Utilities.Cosmic_Helper;

public static partial class CosmicHelper
{
    public class CustomNotes
    {
        public string NoteInfo { get; set; } = "";
        public float SPM { get; set; } = 0;
    };

    // public static Dictionary<uint, CustomNotes> CustomMissionNotes = CreateMissionNotes();

    public static void CreateMissionNotes()
    {
        var notesDictonary = new Dictionary<uint, CustomNotes>();

        // Dual Class Missions
        AddMissions(notesDictonary, 256f, 
            "强烈建议刚开始时优先做这些任务。\n" +
            "一次推进 2 个职业，节省时间。\n" +
            "建议银星交纳，冲金星不划算。" +
            "也是憧憬湾 A 类任务的首选。",
            496, 497, 498, 502, 503, 504);

        AddMissions(notesDictonary, 228f, "" +
            "可惜，这已经是最好的钓鱼任务了。\n" +
            "推荐银星交纳。另一个双职业任务不划算。\n" +
            "建议使用 Raphael 求解器",
            509);

        // Basic Sinus A Ranks
        AddMissions(notesDictonary, 241f, 
            "除天气任务外，每分钟技巧点最高",
            295, 115, 70, 205, 25, 340, 160, 250);

        // Sinus Weather Missions
        AddMissions(notesDictonary, 490f,
            "憧憬湾每分钟技巧点最高的任务，建议优先执行。\n" +
            "穿 100 级装备时，银星交纳的每分钟收益最高。",
            31, 32, 76, 77, 121, 122, 166, 167, 211, 212, 256, 257, 301, 302, 346, 347);

        // Sinus A Rank Missions
        AddMissions(notesDictonary, 207f,
            "若不做双职业制作任务，这是第 2 选择，仍建议优先做双职业任务。\n" +
            "银星和金星的平均收益相近。",
            387, 432);

        // Sinus Critical Missions
        AddMissions(notesDictonary, 406f,
            "刷技巧点时，尽量优先做紧急任务。",
            536, 537, 538, 539, 540, 541, 542, 543, 544);

        // Basic Phaenna
        AddMissions(notesDictonary, 336f, 
            "天气任务中每分钟技巧点最高。\n" +
            "必须使用 Raphael 求解器才能达到这一收益。",
            569, 611, 653, 695, 737, 779, 821, 863);

        // Phaenna Sequence
        AddMissions(notesDictonary, 362f,
            "连续做任务时，推荐这一组连续任务。\n" +
            "平均收益高于普通任务。",
            580, 622, 664, 706, 748, 790, 832, 874);

        // Phaenna Weather
        AddMissions(notesDictonary, 281f,
            "这里收益最高的天气任务。作者认为不如做基础任务划算，仅供参考。",
            573, 615, 657, 699, 741, 783, 825, 867);

        AddMissions(notesDictonary, 379f,
            "刷技巧点时，紧急任务总是值得做。",
            1007, 1008, 1009, 1010, 1011, 1012, 1013, 1014, 1015, 1016, 1017, 1018, 
            1019, 1020, 1021, 1022, 1023, 1024, 1025, 1026, 1027, 1028, 1029, 1030);

        AddMissions(notesDictonary, 211f,
            "法恩娜最好的常规采集任务，收益仍低于双职业任务。\n" +
            "如果正在等天气任务，不妨顺便做。",
            909, 951);

        AddMissions(notesDictonary, 437f,
            "技巧点收益很高的天气任务，出现时建议优先做。",
            917, 959);

        AddMissions(notesDictonary, 392f,
            "技巧点收益第二的天气任务，仍优于基础 A 类任务。",
            896, 938);

        // Auxesia (1370+): add AddMissions(...) blocks when you have SPM numbers from in-zone runs.
        // Unlock / quick-level IDs are built automatically — see CosmicMissionLists.cs.
        // If the sheet misses rows, use ManualUnlockAdditions / ManualQuickLevelAdditions there.

        AddMissions(notesDictonary, 342.85f,
            $"食物：椒麻鳗鱼 HQ\n" +
            $"药品：魔匠药液\n" +
            $"求解器：宏 / Raphael\n" +
            $"综合收益排第 3，容易反复完成，很适合刷无人机晶片。",
            1389, 1417, 1445, 1473, 1501, 1529, 1557, 1585);

        AddMissions(notesDictonary, 383.46f,
            $"求解器：宏 / Raphael\n" +
            $"综合收益排第 2，有望居首，主要缺点是无法随时接取。\n" +
            $"每分钟技巧点和无人机晶片收益都很高。",
            1390, 1418, 1446, 1474, 1502, 1530, 1558, 1586);

        AddMissions(notesDictonary, 1700f,
            $"综合收益最高，强化幅度惊人（最初只有 1,000）。\n" +
            $"刷职业技巧点务必设为快速交纳。\n" +
            $"熟练点\n" +
            $"交纳目标设为 6,250，熟练点收益 ~19,800 / 1 分钟。",
            1621, 1649);

        AddMissions(notesDictonary, 1200,
            $"职业技巧点：设为快速交纳。\n" +
            $"熟练点\n" +
            $"目标评价设为 50,000，或选择快速交纳，通常都能达标。\n" +
            $"每次交纳可获得 ~19,000-20,000 熟练点，约 3 分钟一次。",
            1677);

        AddMissions(notesDictonary, 384f,
            $"食物：椒麻鳗鱼 HQ\n" +
            $"药品：魔匠药液\n" +
            $"求解器：宏 / Raphael\n" +
            $"解锁后可随时接取，可能是常驻任务中的最优选择。\n" +
            $"将 Stellar Hand 使用次数设为 x2。\n" +
            $"熟练点\n" +
            $"设为制作 x6 次后交纳，熟练点收益 ~30,000 / 6 分钟。",
            1396, 1424, 1452, 1480, 1508, 1536, 1564, 1592);

        foreach (var mission in notesDictonary)
        {
            SheetMissionDict[mission.Key].BestSPM = mission.Value;
        }
    }

    private static void AddMissions(Dictionary<uint, CustomNotes> dict, float spm, string note, params uint[] missionIds)
    {
        foreach (var id in missionIds)
        {
            dict[id] = new CustomNotes { SPM = spm, NoteInfo = note };
        }
    }

    /// <summary>Filled by CosmicMissionLists.BuildFromSheet() during startup — not a hand-edited list anymore.</summary>
    public static IEnumerable<uint> QuickLevelList => CosmicMissionLists.QuickLevelList;

    /// <summary>Filled by CosmicMissionLists.BuildFromSheet() during startup — not a hand-edited list anymore.</summary>
    public static IEnumerable<uint> Unlock_MissionList => CosmicMissionLists.UnlockMissionList;

    public class LevelInfo
    {
        public uint Level { get; set; } = 10;
        public List<uint> MissionId { get; set; } = new();
    }
}
