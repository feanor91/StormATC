using StormATC.Domain;
using StormATC.Domain.Airports;
using StormATC.Domain.Phraseology;
using StormATC.Domain.Sessions;
using StormATC.Domain.ValueObjects;

namespace StormATC.Application.Panel;

/// <summary>A frequency the pilot can tune by pressing it in the panel.</summary>
/// <param name="Service">Who answers ("Tour", "ATIS"…).</param>
/// <param name="Frequency">The frequency in MHz.</param>
/// <param name="Remark">What the aerodrome says about it, or empty.</param>
/// <param name="Current">True for the frequency of the controller talking now.</param>
public sealed record PanelTunable(string Service, string Frequency, string Remark, bool Current);

/// <summary>Frequencies that belong together: the departure aerodrome, the arrival, the information service.</summary>
/// <param name="Title">The title of the group.</param>
/// <param name="Frequencies">The frequencies.</param>
public sealed record PanelFrequencyGroup(string Title, IReadOnlyList<PanelTunable> Frequencies);

/// <summary>A flight plan file the pilot can load.</summary>
/// <param name="Id">What the panel sends back to load it.</param>
/// <param name="Name">The file's name.</param>
/// <param name="Detail">The aerodromes and when the file was written.</param>
public sealed record PanelPlanFile(string Id, string Name, string Detail);

/// <summary>The texts of the flight tab.</summary>
/// <param name="Plan">Title of the flight plan part.</param>
/// <param name="NoPlan">Shown while no plan is loaded.</param>
/// <param name="FromSimulator">The button that takes the simulator's plan.</param>
/// <param name="FromSimBrief">The button that takes the latest SimBrief plan.</param>
/// <param name="Files">Title of the list of plan files.</param>
/// <param name="NoFiles">Shown when there is no plan file.</param>
/// <param name="Frequencies">Title of the frequencies part.</param>
/// <param name="TuneHint">How to tune.</param>
/// <param name="NoFrequencies">Shown when no frequency is known.</param>
/// <param name="Loading">Shown while a plan is loading.</param>
/// <param name="Tuned">Shown after a frequency was tuned; {0} is the frequency.</param>
/// <param name="Failed">Shown when a request failed.</param>
public sealed record PanelFlightLabels(
    string Plan,
    string NoPlan,
    string FromSimulator,
    string FromSimBrief,
    string Files,
    string NoFiles,
    string Frequencies,
    string TuneHint,
    string NoFrequencies,
    string Loading,
    string Tuned,
    string Failed);

/// <summary>What the flight tab of the panel shows.</summary>
/// <param name="Plan">The plan in use, such as "F-HAST LFPO → LFMN", or empty.</param>
/// <param name="SimBrief">True when a SimBrief user ID is set, so SimBrief can be asked.</param>
/// <param name="Files">The newest plan files.</param>
/// <param name="Groups">The frequencies.</param>
/// <param name="Labels">The texts.</param>
public sealed record PanelFlightDeskState(
    string Plan,
    bool SimBrief,
    IReadOnlyList<PanelPlanFile> Files,
    IReadOnlyList<PanelFrequencyGroup> Groups,
    PanelFlightLabels Labels);

/// <summary>What a request from the flight tab came to.</summary>
/// <param name="Ok">True when it was done.</param>
/// <param name="Message">What to tell the pilot, possibly empty.</param>
public sealed record PanelActionResult(bool Ok, string Message);

/// <summary>Loads a flight plan and tunes the radio on behalf of the in-simulator panel.</summary>
public interface IPanelFlightDesk
{
    /// <summary>What the tab shows now.</summary>
    Task<PanelFlightDeskState> GetAsync(CancellationToken cancellationToken);

    /// <summary>Tunes COM1 to a frequency the pilot pressed.</summary>
    Task<PanelActionResult> TuneAsync(decimal megahertz, CancellationToken cancellationToken);

    /// <summary>Loads a flight plan: <c>simulator</c>, <c>simbrief</c>, or <c>file</c> with the file's id.</summary>
    Task<PanelActionResult> LoadPlanAsync(string source, string? id, CancellationToken cancellationToken);
}

