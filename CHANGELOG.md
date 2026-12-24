# Changelog

All notable user-visible changes are documented here. StormATC uses semantic versioning for
public releases.

## Unreleased

## 0.33.0 - 2026-12-24

### Added

- **Flight tab in the in-simulator panel**: load a flight plan without leaving the cockpit (the simulator's plan, the recent
  `.pln` files, or SimBrief when a user ID is set), and tune COM1 by pressing a frequency of the departure or arrival
  aerodrome, or of flight information in VFR. The base frequencies of the military tab can be pressed too.

## 0.32.0 - 2026-12-23

### Added

- **Radio auto-tune**: a switch at the bottom of the in-simulator panel (every tab) makes StormATC tune COM1 to each new
  controller as the hand-off happens (Ground, Tower, Departure…). The choice is remembered (`ToolbarPanelOptions.AutoTuneRadio`,
  on by default). It acts only when the controller changes, and leaves the radio alone when it already is on the frequency.

## 0.31.1 - 2026-12-20

### Added

- **Air base profiles read by hand**: Solenzara (LFKS), Orange (LFMO) and Villacoublay (LFPV) get their reporting points,
  circuit and local rules from their visual approach charts; Avord (LFOA), Nancy-Ochey (LFSO) and Luxeuil (LFSX) get the
  local rules of their AD 2 pages.

## 0.31.0 - 2026-11-07

### Added

- **A callsign of your own**: the Flight Plan page has a "Callsign" card. The callsign given there is kept and used for every
  plan from the simulator or from SimBrief, and for the plan in use at once; before, the plans from the simulator always took
  the aircraft's registration (F-HAST). "Use the registration" goes back to the old behaviour.

## 0.30.6 - 2026-11-07

### Fixed

