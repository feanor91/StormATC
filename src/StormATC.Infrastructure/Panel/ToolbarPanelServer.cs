using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StormATC.Application.Abstractions;
using StormATC.Application.Charts;
using StormATC.Application.Map;
using StormATC.Application.Options;
using StormATC.Application.Panel;

namespace StormATC.Infrastructure.Panel;

/// <summary>
/// A small web server on the loopback interface that feeds the in-simulator panel.
/// </summary>
/// <remarks>
/// <para>
/// The MSFS toolbar panel is a web page running inside the simulator; it cannot reach StormATC's
/// session directly, so it asks this server for the state a few times a second:
/// <c>GET /api/state</c> returns the conversation and the phraseology for the current stage.
/// </para>
/// <para>
/// The same page is served at <c>/panel</c>, so it can also be opened in a browser or in a VR
/// overlay application. Only the loopback interface is bound, requests whose host is not
/// loopback are refused, and nothing here changes the session: it is read-only.
/// </para>
/// </remarks>
public sealed class ToolbarPanelServer : IHostedService, IDisposable
{
    /// <summary>The address of the one request that changes anything.</summary>
    public const string RejectVoicePath = "/api/voice/reject";

    /// <summary>The address the panel posts the simulator's flight plan routes to.</summary>
    public const string FlightPlanPath = "/api/flightplan";

    /// <summary>Turns the radio auto-tune on or off: <c>POST</c> with <c>on</c> or <c>off</c> as the body.</summary>
    public const string AutoTunePath = "/api/radio/autotune";

    /// <summary>The flight tab: the plan in use, the plan files and the frequencies.</summary>
    public const string FlightDeskPath = "/api/flight";

    /// <summary>Tunes COM1: <c>POST</c> with the frequency in MHz as the body.</summary>
    public const string TunePath = "/api/radio/tune";

    /// <summary>Loads a flight plan: <c>POST</c> with <c>{"source":"simulator|simbrief|file","id":"…"}</c>.</summary>
    public const string LoadPlanPath = "/api/flightplan/load";

    /// <summary>The address of the chart list, and of the pages of each chart under it.</summary>
    public const string ChartsPath = "/api/charts";

    /// <summary>The flight plan route, the aircraft and the base map of the map tab.</summary>
    public const string MapStatePath = "/api/map/state";

    /// <summary>The airspaces, aerodromes and beacons in a rectangle (<c>minLat</c>, <c>minLon</c>, <c>maxLat</c>, <c>maxLon</c>).</summary>
    public const string MapDataPath = "/api/map/data";

    /// <summary>The base map tiles, <c>/api/map/tile/{style}/{layer}/{zoom}/{x}/{y}</c> (without the style: the map of the settings).</summary>
    public const string MapTilePath = "/api/map/tile";

    /// <summary>The largest route accepted, in bytes: a real route is a few kilobytes.</summary>
    private const int MaximumRouteBytes = 512 * 1024;

