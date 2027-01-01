# How Seven took flight

[Watch](https://wwwkkx.github.io/sea-of-no-light/) · [Prompt excerpts](PROMPTS.md) · [Acknowledgements](CREDITS.md)

A beam of light reports an emergency aboard a ship that has never left its hangar. We wanted the audience to recognise what the flight team stood to lose without ever seeing a face. We put the first clue on an instrument, let a helmet stand in for its owner and made the camera wait while a small black shape crossed Jupiter.

## Inside the frame

| Sequence | Watch for | Source |
| --- | --- | --- |
| [First contact](https://wwwkkx.github.io/sea-of-no-light/#studies/1) | A recurring interval in a pulse train behind a hanging headset. The signal and the ship’s identity belong to the story. | [Receiver](engine/tools/dark/cinema/relay/receiving.py), [console](engine/tools/dark/cinema/relay/console_controls.py), [headset and handset](engine/tools/dark/cinema/relay/voice_props.py) |
| [Seven](https://wwwkkx.github.io/sea-of-no-light/#studies/3) | The visor picks up the room as the camera moves past an empty suit. | [Pressure suit](engine/tools/dark/cinema/signal/pressure_suit.py), [tailoring](engine/tools/dark/cinema/relay/tailoring.py) |
| [Jinchang](https://wwwkkx.github.io/sea-of-no-light/#flight/1438) | The water and thrust histories begin before release. The plume has a preferred direction because of the trench. | [Mount](engine/Assets/Solar/Launch/LaunchMount.cs), [range solver](engine/Assets/Solar/Launch/RangeSolver.cs), [80 Hz feed](engine/tools/dark/cinema/SteamInlet.cs), [GPU mixture pass](engine/tools/dark/cinema/Jet.comp) |
| [Leaving Earth](https://wwwkkx.github.io/sea-of-no-light/#studies/14) | Four linked panel sections move at hinges. Elastic deformation is superimposed on the drive motion. A later shot looks out through a stack of glass panes. | [Spacecraft](engine/Assets/Solar/Launch/LaunchOdyssey.cs), [elastic model](engine/Assets/Solar/Launch/ArrayResponse.cs), [forward port](engine/tools/dark/cinema/relay/porthole.py) |
| [Double assist](https://wwwkkx.github.io/sea-of-no-light/#making/jupiter) | The asymptotic speed relative to the planet is conserved. The direction changes, which changes the speed relative to the Sun. | [Route solve](engine/tools/dark/cinema/signal/route.py), [parameters](engine/Assets/Solar/Deep/AssistData.cs), [flight evaluator](engine/Assets/Solar/Deep/Flyby.cs), [browser evaluator](docs/orbits.js) |
| [Contact binary](https://wwwkkx.github.io/sea-of-no-light/#studies/19) | The New Horizons shape constrains Arrokoth. The subsequent close passage through a local stream of 4,333 fragments is fictional. It would be misleading to infer the density of the entire Kuiper belt from this scene. | [Shapes](engine/tools/dark/navigation/shapes.py), [small bodies](engine/Assets/Solar/Deep/SmallBodies.cs) |
| [The crossing](https://wwwkkx.github.io/sea-of-no-light/#flight/5323) | A hypothetical Ellis geometry joins two skies. Light can reach the viewer on several paths. We project tidal gradients onto an elastic array. | [Geometry](engine/Assets/Solar/Deep/Ellis.cs), [ray routines](engine/Assets/Solar/Deep/NullRays.hlsl), [structural response](engine/Assets/Solar/Deep/TidalResponse.cs) |
| [Last light](https://wwwkkx.github.io/sea-of-no-light/#flight/6960) | A distant observer receives increasingly redshifted light. The selected black hole has a mass of 100 million Suns and a dimensionless spin of 0.93. | [Infall solver](engine/tools/dark/navigation/infall.py), [emission samples](engine/Assets/Solar/Deep/Plunge.cs), [radiance](engine/Assets/Solar/Deep/Radiance.hlsl) |

## One edit, multiple clocks

The film runs at 24 frames per second. Its zero-based frame index identifies the picture on screen. The clock beside the picture can instead be an instrument period, mission time, a flyby’s offset from closest approach, proper time aboard Seven or the reception time of light. The physical clock can jump at a cut. The viewer never interpolates through such a jump.

| Film frames, inclusive | Duration | Contents |
| --- | --- | --- |
| 0–287 | 12 s | Opening credits |
| 288–7,172 | 286.875 s | 16 segments with one record per frame |
| 7,173–8,552 | 57.5 s | Ten closing cards |

The [record](docs/data/flight.json) contains the clock definition, field names, units and precision for each segment. Each row starts with its clock value. A null entry means that the quantity is outside its valid time range. It is distinct from a measured zero. The browser reads the [same data](docs/data/flight.js) without a separate fetch so the local edition can work from disk.

## Run the numerical checks

Use Python 3.10+, Node.js 18+ and the .NET 8 SDK. Each command runs from the repository root. Python and Node checks have no third-party dependencies. The C# project uses the standard library and compiles the actual production source files linked in [Replay.csproj](checks/replay/Replay.csproj).

```sh
python checks/flight_record.py --check
python checks/flight_record.py --frame 5323
node checks/encounters.cjs
dotnet build checks/replay -c Release
dotnet checks/replay/bin/Release/net8.0/Replay.dll
python checks/flight_record.py --csv | dotnet checks/replay/bin/Release/net8.0/Replay.dll --verify
```

To query a single sample, supply a phase and a clock value in that phase’s units. For example, the following command evaluates the trajectory 8.520833 seconds after liftoff. The five columns are altitude in km, airspeed in m/s, dynamic pressure in kPa, nose skin temperature in °C and flight mass in metric tonnes.

```sh
dotnet checks/replay/bin/Release/net8.0/Replay.dll climb 8.520833
```

[Headless.cs](checks/replay/Headless.cs) supplies the fixed pad location, nozzle geometry and panel dimensions otherwise defined in rendering classes. It links the solver to a console program. The production source snapshots under `engine/` also include scene-specific scripts whose full dependencies are outside this package.

| Check | Scope | Reference result |
| --- | --- | --- |
| Browser consistency | 678 Jupiter frames, 296 Uranus frames, all four fields per sample | Gains of 11.321409 and 2.703069 km/s in the heliocentric frame |
| C# replay | Pad, climb, orbit, departure, both assists, crossing and final tidal response | 4,841 frames, 18,310 scalar comparisons |
| Timeline and image indices | Opening, body, end titles, 13 chapters, 51 shots and cards, 23 frame pairs and 29 event markers | 8,553 frames with 6,885 consecutive body records |

The exported clocks and values have six decimal places. The flyby checks allow 0.00001 km for altitude and 0.000001 in the remaining displayed units. For the other replayed values the tolerance is 0.001 in each column’s units. These limits test consistency with the exported data. They do not estimate error relative to nature.

For Jupiter and Uranus the browser solves the hyperbolic Kepler equation at the time selected. Positions are relative to the planet. The net speed gain compares the incoming and outgoing asymptotic velocity vectors added to the same planet velocity. The diagram covers a longer period than the recorded shots. It displays the planet and curve to scale in the encounter plane with an enlarged spacecraft marker.

The crossing uses a throat radius of 180,000 km. The calculation follows an assumed off-axis path, with elastic response integrated over 4,096 intervals. It measures differential acceleration from the hub toward a wingtip. The plunge instead reports a tip-to-tip difference over 36.126 metres. The replay takes emission radius from the recorded light-path solution and checks tidal difference and static flex. It does not independently trace the final photons. Disc radiation damage and a material failure simulation are outside the model.

## Picture and sound

The international cut keeps the source picture cadence. The middle 4,473 pictures retain their original H.264 video coding payload. The opening and final dialogue and poetry sections account for 2,412 body pictures with a fresh English caption pass. The title sequences are rendered separately with a [procedural limb shader](production/mastering/limb.frag). English captions are burned into the picture. [SRT](docs/captions/Sea.of.No.Light.en.srt) and [WebVTT](docs/captions/Sea.of.No.Light.en.vtt) copies are available for accessibility and editing.

[Master report](production/verification/master.json) and [picture comparison](production/verification/conformity.json) refer to the high-bitrate edit master. The public MP4 is a smaller 3840 × 2160 viewing encode. Its checksum and the web presentation are listed in the [viewing report](production/verification/viewing.json). The web player uses four-second, independent HLS fragments in 720p, 1080p and 2160p. We encoded the 3840 × 2160 rendition directly from the 24 fps international master. All three start with the same two-frame presentation offset. The player establishes the media timeline before seeking to a shot. Choose [Play in 4K](https://wwwkkx.github.io/sea-of-no-light/#watch/0/2160) to request the top rendition, or let Auto adapt to the screen and connection.

The [41-second trailer](https://wwwkkx.github.io/sea-of-no-light/#trailer) cuts from Seven back to the distress call. A break in the supplied recording of *Abyss Pulse* leaves space for the last transmission before ignition. The [eight-second first look](docs/reels/first-look.mp4) on the landing page is silent. Both edits preserve the original shot speed.

The [mastering scripts](production/mastering/) document the actual edit. The inputs include a clean picture master, supplied music, the isolated reading, the original effects mix and licensed title fonts. Those inputs are not distributed. The mastering scripts require FFmpeg with libass and x264, Python, Pillow, NumPy, SciPy, SoundFile and ModernGL. A new copy of the film cannot be generated solely from this repository.

## Scientific limits

The path is an edited story assembled from local solutions. The launch and distant encounter models do not constitute a single validated interplanetary mission. The mixture solver describes downstream flow, not a combustion chamber. The wormhole is speculative. The camera paths, exposure and colour response were chosen for storytelling. [Data and tool credits](CREDITS.md) list the observational sources.
