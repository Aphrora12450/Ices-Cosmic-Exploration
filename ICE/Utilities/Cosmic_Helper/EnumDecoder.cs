using System;
using System.Collections.Generic;
using System.Text;

namespace ICE.Utilities.Cosmic_Helper;

public static unsafe partial class CosmicHelper
{
    public static string PlaylistOptionString(PlaylistOptions option)
    {
        if (CosmicMoonRegistry.TryGetMoonForMaxRelicOption(option, out var moon))
            return $"{moon.DisplayName} 工具强化上限 [阶段 {moon.MaxRelicStage}]";

        return option switch
        {
            PlaylistOptions.None => "无",
            PlaylistOptions.SelectedRelicLv => "指定研究阶段",
            PlaylistOptions.CreditAmount => "宇宙信用点数量",
            PlaylistOptions.PlanetAmount => "星球信用点数量",
            PlaylistOptions.DronebitAmount => "星球无人机晶片数量",
            PlaylistOptions.ClassLevel => "职业等级",
            PlaylistOptions.ClassScore => "职业技巧点",
            PlaylistOptions.GoldClassMissions => "所有任务均获金星",
            PlaylistOptions.ToolMaxExp => "工具研究数据达到上限",
            PlaylistOptions.MasteryScore => "熟练点",
            _ => "???"
        };
    }
}
