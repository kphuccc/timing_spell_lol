using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using TimingSpell.Models;

namespace TimingSpell.ViewModels;

public sealed class SpellCellViewModel : INotifyPropertyChanged
{
    private static readonly Brush NormalCountdownBrush = CreateFrozenBrush(0xFA, 0xCC, 0x15);
    private static readonly Brush UrgentCountdownBrush = CreateFrozenBrush(0xF8, 0x71, 0x71);

    private bool _isRunning;
    private string _countdownText = string.Empty;
    private Brush _countdownBrush = NormalCountdownBrush;

    public SpellCellViewModel(TimeSpan defaultDuration, ImageSource iconSource)
    {
        State = new SpellSlotState(defaultDuration);
        IconSource = iconSource;
    }

    public SpellSlotState State { get; }

    public ImageSource IconSource { get; }

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (_isRunning == value)
            {
                return;
            }

            _isRunning = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IconOpacity));
        }
    }

    public double IconOpacity => IsRunning ? 0.30 : 1.0;

    public string CountdownText
    {
        get => _countdownText;
        private set
        {
            if (_countdownText == value)
            {
                return;
            }

            _countdownText = value;
            OnPropertyChanged();
        }
    }

    public Brush CountdownBrush
    {
        get => _countdownBrush;
        private set
        {
            if (ReferenceEquals(_countdownBrush, value))
            {
                return;
            }

            _countdownBrush = value;
            OnPropertyChanged();
        }
    }

    public void Toggle(DateTimeOffset now)
    {
        State.Toggle(now);
        Refresh(now);
    }

    public void AdjustSeconds(int deltaSeconds, DateTimeOffset now)
    {
        State.AdjustSeconds(deltaSeconds, now);
        Refresh(now);
    }

    public void Refresh(DateTimeOffset now)
    {
        var remaining = State.GetRemaining(now);
        if (remaining is null)
        {
            IsRunning = false;
            CountdownText = string.Empty;
            CountdownBrush = NormalCountdownBrush;
            return;
        }

        IsRunning = true;
        CountdownText = SpellSlotState.FormatRemaining(remaining.Value);
        CountdownBrush = remaining.Value.TotalSeconds < 30
            ? UrgentCountdownBrush
            : NormalCountdownBrush;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}

public sealed class SpellRowViewModel
{
    public SpellRowViewModel(string roleName, SpellCellViewModel dCell, SpellCellViewModel fCell)
    {
        RoleName = roleName;
        DCell = dCell;
        FCell = fCell;
    }

    public string RoleName { get; }
    public SpellCellViewModel DCell { get; }
    public SpellCellViewModel FCell { get; }
}
