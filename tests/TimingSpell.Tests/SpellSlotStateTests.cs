using System.IO;
using TimingSpell.Models;
using TimingSpell.Services;

namespace TimingSpell.Tests;

public class SpellSlotStateTests
{
    private static readonly DateTimeOffset BaseTime = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void NewSlot_StartsIdle()
    {
        var slot = new SpellSlotState(TimeSpan.FromMinutes(4));

        Assert.False(slot.IsRunning);
        Assert.Null(slot.GetRemaining(BaseTime));
    }

    [Fact]
    public void Toggle_StartsAndCancelsCountdown()
    {
        var slot = new SpellSlotState(TimeSpan.FromMinutes(5));

        slot.Toggle(BaseTime);
        Assert.True(slot.IsRunning);
        Assert.Equal(TimeSpan.FromMinutes(5), slot.GetRemaining(BaseTime));
        Assert.Equal("5:00", SpellSlotState.FormatRemaining(slot.GetRemaining(BaseTime)!.Value));

        slot.Toggle(BaseTime.AddSeconds(12));
        Assert.False(slot.IsRunning);
        Assert.Null(slot.GetRemaining(BaseTime.AddSeconds(12)));
    }

    [Fact]
    public void GetRemaining_ResetsAutomaticallyWhenExpired()
    {
        var slot = new SpellSlotState(TimeSpan.FromMinutes(4));
        slot.Toggle(BaseTime);

        Assert.Equal("0:01", SpellSlotState.FormatRemaining(slot.GetRemaining(BaseTime.AddSeconds(239.2))!.Value));
        Assert.Null(slot.GetRemaining(BaseTime.AddSeconds(240)));
        Assert.False(slot.IsRunning);
    }

    [Fact]
    public void AdjustSeconds_AddsAndSubtractsFifteenSeconds()
    {
        var slot = new SpellSlotState(TimeSpan.FromMinutes(4));
        slot.Toggle(BaseTime);

        slot.AdjustSeconds(-15, BaseTime);
        Assert.Equal(TimeSpan.FromSeconds(225), slot.GetRemaining(BaseTime));
        Assert.Equal("3:45", SpellSlotState.FormatRemaining(slot.GetRemaining(BaseTime)!.Value));

        slot.AdjustSeconds(15, BaseTime.AddSeconds(5));
        Assert.Equal(TimeSpan.FromSeconds(235), slot.GetRemaining(BaseTime.AddSeconds(5)));
    }

    [Fact]
    public void AdjustSeconds_WhenReducedToZeroOrLess_ResetsToIdle()
    {
        var slot = new SpellSlotState(TimeSpan.FromMinutes(4));
        slot.Toggle(BaseTime);

        var nearEnd = BaseTime.AddSeconds(230); // 10s left
        slot.AdjustSeconds(-15, nearEnd);

        Assert.False(slot.IsRunning);
        Assert.Null(slot.GetRemaining(nearEnd));
    }

    [Fact]
    public void AdjustSeconds_WhenIdle_IsNoOp()
    {
        var slot = new SpellSlotState(TimeSpan.FromMinutes(5));

        slot.AdjustSeconds(15, BaseTime);
        slot.AdjustSeconds(-15, BaseTime);

        Assert.False(slot.IsRunning);
    }

    [Fact]
    public void SettingsService_SavesAndLoadsRoundTrip()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"lol-spell-test-{Guid.NewGuid():N}.json");
        try
        {
            var service = new SettingsService(tempFile);
            var expected = new OverlaySettings(Left: 120.5, Top: 340.25, IsLocked: true, Scale: 1.45);

            service.Save(expected);
            var actual = service.Load();

            Assert.Equal(expected, actual);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    [Theory]
    [InlineData(0.2, SettingsService.MinScale)]
    [InlineData(0.5, 0.5)]
    [InlineData(5.0, SettingsService.MaxScale)]
    [InlineData(1.35, 1.35)]
    [InlineData(0.0, 1.0)]
    [InlineData(double.NaN, 1.0)]
    public void ClampScale_EnforcesBoundsAndDefaultsInvalidValues(double input, double expected)
    {
        Assert.Equal(expected, SettingsService.ClampScale(input));
    }

    [Fact]
    public void ClampToBounds_KeepsWindowInsideVirtualScreen()
    {
        var (left, top) = SettingsService.ClampToBounds(
            left: 5000,
            top: -200,
            windowWidth: 230,
            windowHeight: 200,
            virtualLeft: 0,
            virtualTop: 0,
            virtualWidth: 1920,
            virtualHeight: 1080);

        Assert.Equal(1690, left);
        Assert.Equal(0, top);
    }
}