- **Flight plan from the simulator**: a change of the cruise altitude (FL450 to FL230, for instance) was ignored, because
  the plan was taken for the one already in use; the cruise altitude is now compared too. "Import from the simulator" takes
  the last route the panel read again (the EFB's own route can be an old plan).

## 0.30.5 - 2026-11-07

### Fixed

- **Flight plan from the simulator**: the route filed with ATC or sent to the avionics can come back stripped to a few legs
  ("FINAL PROJ") while the EFB holds the whole plan; StormATC then used the stripped one, and "Import from the simulator"
  imported it again. The EFB's route is now used when it has more points between the same aerodromes, and the import button
  takes the EFB's route first. The routes as the simulator gives them are written to the log, to help diagnose a plan that
  does not arrive.

## 0.30.4 - 2026-11-05

### Added

- **Navigation tab: the writing of the map can be enlarged on its own** ("Affichage" > "Texte −" / "Texte +", up to ×4,
  kept between sessions): the street names and labels of the base map no longer shrink as you zoom in, and the names written
  by StormATC (aerodromes, beacons, flight plan, airspaces) grow too.

## 0.30.3 - 2026-11-05

### Changed

- **Navigation tab, made for VR**: the base map is chosen with a button that goes to the next map (a drop-down list cannot be
  used in VR); a new "Affichage" button opens switches for the airspaces, aerodromes, beacons, flight plan, range rings and
  track flown (kept between sessions); the map zooms in much further (down to 0.25 NM) and the aircraft is drawn twice as big.

## 0.30.2 - 2026-11-05

### Fixed

- **Navigation tab: the whole map moves when you zoom or drag it** in the simulator. The in-game browser only repainted the
  part of the canvas under the info lines, so the rest of the map seemed frozen; the canvas is now invalidated after each drawing.

## 0.30.1 - 2026-11-02

### Changed

- **The Navigation tab draws faster**: while a tile is coming, the same place of a coarser tile already there is drawn enlarged
  (never a hole when zooming or moving); the tiles near the middle are asked first, and a ring of tiles around the screen is
  fetched once everything is there, so the next move finds them ready; the redraws caused by the tiles that arrive together are
  grouped; the projection of the airspaces' points is worked out once instead of at every redraw; StormATC downloads up to 16
  tiles at a time over HTTP/2 (6 before).

## 0.30.0 - 2026-11-02

### Added

- **A menu to choose the base map in the Navigation tab** (light grey, streets, relief, CARTO light, CARTO Voyager; the CARTO
  ones are greyed out without a CARTO key). The choice is remembered by the panel; the setting only gives the first one.

### Fixed

- **Base maps could be mixed**: the tiles were asked without saying which map they belonged to, so after a change of map (or while
  the CARTO key was being read) a tile of one map could be kept under another's name. A tile is now asked for a named map
  (`/api/map/tile/{map}/{layer}/{zoom}/{x}/{y}`), kept on disk and in the panel under that name, and a map that cannot be drawn
  (CARTO without its key, unknown name) gives no tile instead of another map's.

## 0.29.2 - 2026-11-02

### Fixed

- **The base map disappeared at some scales on a wide panel**: the panel drew no tile at all when the screen needed more than
  120 of them (a large window at a scale where the tiles are small). It now keeps the same scale with at most 90 tiles per
  layer, using a coarser zoom when needed, and counts the tiles from the width and height of the panel (not its diagonal)
  unless the map is turned. The tile memory is larger so that a wide view does not flush its own tiles.

## 0.29.1 - 2026-11-02

### Changed

- **The panel's Map tab is renamed Navigation** and now comes before the Charts tab (the VAC charts), so the two are not mixed up.

### Fixed

- **The base map (CARTO in particular) did not always show at every scale**: the panel's server answered one request at a time,
  so tiles coming slowly from the internet held up the tiles of the scale the pilot had just zoomed to (and the panel's state).
  Requests are now handled in parallel (six tile downloads at a time), a tile that failed is asked again after a few seconds
  instead of staying blank, and the CARTO key is read as soon as the tab asks for the state.

## 0.29.0 - 2026-11-02

### Changed

- **The panel's Map tab no longer needs NavVFR**: StormATC has its own map system. It draws the flight plan of its session,
  the aircraft the simulator reports, the airspaces (OpenAIP, with your own free key), the aerodromes and the VOR/NDB beacons
  (OurAirports) on the base map of your choice (light grey, CARTO, relief or streets), with the look of NavVFR's map. StormATC
  downloads and keeps the data and the tiles itself (`map` and `map-tiles` folders), so the tab also works offline once seen.
  New settings card *Map* (base map, OpenAIP key, CARTO key). The relay to NavVFR (`ToolbarPanel:NavVfrPort`) is removed.

## 0.28.7 - 2026-11-01

### Added

- **More French notes**: `fr.notes` goes from 3 418 to 4 417 filled notes out of 5 165 (86 %). The French is now read at the
  height of the English note on the page (the two columns are side by side), instead of being paired sentence by sentence;
  a note is refused when the French found does not end like a sentence, starts in lower case, is much longer or shorter, or
  shares no number or code with the English. The 748 notes still empty are mostly notes the English reader had cut or merged
  badly (table lines, sentence tails), which have no clean French twin.

## 0.28.6 - 2026-11-01

### Added

- **French of the structured procedures**: the 23 profiles that have `circuit`, `withAts` or `withoutAts` (the 16 read by hand
  before and the 7 large aerodromes) now carry their French in `fr.circuit`, `fr.withAts` and `fr.withoutAts`: same tree as
  the English, text values only, identifiers (points, runways) repeated unchanged. Written from the French column of the chart
  where it was read, translated from the English otherwise. A test checks that nothing in `fr` lacks its English twin.

## 0.28.5 - 2026-11-01

### Fixed

- **Spoken names of the reporting points with a digit** (N1, W2, HA3...): the digit was left out ("Whisky" for W1), so the
  controller said the same name for W1 and W2. 47 points now say it in full ("Whisky un", "Whiskey one") in both languages.
  A test checks that every letter and digit of a point is spoken.

## 0.28.4 - 2026-11-01

### Changed

- **Reporting points are in French only**: in every VFR profile the `location` of a point is now the name printed in the
  French column of the chart (copied, not translated), and its `purpose` is written in French; `fr.reportingPoints` is
  gone since the point itself carries the French. A point whose French name could not be read has no `location` (10
  points). `spoken.en`, the name the English phraseology says over the radio, is kept. A test fails when a point name or
  purpose contains common English words.

## 0.28.3 - 2026-11-01

### Fixed

- **French text of the VFR profiles (`fr`)**: accents on capitals the charts print without them ("Equipement", "Eviter",
  "Echangeur", "Etat", "Ecole"...) and a few typos of the charts ("reservée", "aeroport", "entrainement"), a space before ";"
  and none before "," or ".", the leftovers of the reader's list handling ("tonnes,; les", "NW.; Circulation", "05/23 :;"),
  headings glued in front of notes ("COGNAC CHATEAUBERNARD Consignes particulières / ..."), "sur- Mer". Notes that were only
  a sentence tail or an introduction whose list was lost are left empty (their English twin stays).

## 0.28.2 - 2026-11-01

## 0.28.1 - 2026-11-01

### Removed

- **"Start at a parking stand" and "Start cold and dark"** (Settings > "Start of the flight"): both options, the code that
  moved the aircraft to a stand and switched its systems off at the start of a flight, and the part of the simulator
  connector behind them are gone. The simulator does this itself.

### Fixed

- French wording: "scripté" and "managée" (anglicisms) replaced by "simulé", "programmé" and "SimConnect .NET" in the
  interface and the French README.

## 0.28.0 - 2026-11-01

### Added

- **French text in the VFR profiles**: 276 profiles now carry a `fr` object with the French column of the chart, copied as
  printed (never translated): `fr.notes` keeps the indices of `notes` (an empty string where the French twin could not be
  paired with certainty, 3454 of 5082 notes are filled) and `fr.reportingPoints` gives the French name of 180 points. The
  French of the structured procedures (`circuit`, `withAts`, `withoutAts`) and of the points' purposes is not recorded yet.

## 0.27.1 - 2026-11-01

### Changed

- **The Map tab now shows NavVFR's own base map**: the same tiles as NavVFR (light grey, CARTO, relief or streets, whichever
  NavVFR displays), and the same look for airspaces (coloured outline, inner band, hatching for restricted areas, name and
  limits along the side), route (white casing, red line, numbered markers) and aerodromes. The tiles come through NavVFR
  (which downloads and keeps them), then StormATC; the simulator downloads nothing itself.

## 0.27.0 - 2026-11-01

### Changed

- **Structured VFR procedures for seven large aerodromes** (Marseille Provence, Lyon-Saint-Exupéry, Bordeaux-Mérignac,
  Strasbourg-Entzheim, Nantes Atlantique, Montpellier-Méditerranée, Ajaccio Napoléon Bonaparte): arrivals by entry point with
  the altitudes and frequencies of the chart's tables, departures, transits, special VFR, night VFR, radio failure and
  training-flight restrictions are now structured (`withAts`, `circuit`) instead of flattened table text in the notes. Read by hand from
  the English column of the text pages; what the chart only draws is not recorded. Montpellier now has its preferred
  runway (QFU 303, as the chart states).

## 0.26.0 - 2026-11-01

### Added

- **A Map tab in the in-simulator panel**: the route drawn in NavVFR, the airspaces around (those at your altitude are
  highlighted, with their limits), the aerodromes and your aircraft, followed in real time with its track. It tells which
  airspaces you are in and the next point of the route with its distance and time. Zoom, drag, "Follow", "North up" /
  "Track up" and "Route" (fit the whole route) buttons. The data comes from NavVFR, which now shares it on a local port
  (47731, loopback only); StormATC relays it to the panel. The map is drawn without any tile, so nothing is downloaded
  from the simulator. NavVFR must be running (the tab says so otherwise).

## 0.25.0 - 2026-11-01

## 0.24.0 - 2026-11-01

## 0.23.1 - 2026-10-30

### Fixed

- **The ATIS of the weather card always names a runway**: when the simulator cannot say which runways an aerodrome has (from its
  menus), the runways printed on the VAC chart are used: the one most into the wind (the METAR wind is turned from true to
  magnetic), or the preferred direction when the wind is light or not reported. Only the 36 profiles with no runway on
  their chart still say the runway is unavailable.

## 0.23.0 - 2026-10-30

### Added

- **Frequencies from the VAC base on the weather card**: type only an ICAO code and the ATIS frequency is filled in when the
  chart prints one (52 aerodromes of the 426 in the base), and the aerodrome's frequencies are listed under its weather. Type
  only a frequency and StormATC finds the aerodrome and the service that uses it; a frequency several aerodromes share (an
  air-to-air one) says so and asks for the ICAO code.

## 0.22.0 - 2026-10-30

### Added

- **Weather and ATIS of any aerodrome, from the simulator's menus**: a new card on the Radio page. Type an ICAO code (and,
  if you want, the ATIS frequency) and StormATC fetches the real METAR from aviationweather.gov, shows it as published and
  decoded line by line (wind, visibility, weather, clouds, temperature, QNH, trend) in English or French, and can read out
  the ATIS made from it. It needs neither the aircraft nor a flight plan. Only the ICAO code is sent, and only when you
  click. The weather is the real one, so it can differ from the simulator's own weather once the flight has begun. The
  departure aerodrome is filled in when a flight plan is loaded.

