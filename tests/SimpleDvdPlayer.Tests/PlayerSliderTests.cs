using System.Runtime.ExceptionServices;
using System.Windows.Forms;
using Xunit;

namespace SimpleDvdPlayer.Tests;

public sealed class PlayerSliderTests
{
    [Theory]
    [InlineData(Keys.Left, 45)]
    [InlineData(Keys.Right, 55)]
    [InlineData(Keys.Up, 55)]
    [InlineData(Keys.Down, 45)]
    [InlineData(Keys.PageUp, 100)]
    [InlineData(Keys.PageDown, 0)]
    [InlineData(Keys.Home, 0)]
    [InlineData(Keys.End, 100)]
    public void KeyboardChangesSliderValue(Keys key, int expected) => OnUiThread(() =>
    {
        using var slider = new PlayerSlider { Value = 50, SmallChange = 5 };
        slider.ApplyKey(key);
        Assert.Equal(expected, slider.Value);
    });

    [Fact]
    public void ValueIsClampedAndOnlyActualChangesRaiseEvents() => OnUiThread(() =>
    {
        using var slider = new PlayerSlider();
        var changes = 0;
        slider.ValueChanged += (_, _) => changes++;
        slider.Value = 150;
        Assert.Equal(100, slider.Value);
        slider.Value = 100;
        Assert.Equal(1, changes);
        slider.Value = -10;
        Assert.Equal(0, slider.Value);
        Assert.Equal(2, changes);
    });

    [Fact]
    public void RangeChangesKeepCurrentValueValid() => OnUiThread(() =>
    {
        using var slider = new PlayerSlider { Value = 75 };
        slider.Maximum = 50;
        Assert.Equal(50, slider.Value);
        slider.Minimum = 80;
        Assert.Equal(80, slider.Value);
        Assert.Equal(80, slider.Maximum);
    });

    [Fact]
    public void AccessibilityExposesNameRoleAndAdjustableValue() => OnUiThread(() =>
    {
        using var slider = new PlayerSlider { AccessibleName = "Lautst\u00E4rke", Value = 75 };
        Assert.Equal(AccessibleRole.Slider, slider.AccessibilityObject.Role);
        Assert.Equal("Lautst\u00E4rke", slider.AccessibilityObject.Name);
        Assert.Equal("75", slider.AccessibilityObject.Value);
        slider.AccessibilityObject.Value = "85";
        Assert.Equal(85, slider.Value);
    });

    private static void OnUiThread(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception exception) { failure = exception; }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(10)), "The slider UI test did not finish.");
        if (failure is not null) { ExceptionDispatchInfo.Capture(failure).Throw(); }
    }
}