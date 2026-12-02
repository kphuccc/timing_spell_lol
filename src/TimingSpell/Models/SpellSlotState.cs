namespace TimingSpell.Models;

/// <summary>
/// Tracks the countdown state of a single summoner spell cell.
/// </summary>
public sealed class SpellSlotState
{
    public SpellSlotState(TimeSpan defaultDuration)
    {
        if (defaultDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(defaultDuration), "Default duration must be positive.");
        }

        DefaultDuration = defaultDuration;
    }

    public TimeSpan DefaultDuration { get; }

    public bool IsRunning { get; private set; }

    public DateTimeOffset? EndTime { get; private set; }

    /// <summary>
    /// Starts the countdown when idle, or cancels it back to idle when running.
    /// </summary>
    public void Toggle(DateTimeOffset now)
    {
        if (IsRunning)
        {
            Reset();
            return;
        }

        EndTime = now + DefaultDuration;
        IsRunning = true;
    }

    /// <summary>
    /// Adjusts the active countdown by <paramref name="deltaSeconds"/>; resets to idle if remaining time drops to or below zero.
    /// </summary>
    public void AdjustSeconds(int deltaSeconds, DateTimeOffset now)
    {
        if (!IsRunning || EndTime is null)
        {
            return;
        }

        if (EndTime.Value <= now)
        {
            Reset();
            return;
        }

        var updatedEndTime = EndTime.Value.AddSeconds(deltaSeconds);
        if (updatedEndTime <= now)
        {
            Reset();
            return;
        }

        EndTime = updatedEndTime;
    }

    /// <summary>
    /// Returns the remaining duration if running, or resets to idle and returns null once expired.
    /// </summary>
    public TimeSpan? GetRemaining(DateTimeOffset now)
    {
        if (!IsRunning || EndTime is null)
        {
            return null;
        }

        var remaining = EndTime.Value - now;
        if (remaining <= TimeSpan.Zero)
        {
            Reset();
            return null;
        }

        return remaining;
    }

    public void Reset()
    {
        IsRunning = false;
        EndTime = null;
    }

    public static string FormatRemaining(TimeSpan remaining)
    {
        var totalSeconds = Math.Max(1, (int)Math.Ceiling(remaining.TotalSeconds));
        return $"{totalSeconds / 60}:{totalSeconds % 60:D2}";
    }
}