## 0.21.2 - 2026-10-27

## 0.21.1 - 2026-10-27

### Fixed

- **Traffic chatter in the simulator's menus**: the simulator sends no more data in its menus, so the last frame kept saying
  the pilot was in the aircraft. StormATC now takes the "menus" signal at once when the simulator stops running a flight,
  reads the camera state (world map, hangar, menu, cinematics, replay), and treats data older than fifteen seconds as
  silence. Speech already queued is also dropped if the pilot is no longer in the aircraft or the radio has lost power.
- **Traffic chatter on the wrong frequency**: the chatter is now heard only from the aircraft the tuned frequency works.
  A flight information frequency (Paris/Marseille Information) hears the airborne traffic of its sector; the Approach,
  Departure and Centre frequencies of the departure and destination aerodromes hear the airborne traffic within 40 nm of
  them; their Ground, Tower and Delivery hear the surface traffic within 5 nm. Any other frequency hears nobody. The
  old rule that kept the aerodrome's own frequencies silent is replaced by this one.

## 0.21.0 - 2026-10-27

### Added

- **Close StormATC when MSFS stops**: a second box under "Start with MSFS" in Settings. StormATC closes about twenty
  seconds after MSFS 2024 has stopped, only once it has seen MSFS running (a StormATC opened on its own stays open), and
  not if MSFS comes back within those twenty seconds.

## 0.20.0 - 2026-10-27

### Added

- **Start StormATC with MSFS**: a box in Settings (Live integrations, "Start with MSFS") that adds StormATC to the
  `EXE.xml` file(s) of MSFS 2024 (Microsoft Store and Steam locations), and removes it when unticked. The entries of other
  add-ons are not touched and a `.stormatc-backup` copy is kept the first time a file is changed. The entry follows the
  program if it is moved.

