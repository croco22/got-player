namespace SimpleDvdPlayer;

internal sealed class FullscreenControlsState
{
    public static readonly TimeSpan HideDelay = TimeSpan.FromSeconds(2);
    private bool _tracking;
    private bool _hasMoved;
    private Point _lastPosition;
    private TimeSpan _lastMovement;

    public bool Update(bool fullscreen, Point position, bool insidePlayer, bool active,
        bool interacting, TimeSpan elapsed)
    {
        if (!fullscreen)
        {
            _tracking = false;
            _hasMoved = false;
            return true;
        }
        if (!_tracking)
        {
            _tracking = true;
            _lastPosition = position;
            _lastMovement = elapsed;
            _hasMoved = false;
        }
        if (!active)
        {
            _lastPosition = position;
            _hasMoved = false;
            return false;
        }
        if (insidePlayer && position != _lastPosition)
        {
            _hasMoved = true;
            _lastMovement = elapsed;
        }
        _lastPosition = position;
        return interacting || insidePlayer && _hasMoved && elapsed - _lastMovement < HideDelay;
    }
}