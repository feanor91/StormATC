namespace StormATC.Application.Abstractions;

/// <summary>
/// The radio auto-tune: when it is on, StormATC tunes COM1 to the frequency of each new controller
/// (the hand-off to Tower, to Departure…) so that the pilot does not have to.
/// </summary>
public interface IRadioAutoTune
{
    /// <summary>True while COM1 follows the controller.</summary>
    bool Enabled { get; }

    /// <summary>Turns the auto-tune on or off, remembers the choice, and tunes COM1 at once when it is turned on.</summary>
    /// <param name="enabled">The new state.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task SetEnabledAsync(bool enabled, CancellationToken cancellationToken);
}
