using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ObjectDetectTrackApp.ViewModels;

/// <summary>Ephemeral UI prototype. No files, inference, processes or real selection S.</summary>
public partial class RemovalMockRegion : ObservableObject
{
    public string Key { get; }
    [ObservableProperty] private string name;
    [ObservableProperty] private bool enabled = true;
    public string Origin => "Демонстрационная область · не передана из S";
    [ObservableProperty] private int startFrame;
    [ObservableProperty] private int endFrame = 149;
    public string Interval => $"f{StartFrame} — f{EndFrame}";
    public RemovalMockRegion(string key, string label) { Key = key; name = label; }
    partial void OnStartFrameChanged(int value)
    {
        if (value < 0 || value > 149) { StartFrame = Math.Clamp(value, 0, 149); return; }
        if (EndFrame < value) EndFrame = value;
        OnPropertyChanged(nameof(Interval));
    }
    partial void OnEndFrameChanged(int value)
    {
        if (value < 0 || value > 149) { EndFrame = Math.Clamp(value, 0, 149); return; }
        if (StartFrame > value) StartFrame = value;
        OnPropertyChanged(nameof(Interval));
    }
}

public partial class RemovalMockViewModel : ObservableObject
{
    public const string Disclosure = "МАКЕТ · МОДУЛЬ НЕ ПОДКЛЮЧЁН";
    public ObservableCollection<string> Sources { get; } = new()
    {
        "ДЕМО · video / условная сцена", "ДЕМО · photo / условная сцена"
    };
    public ObservableCollection<RemovalMockRegion> Regions { get; } = new();
    public ObservableCollection<string> Log { get; } = new();
    public string[] Modes { get; } = { "Исходник", "Маска", "Результат", "Сравнение" };
    public string[] Tools { get; } = { "Объект", "Кисть +", "Ластик −", "Прямоугольник" };
    [ObservableProperty] private string selectedSource = "ДЕМО · video / условная сцена";
    [ObservableProperty] private RemovalMockRegion? selectedRegion;
    [ObservableProperty] private string mode = "Маска";
    [ObservableProperty] private string tool = "Объект";
    [ObservableProperty] private double brushSize = 32;
    [ObservableProperty] private double maskOpacity = .42;
    [ObservableProperty] private bool showMasks = true;
    [ObservableProperty] private double split = 50;
    [ObservableProperty] private double frame;
    [ObservableProperty] private bool settingsOpen;
    [ObservableProperty] private string environmentPath = "";
    [ObservableProperty] private string modulePath = "";
    [ObservableProperty] private string status = "Демонстрационные данные. Реальные источники и выбор S не изменяются.";
    [ObservableProperty] private string moduleStatus = "Не подключён · проверка окружения ещё не реализована";
    private int _next = 1;
    public bool IsVideo => SelectedSource.Contains("video");
    public bool MasksVisible => ShowMasks && (Mode == "Маска" || Mode == "Сравнение");
    public bool ResultVisible => Mode == "Результат" || Mode == "Сравнение";
    public bool IsCompare => Mode == "Сравнение";
    public double DividerLeft => 9 * Split - 16;
    public double ResultWidth => Mode == "Результат" ? 900 : 900 * (100 - Split) / 100;
    public string TimeLabel => IsVideo ? $"ДЕМО · f{(int)Frame}/149 · {(Frame / 25).ToString("F2", CultureInfo.InvariantCulture)} с · 25 fps" : "ДЕМО · фото · условная схема 900×500";
    public string ToolHint => Tool == "Объект"
        ? "Выбор R — в списке справа. Передача реального S будет добавлена отдельно."
        : $"{Tool}: выбран только инструмент макета; рисование и правки пикселей пока недоступны.";
    public string OverlayOneLabel => Regions.ElementAtOrDefault(0)?.Key + " · образец";
    public string OverlayTwoLabel => Regions.ElementAtOrDefault(1)?.Key ?? "";
    public bool RegionOneVisible => MasksVisible && RegionAt(0);
    public bool RegionTwoVisible => MasksVisible && RegionAt(1);
    public bool RegionOneActive => SelectedRegion == Regions.ElementAtOrDefault(0);
    public bool RegionTwoActive => SelectedRegion == Regions.ElementAtOrDefault(1);
    private bool RegionAt(int index)
    {
        var r = Regions.ElementAtOrDefault(index);
        return r != null && r.Enabled && (!IsVideo || Frame >= r.StartFrame && Frame <= r.EndFrame);
    }
    public RemovalMockViewModel()
    {
        AddRegionCore("Машина · образец");
        AddRegionCore("Область · образец");
        SelectedRegion = Regions[0];
        Note("Открыт макет. Схема не является пользовательским фото или видео.");
    }
    private void AddRegionCore(string label)
    {
        var r = new RemovalMockRegion("R" + _next++, label);
        r.PropertyChanged += (_, _) => RefreshOverlay();
        Regions.Add(r); SelectedRegion = r;
        RefreshOverlay();
    }
    private void RefreshOverlay()
    {
        OnPropertyChanged(nameof(OverlayOneLabel)); OnPropertyChanged(nameof(OverlayTwoLabel));
        OnPropertyChanged(nameof(RegionOneVisible)); OnPropertyChanged(nameof(RegionTwoVisible));
        OnPropertyChanged(nameof(RegionOneActive)); OnPropertyChanged(nameof(RegionTwoActive));
    }
    partial void OnSelectedSourceChanged(string value)
    {
        Frame = 0; OnPropertyChanged(nameof(IsVideo)); OnPropertyChanged(nameof(TimeLabel));
        RefreshOverlay(); Note("Выбрана демонстрационная сцена. Реальный файл не открывался.");
    }
    partial void OnSelectedRegionChanged(RemovalMockRegion? value) => RefreshOverlay();
    partial void OnModeChanged(string value)
    {
        OnPropertyChanged(nameof(MasksVisible)); OnPropertyChanged(nameof(ResultVisible));
        OnPropertyChanged(nameof(IsCompare)); OnPropertyChanged(nameof(ResultWidth)); RefreshOverlay();
    }
    partial void OnShowMasksChanged(bool value) { OnPropertyChanged(nameof(MasksVisible)); RefreshOverlay(); }
    partial void OnSplitChanged(double value)
    {
        if (!double.IsFinite(value) || value < 5 || value > 95)
        {
            Split = double.IsFinite(value) ? Math.Clamp(value, 5, 95) : 50;
            return;
        }
        OnPropertyChanged(nameof(ResultWidth));
        OnPropertyChanged(nameof(DividerLeft));
    }
    public void SetSplitFromPosition(double x, double width)
    {
        if (!double.IsFinite(x) || !double.IsFinite(width) || width <= 0) return;
        Split = Math.Clamp(x / width * 100, 5, 95);
    }
    partial void OnFrameChanged(double value)
    {
        if (!double.IsFinite(value) || value < 0 || value > 149) { Frame = double.IsFinite(value) ? Math.Clamp(value, 0, 149) : 0; return; }
        OnPropertyChanged(nameof(TimeLabel)); RefreshOverlay();
    }
    partial void OnToolChanged(string value) => OnPropertyChanged(nameof(ToolHint));
    [RelayCommand] private void AddRegion()
    {
        if (Regions.Count >= 2) { Note("В макете два образца областей. Произвольные маски — следующий этап."); return; }
        AddRegionCore("Область · образец"); Note("Добавлена демонстрационная область, не реальная маска.");
    }
    [RelayCommand] private void RemoveRegion()
    {
        if (SelectedRegion == null) return;
        Regions.Remove(SelectedRegion); SelectedRegion = Regions.FirstOrDefault(); RefreshOverlay();
        Note("Область убрана только из демонстрационного списка.");
    }
    [RelayCommand] private void MarkStart()
    {
        if (SelectedRegion != null && IsVideo) SelectedRegion.StartFrame = (int)Frame;
    }
    [RelayCommand] private void MarkEnd()
    {
        if (SelectedRegion != null && IsVideo) SelectedRegion.EndFrame = (int)Frame;
    }
    [RelayCommand] private void ToggleSettings() => SettingsOpen = !SettingsOpen;
    [RelayCommand] private void CheckConnection()
    {
        ModuleStatus = "Не подключён · это макет, Python не запускался";
        Note("Пути можно ввести для обсуждения интерфейса. Проверка и сохранение путей ещё не реализованы.");
    }
    private void Note(string message)
    {
        Status = message; Log.Insert(0, "[МАКЕТ] " + message);
        while (Log.Count > 40) Log.RemoveAt(Log.Count - 1);
    }
}
