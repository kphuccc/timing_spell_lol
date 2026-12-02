using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using TimingSpell.Interop;
using TimingSpell.Services;
using TimingSpell.ViewModels;

namespace TimingSpell;

public partial class MainWindow : Window
{
    private const int AdjustStepSeconds = 15;

    // Closed and open padlock geometries for the position lock toggle.
    private static readonly Geometry LockedGeometry = Geometry.Parse(
        "M6,1A3,3 0 0,0 3,4V6H2A1,1 0 0,0 1,7V12A1,1 0 0,0 2,13H10A1,1 0 0,0 11,12V7A1,1 0 0,0 10,6H9V4A3,3 0 0,0 6,1M6,2.5A1.5,1.5 0 0,1 7.5,4V6H4.5V4A1.5,1.5 0 0,1 6,2.5Z");

    private static readonly Geometry UnlockedGeometry = Geometry.Parse(
        "M9.5,1A2.8,2.8 0 0,0 6.7,3.8V6H2A1,1 0 0,0 1,7V12A1,1 0 0,0 2,13H10A1,1 0 0,0 11,12V7A1,1 0 0,0 10,6H8.2V3.8A1.3,1.3 0 0,1 10.8,3.8V4.6H12.3V3.8A2.8,2.8 0 0,0 9.5,1Z");

    private static readonly Brush LockedBrush = CreateFrozenBrush(0xFA, 0xCC, 0x15);
    private static readonly Brush UnlockedBrush = CreateFrozenBrush(0xFA, 0xCC, 0x15);
    private static readonly Brush UnlockedBorderBrush = CreateFrozenBrush(0x55, 0xC8, 0xAA, 0x6E);

    private readonly SettingsService _settingsService = new();
    private readonly DispatcherTimer _timer;
    private readonly List<SpellCellViewModel> _allCells = [];
    private bool _isLocked;
    private double _scale = 1.0;
    private Point _resizeStartScreenMouse;
    private double _resizeStartScale = 1.0;
    private double _unscaledWidth;
    private double _unscaledHeight;

    public MainWindow()
    {
        InitializeComponent();

        var exhaustIcon = LoadPackIcon("pack://application:,,,/Assets/exhaust.png");
        var flashIcon = LoadPackIcon("pack://application:,,,/Assets/flash.png");

        var roles = new[] { "T", "R", "M", "A", "S" };
        var rows = new List<SpellRowViewModel>(roles.Length);

        foreach (var role in roles)
        {
            var dCell = new SpellCellViewModel(TimeSpan.FromMinutes(4), exhaustIcon);
            var fCell = new SpellCellViewModel(TimeSpan.FromMinutes(5), flashIcon);
            _allCells.Add(dCell);
            _allCells.Add(fCell);
            rows.Add(new SpellRowViewModel(role, dCell, fCell));
        }

        RowsList.ItemsSource = rows;

        _timer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(200)
        };
        _timer.Tick += Timer_Tick;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowInteropHelperEx.ApplyNonActivatingOverlayStyle(this);
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var settings = _settingsService.Load();
        _isLocked = settings.IsLocked;
        ApplyScale(SettingsService.ClampScale(settings.Scale));
        UpdateLockVisuals();
        UpdateLayout();

        var defaultLeft = SystemParameters.WorkArea.Left + 12;
        var defaultTop = SystemParameters.WorkArea.Top + 12;

        var targetLeft = settings.Left ?? defaultLeft;
        var targetTop = settings.Top ?? defaultTop;

        ClampWindowToScreen(targetLeft, targetTop);

