# Sea of No Light

**A film by AresW** · International edition

[Screening](https://wwwkkx.github.io/sea-of-no-light/) · [Making of](MAKING.md) · [Prompt record](PROMPTS.md)

## Film

AresW directed the project and reviewed the successive cuts. The production grew from SOL, the Solar System explorer. Its principal work includes the Jinchang launch complex, the launch vehicle and Seven, the flight mechanisms, pressure suit, cabin port, tracking consoles, optical models, cinematography and edit. The AresW facilities and mission are fictional. The film is a tribute to *Interstellar*.

The soundtrack uses the supplied recordings of *Abyss Pulse* and *Perihelion Waltz*. The English dialogue is synthetic. The closing reading of Dylan Thomas’s *Do not go gentle into that good night* comes from a recording supplied by the filmmaker. Production used source separation and a new mix. Isolated recordings and stems are excluded from this repository.

## Production and rendering

| Contribution | Tools and providers |
| --- | --- |
| Programming, iteration, tests and editorial assistance | OpenAI Codex, including GPT-6.3 Astra during early development. [Scope and prompts](PROMPTS.md) |
| Real-time scenes | Unity Technologies, Unity 6 HDRP, C#, HLSL, Microsoft Windows and DirectX 12 |
| Geometry and offline rendering | Blender Foundation, Blender, Python, NumPy, SciPy, ModernGL, OpenGL and GLSL |
| Graphics | NVIDIA GeForce RTX 4060 Laptop GPU. The real-time explorer also has NVIDIA DLSS and AMD FidelityFX Super Resolution paths. |
| Image and audio processing | Pillow, OpenCV, FFmpeg, x264, Meta Demucs, Ultimate Vocal Remover and ONNX Runtime |
| Material references | Selected [Poly Haven](https://polyhaven.com/) surface maps under [CC0](https://polyhaven.com/license), combined with procedural surface treatments |
| Web presentation | GitHub Pages, HTML, CSS, JavaScript, Canvas 2D, HLS, hls.js. Browser checks used Chromium and Playwright. |

## Observation and research credits

- The [JPL Horizons system](https://ssd.jpl.nasa.gov/horizons/) supplied geometric state vectors. Gravity parameters came from [JPL NAIF](https://naif.jpl.nasa.gov/pub/naif/generic_kernels/pck/gm_de440.tpc), radii from [JPL Solar System Dynamics](https://ssd.jpl.nasa.gov/planets/phys_par.html) and small-body orbits from [SBDB](https://ssd-api.jpl.nasa.gov/doc/sbdb_query.html). We computed the flight arcs and camera paths separately.
- Arrokoth uses the [New Horizons shape archive](https://naif.jpl.nasa.gov/pub/naif/pds/data/nh-j_p_ss-spice-6-v1.0/nhsp_1000/data/dsk/) through NASA’s Planetary Data System and the NAIF SPICE system. Credit to Simon Porter, the imaging team and Alyssa Bailey for the DSK. The Arrokoth mesh supplies a base shape. The small fragments in the close pass are a fictional local stream.
- Outer-planet fields use observations acquired by the NASA/ESA Hubble Space Telescope for the Outer Planet Atmospheres Legacy programme, PI Amy A. Simon, GO 13937, including GO 15502 and GO 17843. Credit to the OPAL team, including A. A. Simon and M. H. Wong. The Space Telescope Science Institute maintains the archive under NASA contract NAS 5-26555. The Association of Universities for Research in Astronomy operates the institute. We reprojected, masked, filled and colour-adapted the maps. [Archive](https://archive.stsci.edu/hlsp/opal) · [Map DOI](https://doi.org/10.17909/T9G593)
- Stars and sky include Ernie Wright (USRA), NASA Scientific Visualization Studio, [Deep Star Maps 2020](https://science.nasa.gov/svs/deep-star-maps-2020/) and John O’Hanley’s [Open Source Bright Star Catalog](https://johanley.github.io/star-catalog/). The far-side sky is procedural. The [boundary generator](engine/tools/dark/navigation/boundary.py) describes both representations.
- The wider SOL project uses NASA Earth Observatory [Blue Marble](https://earthobservatory.nasa.gov/features/BlueMarble), NASA, USGS, ESA and JAXA planetary products, [Natural Earth](https://www.naturalearthdata.com/) and land-cover data. © ESA WorldCover project 2021 / Contains modified Copernicus Sentinel data (2021) processed by ESA WorldCover consortium. [WorldCover](https://esa-worldcover.org/) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)
- Geographic context in the parent project includes © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright) under [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/). The original map databases, texture archives and terrain packs are separate from this release.

Institutions are credited for data and tools. Their names imply no sponsorship or endorsement.

## Distribution

The [MIT licence](LICENSE) covers AresW’s original software in this repository. The film and its excerpts, stills, text, captions, readings, music, names, marks and third-party materials are excluded from that grant. Watching or downloading the film does not grant permission to redistribute individual assets.

- [hls.js](https://github.com/video-dev/hls.js) includes Dailymotion and Brightcove code. [Notice](docs/lib/hls.min.LICENSE.txt) · [Apache License 2.0](docs/lib/Apache-2.0.txt)
- [Cinzel](docs/type/cinzel.LICENSE.txt) and [Manrope](docs/type/manrope.LICENSE.txt) are distributed under the SIL Open Font License. Their original notices accompany the web fonts.
- Third-party applications, model weights, editor packages and libraries used to render the film remain subject to their own terms.