## 0.19.0 - 2026-10-25

### Added

- **A direct or a new route is refused when it cannot be given**: for flow control, when the arrival is saturated (a hold
  is ordered, or three aircraft fly the circuit of the destination), and when the path to the fix crosses an active
  military area or a weather area at the level of the flight.
- **The controller turns a flight away from a military area or bad weather by himself**: a heading to avoid the area
  (to be read back), then "resume own navigation" once past it. The areas come from the optional file
  `hazard-areas.json` in the application data folder (see `docs/hazard-areas.md`); without it nothing changes. The
  direct the controller gives by himself is not given through an area either.
- **Parallel offset** ("demande un décalage de deux nautiques à droite"): approved up to twenty miles to an instrument
  flight in the cruise; "de retour sur la route" ends it.
- **CPDLC failure** ("panne CPDLC", "confirmez par phonie"): the controller takes note and continues by voice.
- **Radar sequence**: Approach tells an arrival its number for the approach ("numéro deux pour l'approche, attendez-vous
  à des vecteurs radar") when other arrivals are closer to the destination.

## 0.18.0 - 2026-10-25

### Added

- **The radar controller gives instructions by himself** to an IFR flight (Departure, Centre, Approach), each once in a
  flight and each to be read back (a readback that is wrong is corrected; one that is not given never blocks the flight):
  - a **speed** on the way in: reduce to 220 knots inside 35 nm of the destination when above 250, then to 180 inside
    18 nm when above 215;
  - a **hold**, from Approach inside 30 nm when two or more aircraft are in the circuit of the destination, over the
    route fix nearest the destination (or at the present position); it ends by itself after three minutes ("quittez
    l'attente"), or when the pilot says he is ready to leave it;
  - a **direct** from the Centre, in the cruise more than 60 nm from the destination, to a fix of the route that is ahead
    and shortens it.

## 0.17.0 - 2026-10-25

### Added

- **Phraseology manual, second part**: a new route, a speed (a number of knots, a Mach number, or free speed), a hold over
  a fix or at the present position and leaving it, RVSM (approved or negative), SELCAL and CPDLC, a tow, a runway
  inspection by a vehicle, a position report, and approaches by name (RNP, VPT, circling/MVL, NDB).
- A VFR arrival call that carries no ATIS letter now gets the aerodrome's conditions first (runway in use, wind, QNH); a
  flight that joins behind other circuit traffic is told its number in the sequence; a takeoff clearance given while a
  heavy aircraft (A380, B747, B777...) is close to the aerodrome carries a wake turbulence caution.

### Fixed

- The French rules for "demande" matched "demande" but never "demandons": "demandons un suivi", "demandons le break",
  "demandons un marsa"... were not recognised through those rules. They now are.

## 0.16.0 - 2026-10-25

### Added

- **More of the phraseology manual**, from the analysis of phraseo.aeronautique.xyz (see docs/analyse-phraseo.md):
  backtracking a runway ("remontée de piste"), the exact time, ident, "parlez plus lentement" (the controller repeats the
  last call slowly), cancelling IFR in flight, special VFR (refused under 1500 m of visibility), a transit across an
  aerodrome's zone (altitude and QNH, then "reçu, poursuivez" overhead), a 360 (to the left or the right), extending the
  downwind, closing the flight plan, ready for an immediate departure ("prêt immédiat": cleared for an immediate
  takeoff), and the answers to a traffic information ("je surveille", "trafic en vue", "pas de contact visuel").
- **Traffic information**: a controller who works a flight in the air (flight information, departure, centre, approach)
  tells an IFR flight or a followed VFR flight about traffic within 6 nm and 1000 ft: clock position, distance and
  relative altitude, at most once in three minutes.

## 0.15.1 - 2026-10-25

### Fixed

- The callsign is recognised from its last letters: "Alpha Sierra Tango" or "Sierra Tango" for F-HAST, and a few
  common speech-recognition spellings of "Sierra" ("cira", "sira"). Before, only the full registration or its first letter
  and last two were understood, and anything else made the controller ask to say again.
- A readback that leaves the callsign out is accepted when the rest is right (only the strict realism asks for it), and a
  taxi readback that gets the route wrong or only in part is accepted when the hold-short instruction is right.
- The language model that helps understand a call was given 400 tokens, and a reasoning model spent them all thinking and
  answered nothing: it now gets 1500 and is asked to reason briefly, so a request outside the usual phrases is understood
  instead of answered with "say again".

## 0.15.0 - 2026-10-25

### Added

- **VFR flight following** ("suivi VFR"). A VFR flight in the air that tunes a flight information frequency is followed by
  that service: "Paris Information, F-HAST, VFR de Lognes vers Pontoise, demande de suivi" is answered with the service's
  name and a transponder code. The service passes the flight to the next sector when it crosses a limit
  (Paris Nord 125.700, Sud 126.100, Ouest 129.625; Marseille Nord 124.500, Sud 120.550, the frequencies of the French AIP,
  GEN 3.4), lets it go when it leaves the area covered (the AIP publishes no flight information frequency for the west and
  the south-west), and hands it to the destination's approach or tower 15 nm before it. The limits of the sectors are an
  approximation: the AIP draws them on a chart.

## 0.14.3 - 2026-10-25

## 0.14.2 - 2026-10-25

### Fixed

- The traffic chatter and the departure ATIS stay silent while the aircraft's radio has no power (battery or avionics off,
  as after "Start cold and dark").
- "Start at the parking" and "Cold and dark" never ran: they waited for the simulator to announce a loaded flight, which
  MSFS 2024 does not do. They now act when the simulator goes from its menus to the cockpit, wait for a flight plan whose
  departure is where the aircraft stands, and write each decision to the log.

## 0.14.1 - 2026-10-25

### Fixed

- StormATC no longer speaks while the simulator is in its menus (loading a flight, the world map, the main menu): the
  controller's own calls (handoffs, warnings) and the background traffic chatter wait until you are in the aircraft.

## 0.14.0 - 2026-10-25

### Added

- **Start at the parking / cold and dark** (Settings > Live integrations > "Start of the flight"), two options, off by
  default. When MSFS loads a flight that starts at the holding point or on the runway, StormATC can move the aircraft to a
  free parking stand of the departure aerodrome (facing the way the stand points; a gate for an airliner, a ramp for a
  light aircraft, a military apron on a military base) and/or shut it down (engines, battery, avionics and lights off,
  parking brake set). They only act on a flight just loaded, with the aircraft on the ground and at rest within 5 nm of the
  departure of the flight plan. Best effort: aircraft with their own systems may ignore part of the shutdown.

## 0.13.0 - 2026-10-25

### Added

- **Suggested reply** in the panel: under the conversation of the Dialogue tab, what you have to say next (the readback
  still required, or an example of the next call), in the radio language. It is an option, on by default: Settings >
  Voice & PTT > In-simulator panel > "Show what to say in the panel's dialogue".

### Fixed

- The panel's chart buttons showed empty boxes instead of arrows (the simulator's browser lacks those characters):
  "< Cartes", "< Précédente", "Suivante >".