        _timer.Start();
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        _timer.Stop();
        SaveCurrentSettings();
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var cell in _allCells)
        {
            cell.Refresh(now);
        }
    }

    private void SpellCellButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: SpellCellViewModel cell })
        {
            cell.Toggle(DateTimeOffset.UtcNow);
        }
    }

    private void AdjustMinus_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: SpellCellViewModel cell })
        {
            cell.AdjustSeconds(-AdjustStepSeconds, DateTimeOffset.UtcNow);
        }
    }

    private void AdjustPlus_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: SpellCellViewModel cell })
        {
            cell.AdjustSeconds(AdjustStepSeconds, DateTimeOffset.UtcNow);
        }
    }

    private void DragRegion_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_isLocked || e.ButtonState != MouseButtonState.Pressed)
        {
            return;
        }

        DragMove();
        SaveCurrentSettings();
    }

    private void LockButton_Click(object sender, RoutedEventArgs e)
    {
        _isLocked = !_isLocked;
        UpdateLockVisuals();
        SaveCurrentSettings();
    }

    private void ResizeThumb_DragStarted(object sender, DragStartedEventArgs e)
    {
        if (_isLocked || _scale <= 0)
        {
            return;
        }

        _resizeStartScreenMouse = PointToScreen(Mouse.GetPosition(this));
        _resizeStartScale = _scale;
        _unscaledWidth = ActualWidth / _scale;
        _unscaledHeight = ActualHeight / _scale;
    }

    private void ResizeThumb_DragDelta(object sender, DragDeltaEventArgs e)
    {
        if (_isLocked || _unscaledWidth <= 0 || _unscaledHeight <= 0)
        {
            return;
        }

        var currentScreenMouse = PointToScreen(Mouse.GetPosition(this));
        var dpi = VisualTreeHelper.GetDpi(this);
        var dx = (currentScreenMouse.X - _resizeStartScreenMouse.X) / dpi.DpiScaleX;
        var dy = (currentScreenMouse.Y - _resizeStartScreenMouse.Y) / dpi.DpiScaleY;

        var startWidth = _unscaledWidth * _resizeStartScale;
        var startHeight = _unscaledHeight * _resizeStartScale;
        var scaleX = (startWidth + dx) / _unscaledWidth;
        var scaleY = (startHeight + dy) / _unscaledHeight;

        var chosenScale = Math.Abs(scaleX - _resizeStartScale) >= Math.Abs(scaleY - _resizeStartScale)
            ? scaleX
            : scaleY;

        ApplyScale(SettingsService.ClampScale(chosenScale));
    }

    private void ResizeThumb_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        if (_isLocked)
        {
            return;
        }

        UpdateLayout();
        ClampWindowToScreen(Left, Top);
        SaveCurrentSettings();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void UpdateLockVisuals()
    {
        LockIconPath.Data = _isLocked ? LockedGeometry : UnlockedGeometry;
        LockIconPath.Fill = _isLocked ? LockedBrush : UnlockedBrush;
        LockButton.ToolTip = _isLocked
            ? "Đã cố định vị trí & kích thước — bấm để mở khóa"
            : "Đang mở khóa — bấm để cố định vị trí & kích thước";
        DragHandle.Cursor = _isLocked ? Cursors.Arrow : Cursors.SizeAll;
        DragHandle.Visibility = _isLocked ? Visibility.Collapsed : Visibility.Visible;
        RootCard.BorderBrush = _isLocked ? Brushes.Transparent : UnlockedBorderBrush;
        ResizeThumb.Visibility = _isLocked ? Visibility.Collapsed : Visibility.Visible;
    }

    private void ApplyScale(double scale)
    {
        _scale = scale;
        OverlayScale.ScaleX = scale;
        OverlayScale.ScaleY = scale;
    }

    private void ClampWindowToScreen(double targetLeft, double targetTop)
    {
        var (clampedLeft, clampedTop) = SettingsService.ClampToBounds(
            targetLeft,
            targetTop,
            ActualWidth,
            ActualHeight,
            SystemParameters.VirtualScreenLeft,
            SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth,
            SystemParameters.VirtualScreenHeight);

        Left = clampedLeft;
        Top = clampedTop;
    }

    private void SaveCurrentSettings()
    {
        if (!double.IsNaN(Left) && !double.IsNaN(Top))
        {
            _settingsService.Save(new OverlaySettings(Left, Top, _isLocked, _scale));
        }
    }

    private static BitmapImage LoadPackIcon(string packUri)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.UriSource = new Uri(packUri, UriKind.Absolute);
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b) =>
        CreateFrozenBrush(0xFF, r, g, b);

    private static SolidColorBrush CreateFrozenBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }
}
