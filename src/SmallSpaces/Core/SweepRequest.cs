using System.Threading;

namespace SmallSpaces.Core;

/// <summary>
/// One uninstall sweep asked for and not run yet: when the setting is turned on or a save loads. The sweep waits until
/// a run is loaded, and a request made while the setting is off is dropped.
/// </summary>
public sealed class SweepRequest
{
    private int _isAsked;

    /// <summary>Asks for a sweep. Safe from any thread.</summary>
    public void Ask() => Interlocked.Exchange(ref _isAsked, 1);

    public bool IsAsked => Volatile.Read(ref _isAsked) != 0;

    /// <summary>
    /// True once when the sweep should run now. A request waits while no run is loaded, and is dropped while the
    /// setting is off.
    /// </summary>
    public bool Take(bool isOn, bool isRunLoaded)
    {
        if (!IsAsked) return false;

        if (isOn && !isRunLoaded) return false;

        Interlocked.Exchange(ref _isAsked, 0);

        return isOn;
    }
}