- When the aircraft's registration changes in the simulator (a new registration picked), a callsign that was the old
  registration follows it. A callsign that is not the registration (an airline's, SimBrief's) is left alone. If the panel
  title still shows the old registration, the simulator has not applied the new one yet.

## 0.12.2 - 2026-10-23

### Changed

- A local VFR flight started at a military base now starts in CAM V instead of civil VFR.

## 0.12.1 - 2026-10-23

### Changed

- A flight plan imported from the simulator's planner to or from a **military base** (a profile of a base) now starts in
  **CAM V** (VFR plan) or **CAM I** (IFR plan) instead of VFR or IFR. The planner offers a "military" flight type but
  does not pass it on (the MSFS route has only VFR or IFR), so the base is what tells StormATC. For any other plan, pick
  the regime on the Flight Plan page or on the radio.
- Importing the same plan again no longer undoes a CAM regime the pilot chose.

## 0.12.0 - 2026-10-23

### Added

- **Tactical picture** for a CAM T flight: "demande la situation" (or "situation", "picture", "bogey dope") gives the
  three nearest airborne contacts of the simulator's traffic as bearing (magnetic), range, altitude and aspect (hot,
  flank, cold). In CAM T the traffic is read out to 150 NM instead of 20 km, and the log says every 30 seconds how many
  aircraft the simulator reports, to check that the targets a tablet generates are seen. Needs "Enable live traffic
  awareness". StormATC names no side and gives no clearance to engage.
- A CAM T flight now follows the frequency it has tuned, like a VFR flight.

## 0.11.0 - 2026-10-23

### Added

