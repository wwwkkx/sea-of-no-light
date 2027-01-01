[![Sea of No Light](docs/premiere.jpg)](https://wwwkkx.github.io/sea-of-no-light/)

# Sea of No Light

**A film by AresW** · Science fiction · 05:56 · English · 24 fps

Earth, 2099. A distress call arrives on a beam of light from beyond the Kuiper belt. The serial number belongs to Seven, the last ship on Earth. It has been in storage for thirty years.

**[Watch the film](https://wwwkkx.github.io/sea-of-no-light/)** · [Play in 4K](https://wwwkkx.github.io/sea-of-no-light/#watch/0/2160) · [41-second trailer](https://wwwkkx.github.io/sea-of-no-light/#trailer) · [Download in 4K](https://github.com/wwwkkx/sea-of-no-light/releases/latest) · [Film one-sheet](https://wwwkkx.github.io/sea-of-no-light/press/Sea.of.No.Light.pdf) · [Read the prompts](PROMPTS.md) · [Production notes](MAKING.md)

## Three ways into the work

| | |
| --- | --- |
| [![Launch](docs/stills/above.webp)](https://wwwkkx.github.io/sea-of-no-light/#flight/1438) | **[Follow ignition, frame by frame](https://wwwkkx.github.io/sea-of-no-light/#flight/1438)**<br>Pause at peak vaporisation. Step forward twice to liftoff. Compare water flow, temperature and the load that remains on the supports. |
| [![Seven and Jupiter](docs/stills/jupiter.webp)](https://wwwkkx.github.io/sea-of-no-light/#making/jupiter) | **[Recalculate a gravity assist](https://wwwkkx.github.io/sea-of-no-light/#making/jupiter)**<br>Drag the ship around Jupiter or Uranus. Watch a change in heading turn into a gain in speed relative to the Sun. Switch to the [filmed encounter](https://wwwkkx.github.io/sea-of-no-light/#flight/3794). |
| [![The mouth](docs/stills/gate.webp)](https://wwwkkx.github.io/sea-of-no-light/#studies/21) | **[Compare two exposures](https://wwwkkx.github.io/sea-of-no-light/#studies/21)**<br>Wipe between two images from the same part of the frame. There are 23 studies, from a signal on a desk to the last light from Seven. |

## What is open here

This is the film entry for **12 Days of Astra**. It grew out of SOL, a Unity HDRP Solar System explorer. This repository contains the web screening, the underlying records, a runnable numerical replay, selected original engine and scene code, and the international edit scripts. The full Unity project, source recordings, terrain libraries and uncompressed production caches remain separate.

- [Screening room](docs/) uses plain JavaScript, two HLS renditions and local fonts. All 6,885 frames between the opening and closing titles have an associated record.
- [Independent checks](checks/) use the same C# classes that drove the flight. Browser orbit calculations can be checked against all 974 recorded encounter samples.
- [Engine](engine/Assets/Solar/) includes the [trajectory](engine/Assets/Solar/Launch/LaunchTrajectory.cs), [vehicle](engine/Assets/Solar/Launch/LaunchVehicle.cs), [array response](engine/Assets/Solar/Launch/ArrayResponse.cs), [wormhole](engine/Assets/Solar/Deep/Ellis.cs) and [tidal response](engine/Assets/Solar/Deep/TidalResponse.cs).
- [Production tools](engine/tools/dark/cinema/) include [volumetric flow](engine/tools/dark/cinema/Jet.comp), [mission planning](engine/tools/dark/cinema/signal/route.py), [pressure suit](engine/tools/dark/cinema/signal/pressure_suit.py) and [cabin port](engine/tools/dark/cinema/relay/porthole.py) work.
- [Mastering](production/mastering/) contains the title shaders, caption timings and mix scripts. [Verification](production/verification/) distinguishes the edit master from the public viewing copy.

## Run locally

After downloading or cloning this repository, run the following in its root with Python 3.10 or later.

```sh
python -m http.server 8040 --bind 127.0.0.1 --directory docs
```

Open [localhost:8040](http://127.0.0.1:8040/). Video loads on demand. In the player, **F** opens the flight record, **C** opens the scene index, **M** toggles audio and **,** or **.** steps one frame. Click a chart to seek within its segment. The link icon shares a paused frame and its instruments. Click either timecode in a frame study to inspect that picture. **Escape** returns to the previous view.

### Inspect the calculations

```sh
python checks/flight_record.py --frame 1438
python checks/flight_record.py --check
node checks/encounters.cjs
dotnet run --project checks/replay
```

The first two commands need only Python. The other two use Node.js 18+ and the .NET 8 SDK respectively. See [how to replay all 4,841 supported samples](MAKING.md#run-the-numerical-checks).

## Direction, tools and rights

AresW directed the film using OpenAI Codex, including GPT-6.3 Astra during early development. Read [27 original prompt excerpts and translations](PROMPTS.md), the [entry description](SUBMISSION.md) and [credits](CREDITS.md). The original code is available under the [MIT licence](LICENSE). Film, music, recordings, stills and third-party materials retain their separate rights.
