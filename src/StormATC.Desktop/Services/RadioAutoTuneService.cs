using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StormATC.Application.Abstractions;
using StormATC.Application.Options;
using StormATC.Application.Sessions;
using StormATC.Domain.Aircraft;
using StormATC.Domain.Sessions;
using StormATC.Domain.ValueObjects;

namespace StormATC.Desktop.Services;

/// <summary>
/// Tunes COM1 to the frequency of each new controller while the radio auto-tune is on.
/// </summary>
/// <remarks>
/// It acts when the controller changes, not continuously: a pilot who tunes something else after a hand-off
/// is left alone until the next hand-off. A radio that is already on the frequency, or a flight that
/// transmits on COM2, is not touched.
/// </remarks>
public sealed class RadioAutoTuneService : IRadioAutoTune, IDisposable
{
    private readonly AtcSessionContext _sessionContext;
    private readonly ISimulatorConnector _simulator;
    private readonly UserSettingsService _userSettings;
    private readonly ILogger<RadioAutoTuneService> _logger;
    private readonly object _lock = new();

    private volatile bool _enabled;
    private AircraftState? _latest;
    private Frequency? _lastHandled;

    /// <summary>Creates the service and starts following the session.</summary>
    public RadioAutoTuneService(
        AtcSessionContext sessionContext,
        ISimulatorConnector simulator,
        UserSettingsService userSettings,
        IOptions<ToolbarPanelOptions> options,
        ILogger<RadioAutoTuneService> logger)
    {
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _simulator = simulator ?? throw new ArgumentNullException(nameof(simulator));
        _userSettings = userSettings ?? throw new ArgumentNullException(nameof(userSettings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _enabled = options?.Value.AutoTuneRadio ?? true;
        _lastHandled = sessionContext.CurrentSession.CurrentFrequency;

        _sessionContext.SessionChanged += OnSessionChanged;
        _simulator.AircraftStateChanged += OnAircraftStateChanged;
    }

    /// <inheritdoc />
    public bool Enabled => _enabled;

    /// <inheritdoc />
    public async Task SetEnabledAsync(bool enabled, CancellationToken cancellationToken)
    {
        _enabled = enabled;
        lock (_lock)
        {
            _lastHandled = null;
        }

        await _userSettings
            .SaveAsync(ToolbarPanelOptions.SectionName, nameof(ToolbarPanelOptions.AutoTuneRadio), JsonValue.Create(enabled), cancellationToken)
            .ConfigureAwait(false);

        _logger.LogInformation("The radio auto-tune is {State}.", enabled ? "on" : "off");

        if (enabled)
        {
            await TuneToCurrentControllerAsync().ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _sessionContext.SessionChanged -= OnSessionChanged;
        _simulator.AircraftStateChanged -= OnAircraftStateChanged;
    }

    private void OnAircraftStateChanged(object? sender, AircraftStateChangedEventArgs e) => _latest = e.State;

    private void OnSessionChanged(object? sender, AtcSession session)
    {
        if (!_enabled || session.CurrentFrequency is not Frequency frequency)
        {
            return;
        }

        lock (_lock)
        {
            if (_lastHandled is Frequency handled && handled.IsSameChannel(frequency))
            {
                return;
            }
        }

        _ = TuneToCurrentControllerAsync();
    }

    private async Task TuneToCurrentControllerAsync()
    {
        try
        {
            if (_sessionContext.CurrentSession.CurrentFrequency is not Frequency frequency)
            {
                return;
            }

            AircraftState? aircraft = _latest;
            if (aircraft is { IsUserInAircraft: true } && aircraft.Radio.ActiveTransmitFrequency.IsSameChannel(frequency))
            {
                // Already there, or the pilot is on that frequency through COM2.
                lock (_lock)
                {
                    _lastHandled = frequency;
                }

                return;
            }

            if (await _simulator.TuneCom1Async(frequency, CancellationToken.None).ConfigureAwait(false))
            {
                lock (_lock)
                {
                    _lastHandled = frequency;
                }

                _logger.LogInformation("Auto-tune: COM1 set to {Frequency}.", frequency.ToDisplay());
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or ObjectDisposedException or OperationCanceledException)
        {
            _logger.LogDebug(ex, "Auto-tune could not set COM1.");
        }
    }
}
