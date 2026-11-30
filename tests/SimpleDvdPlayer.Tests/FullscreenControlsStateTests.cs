using System.Drawing;
using Xunit;

namespace SimpleDvdPlayer.Tests;

public sealed class FullscreenControlsStateTests
{
    private readonly FullscreenControlsState _state = new();

    private bool Update(int milliseconds, Point position, bool fullscreen = true,
        bool inside = true, bool active = true, bool interacting = false) =>
        _state.Update(fullscreen, position, inside, active, interacting, TimeSpan.FromMilliseconds(milliseconds));

    [Fact]
    public void FullscreenStartsWithOnlyVideo()
    {
        Assert.False(Update(0, new(100, 100)));
        Assert.False(Update(100, new(100, 100)));
    }

    [Fact]
    public void MouseMovementRevealsControlsAndIdleHidesThem()
    {
        Update(0, new(100, 100));
        Assert.True(Update(100, new(110, 100)));
        Assert.True(Update(2099, new(110, 100)));
        Assert.False(Update(2100, new(110, 100)));
    }

    [Fact]
    public void EachMouseMovementRestartsIdleDelay()
    {
        Update(0, new(100, 100));
        Update(100, new(110, 100));
        Assert.True(Update(2000, new(120, 100)));
        Assert.True(Update(3999, new(120, 100)));
        Assert.False(Update(4000, new(120, 100)));
    }

    [Fact]
    public void MovementOutsidePlayerDoesNotRevealControls()
    {
        Update(0, new(100, 100));
        Assert.False(Update(100, new(900, 900), inside: false));
        Assert.False(Update(200, new(910, 910), inside: false));
    }

    [Fact]
    public void OpenMenusAndDraggingDoNotDisappearMidInteraction()
    {
        Update(0, new(100, 100));
        Update(100, new(110, 100));
        Assert.True(Update(5000, new(110, 100), interacting: true));
        Assert.False(Update(5100, new(110, 100)));
    }

    [Fact]
    public void InactivePlayerDoesNotRevealControls()
    {
        Update(0, new(100, 100));
        Assert.False(Update(100, new(110, 100), active: false));
        Assert.False(Update(200, new(110, 100)));
        Assert.True(Update(300, new(120, 100)));
    }

    [Fact]
    public void LeavingFullscreenAlwaysRestoresControls()
    {
        Update(0, new(100, 100));
        Assert.True(Update(3000, new(100, 100), fullscreen: false));
        Assert.False(Update(4000, new(100, 100)));
    }
}