/// <summary>Groups the frequencies the flight can use.</summary>
public static class PanelFrequencies
{
    /// <summary>The texts of the flight tab.</summary>
    public static PanelFlightLabels Labels(bool french) => french
        ? new PanelFlightLabels(
            "Plan de vol",
            "Aucun plan de vol chargé.",
            "Reprendre le plan du simulateur",
            "Importer depuis SimBrief",
            "Fichiers .pln récents",
            "Aucun fichier .pln trouvé (Bureau, Documents, simulateur).",
            "Fréquences",
            "Appuyez sur une fréquence pour régler COM1.",
            "Aucune fréquence connue : chargez un plan de vol.",
            "Chargement…",
            "COM1 réglée sur {0}.",
            "La demande a échoué.")
        : new PanelFlightLabels(
            "Flight plan",
            "No flight plan loaded.",
            "Use the simulator's plan",
            "Import from SimBrief",
            "Recent .pln files",
            "No .pln file found (Desktop, Documents, simulator).",
            "Frequencies",
            "Press a frequency to tune COM1.",
            "No frequency known: load a flight plan.",
            "Loading…",
            "COM1 tuned to {0}.",
            "The request failed.");

    /// <summary>The groups of frequencies for the session: each aerodrome of the plan, then flight information in VFR.</summary>
    /// <param name="session">The current session.</param>
    /// <param name="aerodromes">The departure then the arrival, with what is known of each.</param>
    public static IReadOnlyList<PanelFrequencyGroup> Build(
        AtcSession session,
        IReadOnlyList<(string Icao, AirportData? Airport, VfrAerodromeProfile? Profile)> aerodromes)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(aerodromes);

        bool french = session.Language == PhraseologyLanguage.French;
        var groups = new List<PanelFrequencyGroup>();
        var done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int index = 0; index < aerodromes.Count; index++)
        {
            (string icao, AirportData? airport, VfrAerodromeProfile? profile) = aerodromes[index];
            if (!done.Add(icao))
            {
                continue;
            }

            var listed = new List<PanelTunable>();
            if (airport is not null)
            {
                Add(listed, session, "ATIS", airport.Frequencies.Atis, string.Empty);
                Add(listed, session, french ? "Prévol" : "Clearance", airport.Frequencies.ClearanceDelivery, string.Empty);
                Add(listed, session, french ? "Sol" : "Ground", airport.Frequencies.Ground, string.Empty);
                Add(listed, session, french ? "Tour" : "Tower", airport.Frequencies.Tower, string.Empty);
                Add(listed, session, french ? "Départ" : "Departure", airport.Frequencies.Departure, string.Empty);
                Add(listed, session, french ? "Approche" : "Approach", airport.Frequencies.Approach, string.Empty);
                Add(listed, session, french ? "Centre" : "Center", airport.Frequencies.Center, string.Empty);
            }

            foreach (AerodromeFrequency frequency in profile?.Frequencies ?? [])
            {
                Add(listed, session, frequency.Service, frequency.Frequency, frequency.Remark);
            }

            if (listed.Count > 0)
            {
                string role = index == 0 ? (french ? "Départ" : "Departure") : (french ? "Arrivée" : "Arrival");
                groups.Add(new PanelFrequencyGroup($"{role} {icao}", listed));
            }
        }

        if (session.FlightRules.IsVisual())
        {
            var information = new List<PanelTunable>();
            foreach (FlightInformationSector sector in FlightInformationRegions.All)
            {
                Add(information, session, $"{sector.ServiceName} {sector.Sector}", sector.Frequency, string.Empty);
            }

            groups.Add(new PanelFrequencyGroup(french ? "Information de vol" : "Flight information", information));
        }

        // The controller talking now comes first, when none of the lists above holds its frequency.
        if (session.CurrentFrequency is Frequency current
            && !groups.Any(group => group.Frequencies.Any(item => item.Current)))
        {
            var list = new List<PanelTunable>();
            Add(list, session, french ? "Contrôleur actuel" : "Current controller", current, string.Empty);
            if (list.Count > 0)
            {
                groups.Insert(0, new PanelFrequencyGroup(french ? "En cours" : "Now", list));
            }
        }

        return groups;
    }

    // MSFS radios cover 118 to 137 MHz; the same frequency of the same aerodrome is listed once.
    private static void Add(List<PanelTunable> list, AtcSession session, string service, Frequency? frequency, string remark)
    {
        if (frequency is not Frequency value || value.Megahertz is < 118m or >= 137m
            || list.Any(item => item.Frequency == value.ToDisplay()))
        {
            return;
        }

        bool current = session.CurrentFrequency is Frequency now && now.IsSameChannel(value);
        list.Add(new PanelTunable(service, value.ToDisplay(), remark, current));
    }
}
