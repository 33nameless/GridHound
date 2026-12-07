using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using ObjectDetectTrackApp.ViewModels;

namespace ObjectDetectTrackApp;

public partial class RemovalMockView : UserControl
{
    public RemovalMockViewModel Model { get; } = new();
    public RemovalMockView()
    {
        InitializeComponent();
        DataContext = Model; // Never inherit the detector VM into the prototype.
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape && Model.SettingsOpen)
            {
                Model.SettingsOpen = false;
                e.Handled = true;
            }
        };
    }
    private void UpdateComparisonDivider()
    {
        if (!Model.IsCompare) return;
        // Coordinates are measured in the fixed scene INSIDE Viewbox, not in window pixels.
        // This also works while Thumb holds mouse capture outside the preview.
        var point = Mouse.GetPosition(ComparisonScene);
        Model.SetSplitFromPosition(point.X, ComparisonScene.ActualWidth);
    }
    private void ComparisonDivider_DragStarted(object sender, DragStartedEventArgs e)
    {
        if (sender is Thumb thumb) thumb.Focus();
        UpdateComparisonDivider();
        e.Handled = true;
    }
    private void ComparisonDivider_DragDelta(object sender, DragDeltaEventArgs e)
    {
        UpdateComparisonDivider();
        e.Handled = true;
    }
    private void ComparisonDivider_KeyDown(object sender, KeyEventArgs e)
    {
        double step = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? 5 : 1;
        double? position = e.Key switch
        {
            Key.Left => Model.Split - step,
            Key.Right => Model.Split + step,
            Key.Home => 5,
            Key.End => 95,
            _ => null
        };
        if (position.HasValue)
        {
            Model.Split = position.Value;
            e.Handled = true;
        }
    }
    private void Mode_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string mode }) Model.Mode = mode;
    }
    private void Tool_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tool }) Model.Tool = tool;
    }
}
