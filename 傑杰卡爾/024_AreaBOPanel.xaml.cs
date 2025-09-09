using System.Windows;
using System.Windows.Controls;

namespace RL.Tools.AreaBO
{
    public partial class AreaBOPanel : UserControl
    {
        public AreaBOPanel()
        {
            InitializeComponent();
        }

        public string SelectedUnit => (UnitCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "cm";
        public double TextHeight => double.TryParse(TextHeightBox.Text, out var v) ? v : 25;
        public double Rotation => double.TryParse(RotationBox.Text, out var v) ? v : 0;
    }
}