    /// <summary>The header the panel adds to that request, so a plain web form cannot send it.</summary>
    public const string RequestMarkerHeader = "X-StormATC";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".html"] = "text/html; charset=utf-8",
        [".js"] = "application/javascript; charset=utf-8",
        [".css"] = "text/css; charset=utf-8",
        [".svg"] = "image/svg+xml",
    };

    private readonly IToolbarPanelStateSource _state;
    private readonly ToolbarPanelOptions _options;
    private readonly ILogger<ToolbarPanelServer> _logger;
    private readonly string _panelDirectory;
    private readonly IVoiceRejection? _voices;
    private readonly IRadioAutoTune? _autoTune;
    private readonly IPanelFlightDesk? _desk;
    private readonly ISimRouteReceiver? _routes;
    private readonly IVacChartLibrary? _charts;
    private readonly IMapService? _map;
    private HttpListener? _listener;
    private CancellationTokenSource? _stopping;
    private Task? _loop;

    /// <summary>Creates the server.</summary>
    /// <param name="state">Where the panel's state comes from.</param>
    /// <param name="options">The port and whether the server runs.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="panelDirectory">The folder holding the panel's page, script and style.</param>
    /// <param name="voices">Sets the last controller voice aside; null when there is nothing to judge.</param>
    /// <param name="routes">Receives the flight plans the panel reads in the simulator; null when unused.</param>
    /// <param name="charts">The charts the pilot put in the charts folder; null when the panel shows none.</param>
    /// <param name="map">The map of the map tab (flight plan, aircraft, airspaces, tiles); null when the panel has none.</param>
    /// <param name="autoTune">The radio auto-tune switch; null when the panel has none.</param>
    /// <param name="desk">Loads flight plans and tunes the radio for the flight tab; null when the panel has none.</param>
    public ToolbarPanelServer(
        IToolbarPanelStateSource state,
        IOptions<ToolbarPanelOptions> options,
        ILogger<ToolbarPanelServer> logger,
        string panelDirectory,
        IVoiceRejection? voices = null,
        ISimRouteReceiver? routes = null,
        IVacChartLibrary? charts = null,
        IMapService? map = null,
        IRadioAutoTune? autoTune = null,
        IPanelFlightDesk? desk = null)
    {
        _desk = desk;
        _autoTune = autoTune;
        _map = map;
        _charts = charts;
        _voices = voices;
        _routes = routes;
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _panelDirectory = panelDirectory ?? throw new ArgumentNullException(nameof(panelDirectory));
    }

    /// <summary>The address the panel is served at once the server has started.</summary>
    public Uri? Address { get; private set; }

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("The toolbar panel server is disabled.");
            return Task.CompletedTask;
        }

        var prefix = new Uri(
            string.Create(CultureInfo.InvariantCulture, $"http://127.0.0.1:{_options.Port}/"));

        var listener = new HttpListener();
        listener.Prefixes.Add(prefix.AbsoluteUri);

        try
        {
            listener.Start();
        }
        catch (HttpListenerException ex)
        {
            // A busy port or a refused registration must not stop StormATC: the panel is optional.
            _logger.LogWarning(
                ex,
                "The toolbar panel server could not listen on {Address}; the in-simulator panel will not be available.",
                prefix);
            listener.Close();
            return Task.CompletedTask;
        }

        // The charts folder is made so that the pilot can see where to put the charts.
        _charts?.EnsureDirectory();

        _listener = listener;
        _stopping = new CancellationTokenSource();
        Address = prefix;
        _loop = Task.Run(() => ServeAsync(listener, _stopping.Token), CancellationToken.None);
        _logger.LogInformation("The toolbar panel is served at {Address}panel.", prefix);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_listener is null)
        {
            return;
        }

        await _stopping!.CancelAsync().ConfigureAwait(false);
        _listener.Close();

        if (_loop is not null)
        {
            await Task.WhenAny(_loop, Task.Delay(TimeSpan.FromSeconds(2), cancellationToken)).ConfigureAwait(false);
        }

        _listener = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _stopping?.Dispose();
        ((IDisposable?)_listener)?.Dispose();
    }

    private async Task ServeAsync(HttpListener listener, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync().ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                return;
            }

            // One request does not wait for another: the map's tiles come from the internet and a slow one must not hold
            // up the state of the panel or the tiles of the scale the pilot has just zoomed to.
            _ = Task.Run(() => HandleSafelyAsync(context, cancellationToken), CancellationToken.None);
        }
    }

    private async Task HandleSafelyAsync(HttpListenerContext context, CancellationToken cancellationToken)
    {
        try
        {
            await HandleAsync(context, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpListenerException or IOException or InvalidOperationException or ObjectDisposedException
            or OperationCanceledException)
        {
            // The panel closed the connection mid-reply; it will ask again.
            _logger.LogDebug(ex, "A toolbar panel request failed.");
        }
    }

    private async Task HandleAsync(HttpListenerContext context, CancellationToken cancellationToken)
    {
        HttpListenerResponse response = context.Response;
        try
        {
            // Rebinding protection: a page on another site that resolves its own name to
            // 127.0.0.1 would carry that name in the Host header.
            if (!IsLoopbackHost(context.Request.Url?.Host))
            {
                response.StatusCode = (int)HttpStatusCode.Forbidden;
                return;
            }

            response.Headers["Access-Control-Allow-Origin"] = "*";
            response.Headers["Cache-Control"] = "no-store";

            string method = context.Request.HttpMethod;
            string path = context.Request.Url!.AbsolutePath.TrimEnd('/');

            if (method == "OPTIONS")
            {
                // Named rather than "*": the simulator's embedded browser may not honour the wildcard.
                response.Headers["Access-Control-Allow-Methods"] = "GET, POST, OPTIONS";
                response.Headers["Access-Control-Allow-Headers"] = RequestMarkerHeader + ", Content-Type";
                response.Headers["Access-Control-Max-Age"] = "600";
                response.StatusCode = (int)HttpStatusCode.NoContent;
                return;
            }

            if (method == "POST" && path == RejectVoicePath)
            {
                await RejectVoiceAsync(context, cancellationToken).ConfigureAwait(false);
                return;
            }

            if (method == "POST" && path == AutoTunePath)
            {
                await SetAutoTuneAsync(context, cancellationToken).ConfigureAwait(false);
                return;
            }

            if (method == "POST" && path is TunePath or LoadPlanPath)
            {
                await ServeDeskActionAsync(context, path, cancellationToken).ConfigureAwait(false);
                return;
            }

            if (method == "POST" && path == FlightPlanPath)
            {
                await ReceiveRouteAsync(context, cancellationToken).ConfigureAwait(false);
                return;
            }

            if (method is not ("GET" or "HEAD"))
            {
                response.StatusCode = (int)HttpStatusCode.MethodNotAllowed;
                return;
            }

            if (path == ChartsPath || path.StartsWith(ChartsPath + "/", StringComparison.Ordinal))
            {
                await ServeChartsAsync(context, path, cancellationToken).ConfigureAwait(false);
                return;
            }

            if (path.StartsWith(MapTilePath + "/", StringComparison.Ordinal))
            {
                await ServeMapTileAsync(context, path, cancellationToken).ConfigureAwait(false);
                return;
            }

            if (path is MapStatePath or MapDataPath)
            {
                await ServeMapAsync(context, path, cancellationToken).ConfigureAwait(false);
                return;
            }

            switch (path)
            {
                case FlightDeskPath when _desk is not null:
                    await WriteAsync(
                        response,
                        "application/json; charset=utf-8",
                        JsonSerializer.SerializeToUtf8Bytes(await _desk.GetAsync(cancellationToken).ConfigureAwait(false), Json),
                        cancellationToken).ConfigureAwait(false);
                    return;

                case "/api/state":
                    await WriteAsync(
                        response,
                        "application/json; charset=utf-8",
                        JsonSerializer.SerializeToUtf8Bytes(_state.Current(), Json),
                        cancellationToken).ConfigureAwait(false);
                    return;

                case "" or "/panel":
                    await WriteFileAsync(response, "standalone.html", cancellationToken).ConfigureAwait(false);
                    return;
            }

            const string filePrefix = "/panel/";
            if (path.StartsWith(filePrefix, StringComparison.Ordinal))
            {
                await WriteFileAsync(response, path[filePrefix.Length..], cancellationToken).ConfigureAwait(false);
                return;
            }

            response.StatusCode = (int)HttpStatusCode.NotFound;
        }
        finally
        {
            response.Close();
        }
    }

    /// <summary>
    /// The charts: <c>/api/charts</c> lists them, <c>/api/charts/{id}</c> tells the page count of one,
    /// and <c>/api/charts/{id}/{page}.png?w={pixels}</c> draws a page. A chart is asked for by its
    /// listed name; nothing in a request names a path.
    /// </summary>
    private async Task ServeChartsAsync(HttpListenerContext context, string path, CancellationToken cancellationToken)
    {
        HttpListenerResponse response = context.Response;
        if (_charts is null)
        {
            response.StatusCode = (int)HttpStatusCode.NotFound;
            return;
        }

        string[] parts = path.Length > ChartsPath.Length
            ? path[(ChartsPath.Length + 1)..].Split('/')
            : [];

        if (parts.Length == 0)
        {
            await WriteAsync(
                response,
                "application/json; charset=utf-8",
                JsonSerializer.SerializeToUtf8Bytes(
                    new { directory = _charts.Directory, source = _charts.Source?.Text, charts = _charts.List() }, Json),
                cancellationToken).ConfigureAwait(false);
            return;
        }

        string id = Uri.UnescapeDataString(parts[0]);
        VacChart? chart = _charts.List().FirstOrDefault(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        if (chart is null || parts.Length > 2)
        {
            response.StatusCode = (int)HttpStatusCode.NotFound;
            return;
        }

        if (parts.Length == 1)
        {
            int? pages = await _charts.GetPageCountAsync(chart.Id, cancellationToken).ConfigureAwait(false);
            if (pages is null)
            {
                response.StatusCode = (int)HttpStatusCode.NotFound;
                return;
            }

            await WriteAsync(
                response,
                "application/json; charset=utf-8",
                JsonSerializer.SerializeToUtf8Bytes(new { chart.Id, chart.Name, chart.Icao, pages }, Json),
                cancellationToken).ConfigureAwait(false);
            return;
        }

        string name = parts[1];
        if (!name.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
            || !int.TryParse(name[..^4], NumberStyles.None, CultureInfo.InvariantCulture, out int page))
        {
            response.StatusCode = (int)HttpStatusCode.NotFound;
            return;
        }

        int width = int.TryParse(context.Request.QueryString["w"], NumberStyles.None, CultureInfo.InvariantCulture, out int asked)
            ? asked
            : 1400;
        VacChartPage? drawn = await _charts.RenderPageAsync(chart.Id, page, width, cancellationToken).ConfigureAwait(false);
        if (drawn is null)
        {
            response.StatusCode = (int)HttpStatusCode.NotFound;
            return;
        }

        // A page does not change while the file does not: let the panel keep it for a while.
        response.Headers["Cache-Control"] = "private, max-age=600";
        await WriteAsync(response, "image/png", drawn.Png, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The map tab's state (the flight plan route, the aircraft) and its data (airspaces, aerodromes, beacons).</summary>
    private async Task ServeMapAsync(HttpListenerContext context, string path, CancellationToken cancellationToken)
    {
        HttpListenerResponse response = context.Response;
        if (_map is null)
        {
            response.StatusCode = (int)HttpStatusCode.ServiceUnavailable;
            return;
        }

        byte[] bytes;
        if (path == MapStatePath)
        {
            bytes = JsonSerializer.SerializeToUtf8Bytes(_map.GetState(), Json);
        }
        else
        {
            var query = context.Request.QueryString;
            if (!TryDegrees(query["minLat"], out double minLat) || !TryDegrees(query["minLon"], out double minLon)
                || !TryDegrees(query["maxLat"], out double maxLat) || !TryDegrees(query["maxLon"], out double maxLon)
                || minLat > maxLat || minLon > maxLon)
            {
                response.StatusCode = (int)HttpStatusCode.BadRequest;
                return;
            }

            MapData data = await _map.GetDataAsync(minLat, minLon, maxLat, maxLon, cancellationToken).ConfigureAwait(false);
            bytes = JsonSerializer.SerializeToUtf8Bytes(data, Json);
        }

        await WriteAsync(response, "application/json; charset=utf-8", bytes, cancellationToken).ConfigureAwait(false);
    }

    private async Task ServeMapTileAsync(HttpListenerContext context, string path, CancellationToken cancellationToken)
    {
        HttpListenerResponse response = context.Response;
        string[] parts = path[(MapTilePath.Length + 1)..].Split('/');
        string? style = null;
        if (parts.Length == 5)
        {
            style = parts[0];
            parts = parts[1..];
        }

        if (_map is null
            || parts.Length != 4
            || (style is not null && !MapBaseMaps.Keys.Contains(style))
            || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int layer)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int zoom)
            || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int x)
            || !int.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out int y)
            || zoom > 24)
        {
            response.StatusCode = (int)HttpStatusCode.NotFound;
            return;
        }

        MapTile? tile = await _map.GetTileAsync(style, layer, zoom, x, y, cancellationToken).ConfigureAwait(false);
        if (tile is null)
        {
            response.StatusCode = (int)HttpStatusCode.NotFound;
            return;
        }

        response.Headers["Cache-Control"] = "private, max-age=3600";
        await WriteAsync(response, tile.ContentType, tile.Bytes, cancellationToken).ConfigureAwait(false);
    }

    private static bool TryDegrees(string? text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);

    /// <summary>A button of the flight tab: tune a frequency, or load a flight plan.</summary>
    private async Task ServeDeskActionAsync(HttpListenerContext context, string path, CancellationToken cancellationToken)
    {
        HttpListenerResponse response = context.Response;

        if (!IsFromThePanel(context.Request))
        {
            LogRefused(context.Request);
            response.StatusCode = (int)HttpStatusCode.Forbidden;
            return;
        }

        if (_desk is null || context.Request.ContentLength64 > 256)
        {
            response.StatusCode = (int)HttpStatusCode.NotFound;
            return;
        }

        string body;
        using (var reader = new StreamReader(context.Request.InputStream, System.Text.Encoding.UTF8))
        {
            body = (await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false)).Trim();
        }

        PanelActionResult result;
        if (path == TunePath)
        {
            if (!decimal.TryParse(body.Trim('"'), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal megahertz))
            {
                response.StatusCode = (int)HttpStatusCode.BadRequest;
                return;
            }

            result = await _desk.TuneAsync(megahertz, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            string? source;
            string? id;
            try
            {
                using JsonDocument document = JsonDocument.Parse(body);
                source = document.RootElement.TryGetProperty("source", out JsonElement from) ? from.GetString() : null;
                id = document.RootElement.TryGetProperty("id", out JsonElement which) ? which.GetString() : null;
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException)
            {
                response.StatusCode = (int)HttpStatusCode.BadRequest;
                return;
            }

            result = await _desk.LoadPlanAsync(source ?? string.Empty, id, cancellationToken).ConfigureAwait(false);
        }

        await WriteAsync(
            response,
            "application/json; charset=utf-8",
            JsonSerializer.SerializeToUtf8Bytes(result, Json),
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The panel's radio switch: <c>on</c> or <c>off</c> in the body, answered with the state now.</summary>
    private async Task SetAutoTuneAsync(HttpListenerContext context, CancellationToken cancellationToken)
    {
        HttpListenerResponse response = context.Response;

        if (!IsFromThePanel(context.Request))
        {
            LogRefused(context.Request);
            response.StatusCode = (int)HttpStatusCode.Forbidden;
            return;
        }

        if (_autoTune is null || context.Request.ContentLength64 > 16)
        {
            response.StatusCode = (int)HttpStatusCode.NotFound;
            return;
        }

        string body;
        using (var reader = new StreamReader(context.Request.InputStream, System.Text.Encoding.UTF8))
        {
            body = (await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false)).Trim();
        }

        if (body is not ("on" or "off"))
        {
            response.StatusCode = (int)HttpStatusCode.BadRequest;
            return;
        }

        try
        {
            await _autoTune.SetEnabledAsync(body == "on", cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _logger.LogWarning(ex, "The radio auto-tune choice could not be saved.");
        }

        await WriteAsync(
            response,
            "application/json; charset=utf-8",
            JsonSerializer.SerializeToUtf8Bytes(new { autoTune = _autoTune.Enabled }, Json),
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The one change the panel may ask for: set the last controller voice aside.</summary>
    private async Task RejectVoiceAsync(HttpListenerContext context, CancellationToken cancellationToken)
    {
        HttpListenerResponse response = context.Response;

        if (!IsFromThePanel(context.Request))
        {
            LogRefused(context.Request);
            response.StatusCode = (int)HttpStatusCode.Forbidden;
            return;
        }

        if (_voices is null)
        {
            response.StatusCode = (int)HttpStatusCode.NotFound;
            return;
        }

        VoiceRejectionResult result = await _voices.RejectLastVoiceAsync(cancellationToken).ConfigureAwait(false);
        await WriteAsync(
            response,
            "application/json; charset=utf-8",
            JsonSerializer.SerializeToUtf8Bytes(
                new { outcome = ToWire(result.Outcome), voice = result.Voice },
                Json),
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// A web page on another site could send a request to the loopback address from the pilot's
    /// browser. The simulator's panel sends the marker header, and a page of the web is refused by
    /// its origin.
    /// </summary>
    private static bool IsFromThePanel(HttpListenerRequest request) =>
        request.Headers[RequestMarkerHeader] == "1" && IsTrustedOrigin(request.Headers["Origin"]);

    /// <summary>The flight plan route the panel read in the simulator: <c>{source, initial, route}</c>.</summary>
    private async Task ReceiveRouteAsync(HttpListenerContext context, CancellationToken cancellationToken)
    {
        HttpListenerResponse response = context.Response;

        if (!IsFromThePanel(context.Request))
        {
            LogRefused(context.Request);
            response.StatusCode = (int)HttpStatusCode.Forbidden;
            return;
        }

        if (_routes is null)
        {
            response.StatusCode = (int)HttpStatusCode.NotFound;
            return;
        }

        if (context.Request.ContentLength64 > MaximumRouteBytes)
        {
            response.StatusCode = (int)HttpStatusCode.RequestEntityTooLarge;
            return;
        }

        string source;
        bool initial;
        string route;
        try
        {
            using var reader = new StreamReader(context.Request.InputStream, System.Text.Encoding.UTF8);
            var buffer = new char[MaximumRouteBytes + 1];
            int read = await reader.ReadBlockAsync(buffer, cancellationToken).ConfigureAwait(false);
            if (read > MaximumRouteBytes)
            {
                response.StatusCode = (int)HttpStatusCode.RequestEntityTooLarge;
                return;
            }

            using JsonDocument body = JsonDocument.Parse(new string(buffer, 0, read));
            JsonElement root = body.RootElement;
            source = root.TryGetProperty("source", out JsonElement sourceElement) ? sourceElement.GetString() ?? string.Empty : string.Empty;
            initial = root.TryGetProperty("initial", out JsonElement initialElement) && initialElement.ValueKind == JsonValueKind.True;
            if (!root.TryGetProperty("route", out JsonElement routeElement) || routeElement.ValueKind != JsonValueKind.Object)
            {
                response.StatusCode = (int)HttpStatusCode.BadRequest;
                return;
            }

            route = routeElement.GetRawText();
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            response.StatusCode = (int)HttpStatusCode.BadRequest;
            return;
        }

        if (source is not (SimRouteSources.Atc or SimRouteSources.Avionics or SimRouteSources.Efb or SimRouteSources.Hello))
        {
            response.StatusCode = (int)HttpStatusCode.BadRequest;
            return;
        }

        bool applied = await _routes.ReceiveRouteAsync(source, initial, route, cancellationToken).ConfigureAwait(false);
        await WriteAsync(
            response,
            "application/json; charset=utf-8",
            JsonSerializer.SerializeToUtf8Bytes(new { applied }, Json),
            cancellationToken).ConfigureAwait(false);
    }

    private void LogRefused(HttpListenerRequest request) =>
        _logger.LogInformation(
            "Refused a {Path} request: marker header {Marker}, origin {Origin}.",
            request.Url?.AbsolutePath,
            request.Headers[RequestMarkerHeader] ?? "(none)",
            request.Headers["Origin"] ?? "(none)");

    private static string ToWire(VoiceRejectionOutcome outcome) => outcome switch
    {
        VoiceRejectionOutcome.SetAside => "setAside",
        VoiceRejectionOutcome.NoVoiceYet => "noVoiceYet",
        VoiceRejectionOutcome.ChosenInSettings => "chosenInSettings",
        _ => "failed",
    };

    /// <summary>
    /// Pages of the web are not trusted; the simulator's panel and a page served by this server are.
    /// A request without an origin (a script, the panel's embedded browser) is not a web page.
    /// </summary>
    internal static bool IsTrustedOrigin(string? origin)
    {
        if (string.IsNullOrWhiteSpace(origin))
        {
            return true;
        }

        if (!Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri))
        {
            // "null" and other opaque origins: the simulator's own pages and local files.
            return !origin.StartsWith("http", StringComparison.OrdinalIgnoreCase);
        }

        return uri.Scheme is not ("http" or "https") || IsLoopbackHost(uri.Host);
    }

    private async Task WriteFileAsync(HttpListenerResponse response, string name, CancellationToken cancellationToken)
    {
        // Only a plain file name inside the panel folder: no separators, no parent references.
        string safe = Path.GetFileName(name);
        string file = Path.Combine(_panelDirectory, safe);
        if (safe != name
            || !ContentTypes.TryGetValue(Path.GetExtension(safe), out string? contentType)
            || !File.Exists(file))
        {
            response.StatusCode = (int)HttpStatusCode.NotFound;
            return;
        }

        byte[] bytes = await File.ReadAllBytesAsync(file, cancellationToken).ConfigureAwait(false);
        await WriteAsync(response, contentType, bytes, cancellationToken).ConfigureAwait(false);
    }

    private static async Task WriteAsync(
        HttpListenerResponse response,
        string contentType,
        byte[] bytes,
        CancellationToken cancellationToken)
    {
        response.ContentType = contentType;
        response.ContentLength64 = bytes.Length;
        await response.OutputStream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
    }

    private static bool IsLoopbackHost(string? host) =>
        host is "127.0.0.1" or "localhost" or "[::1]";
}