- **CAM T** (Tango, tactique) regime, selectable on the Flight Plan page or asked for on the radio ("demandons CAM
  Tango"): the controller says it is a tactical flight outside the air traffic service and to call to resume CAM V or
  CAM I. The Instruction 1950 does not describe tactical radio procedures, so nothing else is invented.
- **MARSA** for a flight of at least two aircraft: "patrouille de deux, demande MARSA départ piste 29" is approved
  with the initial heading; "demande MARSA approche, trail trois milles" is approved for the runway in use and ends
  at landing. The Military tab of the panel shows it.
- `docs/militaire.md`: the military side explained in French (regimes, QFE, initial and break, PAR, SRA, MARSA, a
  typical flight at Saint-Dizier, what StormATC does and does not do).

### Changed

- The VAC charts have their own tab in Settings instead of sitting among the voice settings.

## 0.10.0 - 2026-10-23

### Added

- PAR and SRA radar approaches for a military flight ("demande PAR piste 29", "demande SRA piste 29"): the controller
  accepts, gives the QFE and says not to acknowledge, then talks the aircraft down from its position against the
  extended centreline: radar contact, "sur l'axe / légèrement à gauche de l'axe, route XXX", "sur la pente /
  au-dessus / sous la pente" and the distance (PAR), or the distance and the recommended altitude (SRA), every 4 to
  8 seconds. The gear check comes at 2 NM (PAR) or 3 NM (SRA). The PAR ends with the landing clearance at 0.9 NM; the
  SRA ends at 2 NM with "annoncez piste en vue ou remise de gaz", and "piste en vue" is answered with the clearance.
  A go-around ends the approach. The height is the radio height above ground; this is a simulation of the
  procedure, not a certified radar.
- A **Military** tab in the MSFS panel, shown in a CAM regime: the regime and the base, the radar approach in
  progress, the base's frequencies that an MSFS radio can tune (118 to 137 MHz), and the military calls by theme
  (taxi, arrival and break, PAR and SRA, regime change).
- Profiles list their frequencies with the service of each (APP, TWR, GND, PAR...).

## 0.9.1 - 2026-10-23

### Changed

- The SIA's VAC charts are not shipped in the installer nor kept in the repository: Settings > VAC charts downloads
  them (all of them into an empty folder), so the installer stays small and the charts are always the current AIRAC
  cycle. Version 0.9.0 was never published.

## 0.9.0 - 2026-10-23

### Added

- Where the data comes from, in the README (English and French): the SIA's charts and AIP data (reusable unaltered,
  with source and date quoted; SIA legal notice) and the list of aerodromes (Wikipedia, CC BY-SA 4.0). The charts are
  not shipped nor in the repository: StormATC downloads them on request, and `Cartes VAC/LISEZ-MOI.txt` says where
  they come from.
- The list of French aerodromes, with a column saying whether the SIA publishes a VAC chart for each, is installed in
  `data/aerodromes-france.csv`.
- Settings > VAC charts: shows the source and AIRAC cycle of the charts and updates them from the SIA
  (**Update the charts from the SIA**, **Download the missing charts**), replacing only the charts that changed; with
  an empty folder it downloads them all. The
  panel's Charts tab shows the same source line. It contacts `www.sia.aviation-civile.gouv.fr` only, on request.

## 0.8.0 - 2026-10-23

### Added

- Military arrival in CAM V, following Instruction 1950 DSAE/DIRCAM: the first call ("demande le break") is
  answered with the runway, the wind and the QFE and "rappelez initiale"; the report at the initial point is
  answered "correct, numero un, rappelez dernier virage, train sorti verrouille" (a wrong QFE is corrected); the
  last turn is cleared to land only once the gear is reported "train sorti verrouille", otherwise the controller says
  "verifiez train sorti verrouille".
- The QFE (the QNH less the elevation of the field) is given in military arrivals and taxi clearances, only when a
  weather source supplies the QNH: it is never invented.

## 0.7.0 - 2026-10-23

### Added

- `scripts/Update-VacCharts.ps1` updates the charts in the Cartes VAC folder from the SIA's current AIRAC cycle,
  replacing a file only when it changed; `-IncludeMissing` also fetches the charts of the list of aerodromes.
- 404 VFR profiles extracted from the text of the VAC charts (services and frequencies, elevation, position,
  runways): StormATC now knows which aerodromes have no air traffic service, and their air-air frequency, all over
  France. Circuit rules and reporting points are drawings and are not extracted.
- Profiles of 11 military bases from the SIA eAIP (Cazaux, Mont-de-Marsan, Solenzara, Orange, Avord, Villacoublay,
  Nancy-Ochey, Luxeuil, Evreux, Landivisiau, Lanveoc): VHF frequencies and runways, CAM V and CAM I regimes.

## 0.6.3 - 2026-10-23

### Fixed

- The Charts tab no longer jumps back to the top of the list every few seconds: the list is rebuilt only when
  its content changes.

## 0.6.2 - 2026-10-23

### Changed

- The Charts tab of the panel, with more than 15 charts, shows the flight's charts, the last five opened and an
  index of letter tiles (by aerodrome name) instead of one long list: no keyboard needed, so it works in VR.

## 0.6.1 - 2026-10-23

### Changed

- The Charts tab of the panel shows the aerodrome's name beside each chart ("AD-2.LFPL – Lognes-Émerainville").

## 0.6.0 - 2026-10-23

### Added

- Military regimes **CAM V** (Victor, à vue) and **CAM I** (India, aux instruments), selectable on the flight plan
  page. CAM V is handled like VFR (no clearance, circuit with the tower) and CAM I like IFR, and the regime is
  kept through the whole flight.
- The pilot can name the regime in a call ("Rafale douze, CAM Victor, demande le roulage") or ask to change it
  ("demande CAM India"): the controller answers "vous êtes maintenant en CAM India".
- The panel's phraseology tab shows the military calls (taxi in CAM Victor, final with gear check "train sorti
  verrouillé", change of regime) when the flight is in a CAM regime.
- VFR profile for Saint-Dizier-Robinson (LFSI), the first military base: VHF frequencies, runways, CTR.
  Initial/break, PAR/SRA guidance, QFE and CAM T are not simulated yet.

