using System.IO;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StormATC.Application.Abstractions;
using StormATC.Application.FlightPlanning;
using StormATC.Application.Options;
using StormATC.Application.Panel;
using StormATC.Application.Sessions;
using StormATC.Desktop.ViewModels;
using StormATC.Domain;
using StormATC.Domain.Airports;
using StormATC.Domain.Sessions;
using StormATC.Domain.ValueObjects;

namespace StormATC.Desktop.Services;

/// <summary>Loads flight plans and tunes the radio for the in-simulator panel.</summary>
/// <remarks>
/// The SimBrief import is the Flight Plan page's own command, so the panel and the page do the same thing.
/// The view model is fetched when first needed: it belongs to the UI thread.
/// </remarks>
public sealed class PanelFlightDeskService(
    AtcSessionContext sessionContext,
    ISimulatorConnector simulator,
    SimFlightPlanService simFlightPlan,
    IOptionsMonitor<SimBriefOptions> simBrief,
    IServiceProvider services,
    ILogger<PanelFlightDeskService> logger) : IPanelFlightDesk, IDisposable
{
    private const int MaximumFiles = 6;
    private readonly SemaphoreSlim _loading = new(1, 1);

    /// <inheritdoc />
    public async Task<PanelFlightDeskState> GetAsync(CancellationToken cancellationToken)
    {
        AtcSession session = sessionContext.CurrentSession;
        bool french = session.Language == Domain.Phraseology.PhraseologyLanguage.French;

        var aerodromes = new List<(string, AirportData?, VfrAerodromeProfile?)>();
        if (session.FlightPlan is { } plan)
        {
            foreach (string icao in new[] { plan.DepartureIcao, plan.DestinationIcao })
            {
                aerodromes.Add((
                    icao,
                    await sessionContext.GetAirportAsync(icao, cancellationToken).ConfigureAwait(false),
                    await sessionContext.GetVfrProfileForAsync(icao, cancellationToken).ConfigureAwait(false)));
            }
        }

        return new PanelFlightDeskState(
            session.FlightPlan is { } filed ? $"{filed.Callsign.Original} {filed.DepartureIcao} → {filed.DestinationIcao} ({session.FlightRules.ToLabel()})" : string.Empty,
            !string.IsNullOrWhiteSpace(SimBriefUserId()),
            [.. PlanFiles().Select(file => file.Shown)],
            PanelFrequencies.Build(session, aerodromes),
            PanelFrequencies.Labels(french));
    }

    /// <inheritdoc />
    public async Task<PanelActionResult> TuneAsync(decimal megahertz, CancellationToken cancellationToken)
    {
        if (megahertz is < 118m or >= 137m || !Frequency.TryFromMegahertz(megahertz, out Frequency frequency))
        {
            return new PanelActionResult(false, string.Empty);
        }

        bool tuned = await simulator.TuneCom1Async(frequency, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Panel: COM1 {Result} {Frequency}.", tuned ? "set to" : "could not be set to", frequency.ToDisplay());
        return new PanelActionResult(tuned, string.Empty);
    }

    /// <inheritdoc />
    public async Task<PanelActionResult> LoadPlanAsync(string source, string? id, CancellationToken cancellationToken)
    {
        await _loading.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            logger.LogInformation("Panel: a flight plan was asked for ({Source}).", source);
            switch (source)
            {
                case "simulator":
                    SimFlightPlanImportResult latest = await simFlightPlan.ImportLatestAsync(cancellationToken).ConfigureAwait(false);
                    return new PanelActionResult(latest.Imported, latest.Message);

                case "file":
                    string? path = PlanFiles().FirstOrDefault(file => file.Shown.Id == id).Path;
                    if (path is null)
                    {
                        return new PanelActionResult(false, string.Empty);
                    }

                    SimFlightPlanImportResult chosen = await simFlightPlan.ImportPlnFileAsync(path, cancellationToken).ConfigureAwait(false);
                    return new PanelActionResult(chosen.Imported, chosen.Message);

                case "simbrief" when !string.IsNullOrWhiteSpace(SimBriefUserId()):
                    return await System.Windows.Application.Current.Dispatcher.InvokeAsync(async () =>
                    {
                        FlightPlanViewModel page = services.GetRequiredService<FlightPlanViewModel>();
                        await page.ImportCommand.ExecuteAsync(null);
                        return new PanelActionResult(!page.StatusIsError, page.StatusMessage);
                    }).Task.Unwrap().ConfigureAwait(false);

                default:
                    return new PanelActionResult(false, string.Empty);
            }
        }
        finally
        {
            _loading.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _loading.Dispose();

    // The ID typed in the page is saved to the user settings and read back through the options.
    private string? SimBriefUserId() => simBrief.CurrentValue.UserId;

    private List<(PanelPlanFile Shown, string Path)> PlanFiles()
    {
        var found = new List<(PanelPlanFile, string)>();
        try
        {
            IEnumerable<string> newest = SimFlightPlanLocator.DefaultFolders()
                .Concat(SimFlightPlanLocator.UserFolders())
                .Where(Directory.Exists)
                .SelectMany(folder => Directory.EnumerateFiles(folder, "*.pln", SearchOption.TopDirectoryOnly))
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .Take(MaximumFiles);

            foreach (string path in newest)
            {
                string id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(path)))[..16];
                string route = PlnFlightPlanParser.TryParse(File.ReadAllText(path), out SimFlightPlan? plan)
                    ? $"{plan.DepartureIcao} → {plan.DestinationIcao} · "
                    : string.Empty;
                string written = File.GetLastWriteTime(path).ToString("dd/MM HH:mm", System.Globalization.CultureInfo.InvariantCulture);
                found.Add((new PanelPlanFile(id, Path.GetFileName(path), route + written), path));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogDebug(ex, "The plan files could not be listed.");
        }

        return found;
    }
}
