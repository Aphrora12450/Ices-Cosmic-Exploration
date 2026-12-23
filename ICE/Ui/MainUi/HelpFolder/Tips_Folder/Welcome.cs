using System;
using System.Collections.Generic;
using System.Text;

namespace ICE.Ui.MainUi.HelpFolder.Tips_Folder
{
    internal class Welcome
    {
        public static void Draw()
        {
            ImGui.TextWrapped($"欢迎！这可能是我至今写过最复杂的插件。");
            ImGui.TextWrapped($"本插件专用于宇宙探索，功能较多，这里会逐项介绍使用技巧。");

            ImGui.Dummy(new(0, 5));

            ImGui.TextWrapped("请从侧栏选择相应页面，*试着*查找常见问题的解答。");
            ImGui.TextWrapped("请务必查看“插件要求”，确认各功能所需的插件。");
            ImGui.TextWrapped("也可以直接查看感兴趣的页面。");
        }
    }
}