## 0.5.0 - 2026-10-22

### Changed

- At an aerodrome whose VFR profile says it has no air traffic service (auto-information, such as Chartres,
  Etampes, Pithiviers or Buno-Bonnevaux), StormATC no longer plays a controller: it says so in the conversation
  when the plan is loaded, answers a call with the air-air frequency to use, and does not invent a tower.

## 0.4.1 - 2026-10-22

### Added

- VFR profile for Chartres-Métropole (LFOR): preferred runway 091, circuit north of the runways, air-air frequency.

## 0.4.0 - 2026-10-22

### Removed

- Reading a chart with a language model (Settings › "VFR profiles from charts", added in 0.3.0): the profiles are
  made by reading each chart by hand and checking it, which is more reliable. A profile placed in
  `%LOCALAPPDATA%\StormATC\vfr-profiles` is still read before the bundled ones. Requests to the language model no
  longer carry images.

## 0.3.2 - 2026-10-22

### Fixed

- A model that fails while it generates ("finish reason: error") is tried again instead of giving up, and a
  chart request to OpenRouter asks for little reasoning, since a model that deliberates first can run out of time
  before it answers. The blank lines some providers send while they work no longer fill the log.

## 0.3.1 - 2026-10-22

### Fixed

- Reading a chart leaves the model room to reason before it answers (12,000 output tokens instead of 4,000),
  and an empty answer now says why (the finish reason) and is logged with the start of the reply.

## 0.3.0 - 2026-10-22

## 0.2.2 - 2026-10-22

### Fixed

- COM1 is tuned to the ATIS again until it holds: the simulator sets the radios while it brings the aircraft
  up, so the first tuning after the pilot got into the aircraft was overwritten.

## 0.2.1 - 2026-10-22

### Added

- **Read a chart with a language model.** Settings › "VFR profiles from charts": StormATC draws the pages of a
  chart in the charts folder, sends them to the pilot's own provider (a model that reads images: OpenAI,
  OpenRouter, Groq or Anthropic), checks the strict JSON answer, and shows each fact with the words of the
  chart it was read from. The pilot keeps the facts that are right (what the model was unsure of, and the
  circuit side, start unticked) and the profile is saved in `%LOCALAPPDATA%\StormATC\vfr-profiles`, which
  is read before the bundled profiles. The model never decides anything for the ATC engine. Requests can
  now carry images.
- VFR profiles for Melun-Villaroche, Paris Saclay Versailles (Toussus), Étampes-Mondésir,
  Orléans-Saint-Denis-de-l'Hôtel, Le Puy-Loudes, Pithiviers, Buno-Bonnevaux and Paris-Orly, read from the
  AIP France AD 2 charts (reporting points, circuit height and preferred runway where the chart gives
  them).
- **Charts in the in-simulator panel** (normal and VR): a third tab shows the PDF charts the pilot puts
  in the `Cartes VAC` folder beside the application, one page at a time with zoom and page buttons; the
  charts of the flight plan's departure and destination come first, and the destination's chart opens by
  itself. Pages are drawn by StormATC with
  Windows' own PDF renderer. The Settings page has a button that opens the folder, and the installer
  creates it (and never removes it).

- A French README (`README.fr.md`) next to the English one, and a README that covers the French radio,
  the local voices, the MSFS panel, the EFB module, the installer and the version policy.

## 0.2.0 - 2026-10-20

### Added

- **In-simulator toolbar panel** (works in VR): the ATC dialogue, the phraseology of the current
  phase of flight (with a phase chooser, VFR or IFR), the aircraft's registration as the title, and
  an "I don't like this voice" button, so that the pilot does not have to leave the simulator.
- **A WASM module that reads the EFB's flight plan live.** "Send to ATC" (and to the avionics) in the
  EFB reaches StormATC immediately: aerodromes, runways, VFR or IFR, route, and, for IFR, the SID,
  the STAR and the approach. The missed approach of the planned approach is read from the
  simulator's navigation data and shown on the Flight Plan page. A `.PLN` file can also be loaded.
- **The installer installs everything**: the panel and the module in MSFS's Community folder (Store
  or Steam), and, on request, Whisper, Piper and the French voices, with the settings wired up.
- Download links and PDF guides for the third-party software and voices, from the Settings page.
- IFR clearances say the departure procedure the way a controller does ("PILU two Foxtrot").

- Community governance, conduct, roadmap, support, and contributor onboarding.
- One-command contributor environment validation.
- Responsive GitHub Pages landing site with automatic deployment and social link preview.
- Live surface guidance showing the aircraft's matched stand or taxiway, the complete cleared
  route, remaining distance, next turn, clearance limit, and expected taxiway-sign cues inferred
  from the MSFS scenery graph.
- A continuously repeating spoken departure ATIS generated from the published airport frequency,
  assigned runway, and current simulator weather, with its complete text, information code,
  source, and cached replay shown on the Radio page.

### Changed

