using System;
using System.Linq;
using System.Windows.Input;
using Autodesk.Windows;
using Autodesk.AutoCAD.ApplicationServices;

namespace JJC
{
    internal static class JjcRibbon // 統一命名為 JjcRibbon 以符合 PluginEntry.cs 呼叫
    {
        private const string TabId = "傑杰卡爾";

        public static void EnsureRibbon()
        {
            var rc = ComponentManager.Ribbon;
            if (rc == null) return;

            var existing = rc.Tabs?.FirstOrDefault(t => t.Id == TabId);
            if (existing != null) return;

            var tab = new RibbonTab { Id = TabId, Title = "傑杰卡爾" };
            rc.Tabs.Add(tab);

            var panelSrc = new RibbonPanelSource { Title = "Tools" };
            var panel = new RibbonPanel { Source = panelSrc };
            tab.Panels.Add(panel);

            panelSrc.Items.Add(MakeButton("序號", "SN", "開啟序號面板"));
            panelSrc.Items.Add(new RibbonSeparator());
            panelSrc.Items.Add(MakeButton("建立圖層", "LAYERS", "建立標準圖層"));
            panelSrc.Items.Add(new RibbonSeparator());
            panelSrc.Items.Add(MakeButton("柱計算", "COL", "柱計算 (WPF)"));

            tab.IsActive = true;
        }

        private static RibbonButton MakeButton(string text, string action, string tooltip)
        {
            return new RibbonButton
            {
                Text = text,
                ShowText = true,
                ToolTip = tooltip,
                Size = RibbonItemSize.Large,
                MinWidth = 90,
                CommandParameter = action,
                Tag = action,
                CommandHandler = new RibbonActionHandler()
            };
        }

        private class RibbonActionHandler : ICommand
        {
            public bool CanExecute(object parameter) => true;
            public event EventHandler CanExecuteChanged { add { } remove { } }

            public void Execute(object parameter)
            {
                var rb = parameter as RibbonButton;
                var action = rb?.CommandParameter as string ?? rb?.Tag as string ?? (parameter as string) ?? string.Empty;

                var doc = Application.DocumentManager.MdiActiveDocument;
                var ed = doc?.Editor;
                ed?.WriteMessage($"\n[JJC Ribbon] Click: {action}");
                if (doc == null || string.IsNullOrEmpty(action)) return;

                const string Cancel = "\x1B\x1B";
                string macro = null;
                switch (action)
                {
                    case "SN":
                        macro = Cancel + "._RL_SN_NET ";
                        break;
                    case "LAYERS":
                        macro = Cancel + "._RL_CreateLayers_NET ";
                        break;
                    case "COL":
                        macro = Cancel + "._RL_CC_NET ";
                        break;
                    default:
                        return;
                }

                doc.SendStringToExecute(macro, true, false, true);
            }
        }
    }
}
