using SmallSpaces.Core;
using Xunit;

namespace SmallSpaces.Tests;

/// <summary>
/// Uninstall prep sweeps once when it is asked to (the setting turned on, a save loaded), not on a timer. A request
/// made in the main menu has to wait for the run, or turning the setting on before loading would do nothing.
/// </summary>
public class SweepRequestTests
{
    [Fact]
    public void Nothing_runs_until_a_sweep_is_asked_for()
    {
        Assert.False(new SweepRequest().Take(isOn: true, isRunLoaded: true));
    }

    [Fact]
    public void A_request_runs_once()
    {
        var request = new SweepRequest();

        request.Ask();

        Assert.True(request.Take(isOn: true, isRunLoaded: true));
        Assert.False(request.Take(isOn: true, isRunLoaded: true));
        Assert.False(request.IsAsked);
    }

    [Fact]
    public void A_request_waits_for_a_run_to_load()
    {
        var request = new SweepRequest();

        request.Ask();

        Assert.False(request.Take(isOn: true, isRunLoaded: false));
        Assert.True(request.IsAsked);
        Assert.True(request.Take(isOn: true, isRunLoaded: true));
    }

    [Fact]
    public void A_request_is_dropped_when_the_setting_is_off()
    {
        var request = new SweepRequest();

        request.Ask();

        Assert.False(request.Take(isOn: false, isRunLoaded: true));
        Assert.False(request.IsAsked);
        Assert.False(request.Take(isOn: true, isRunLoaded: true));
    }

    [Fact]
    public void Asking_twice_before_the_sweep_still_sweeps_once()
    {
        var request = new SweepRequest();

        request.Ask();
        request.Ask();

        Assert.True(request.Take(isOn: true, isRunLoaded: true));
        Assert.False(request.Take(isOn: true, isRunLoaded: true));
    }
}