- The departure ATIS is read only to a pilot who is in the aircraft: not when StormATC starts without
  the simulator (the scripted aircraft), nor while MSFS is in its menus. When the pilot gets into the
  aircraft on the ground, COM1 is tuned to the ATIS again (the simulator drops that command in its
  menus) and the ATIS is read. The Radio page says it is waiting.

### Fixed

- A plan the simulator announces several times is loaded once (each load reset the session), and the
  EFB's plan wins over the plan file of an earlier flight when StormATC connects.
- The installer could not write to MSFS's Community folder (the Store edition keeps it behind an NTFS
  junction, which Windows' redirection guard blocks).
- Taxi routes now begin at the aircraft's live simulator position even when a stale or unrelated
  stand was assigned earlier. The exact graph path is retained with the clearance for moving
  progress guidance instead of routing from the first facility-array parking position.
- Tuning the automatically selected ATIS frequency now starts an actual StormATC broadcast instead
  of relying on Microsoft Flight Simulator to provide station audio.
- Unchanged ATIS repeats now reuse named in-memory audio without another synthesis request. Runway
  and normalized weather values are compared locally, and the information letter advances only
  after a material operational change; no language model participates.

## 0.1.2 - 2026-07-28

### Added

- A new **Live integrations** settings page for opt-in nearby simulator traffic, FSLTL model
  detection, generated traffic radio, optional language-model wording, optional spoken voices,
  and a hard hourly exchange ceiling.
- Nearby traffic now includes observed heading and vertical speed, and generated controller/pilot
  exchanges are shown on the dashboard with their simulator source.

### Changed

- All traffic scanning, generated traffic radio, recurring language-model requests, and traffic
  speech start disabled. Enabling one does not silently enable the credit-using options beneath it.
- Generated chatter yields to the user's push-to-talk and pauses by default when vPilot, xPilot,
  swift, or PilotEdge is running.

### Fixed

- Missing word/number boundaries in speech transcripts (for example,
  `Runway20Climb7000Squawk2555`) are repaired before display and parsing, so clearance fields
  remain readable and partial readback corrections retain already-confirmed values.
- Taxi readbacks now preserve named surfaces and alphanumeric taxiways, so routes such as
  `via apron, Alfa six` correctly compare as `apron, A6`.
- Strict, Standard, and Relaxed profiles now control transcript/readback tolerance. Standard is
  correction-smart by default: it prefers safe field-specific parsing, retains partial
  confirmations, and reserves “negative” for clearly announced conflicting critical values.
- Settings tabs now wrap cleanly instead of clipping at narrower window widths.
- Live-integration and dashboard status badges keep their intended compact width instead of
  stretching across the card.
- Microphone selection now displays complete Windows Core Audio endpoint names instead of WinMM's
  truncated 31-character product labels.
- Real Microsoft Flight Simulator airports now load their live runways, frequencies, parking
  positions, taxi points, taxiway names, and taxi paths through the SimConnect Facility Data API
  instead of falling back to “detailed taxi routing unavailable”.
- Outbound taxi routing now starts at the parking position closest to the live aircraft when no
  stand was assigned by the flight plan.
- Missing airport lookups are retried after SimConnect becomes available instead of being cached
  for the entire session.
- GSX pushback directions now use aircraft-relative “tail left” and “tail right” instructions
  instead of compass directions.

## 0.1.1 - 2026-07-28

### Added

- Direct, user-selectable language-model support for OpenRouter, OpenAI, Groq, DeepSeek, and
  Anthropic, with a separate encrypted API-key input and model setting for each provider.
- Provider-specific structured-output requests and no-cost credential connection tests against
  official provider endpoints.
- Pushback facing-direction parsing for north, northeast, east, southeast, south, southwest,
  west, and northwest, including explicit controller output such as “pushback approved, face
  west” for GSX users.

### Changed

- Reworked controller prompts around current VATSIM training flows and standard readback-critical
  phraseology.
- Made deterministic phraseology the canonical model reference and aligned the renderer prompt
  with its actual JSON schema, reducing filler, invented details, and unnecessary variation.
- Clarified that a ChatGPT subscription and OpenAI API billing are separate.

### Security

- Pinned OpenAI, Groq, DeepSeek, and Anthropic credentials to their official HTTPS API hosts and
  kept automatic redirects disabled.

## 0.1.0 - 2026-07-27

### Added

- Gate-to-gate deterministic ATC session engine with readback validation.
- Microsoft Flight Simulator connection through SimConnect with an offline mock fallback.
- SimBrief flight-plan import.
- Local typed transmissions and optional Deepgram speech recognition and controller voice.
- Optional OpenRouter intent interpretation and phraseology rendering.
- Keyboard and joystick push-to-talk.
- Voice-training phrase support for accent-aware aviation recognition hints.
- Encrypted Windows DPAPI storage for API keys.
- Windows per-user Setup executable, portable ZIP, checksums, and GitHub release automation.

### Security

- Explicit cloud-service consent, provider endpoint pinning, redirect blocking, and offline mode.
- Credential redaction in logs and diagnostics.
- Repository secret scanning, dependency locking, NuGet auditing, and CI checks.
