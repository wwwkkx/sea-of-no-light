# Sea of No Light

**AresW** · Video · 12 Days of Astra

[Watch the film and explore the data](https://wwwkkx.github.io/sea-of-no-light/) · [Code](https://github.com/wwwkkx/sea-of-no-light) · [Prompts](PROMPTS.md) · [4K viewing copy](https://github.com/wwwkkx/sea-of-no-light/releases/latest)

## Description

In 2099, a distress call arrives from beyond the Kuiper belt. It carries the serial number of the last ship on Earth, locked in storage for thirty years. Follow its flight, then step through the simulations behind the images.

## How we made it

I started with a Solar System explorer and asked what kind of film I could shoot inside it. With Codex, including GPT-6.3 Astra during early development, I built a flight from an empty control room to a rotating black hole. I chose the framing, reviewed successive cuts and kept asking for the physical cause of what appeared on screen.

We modelled the launch site, spacecraft mechanisms, pressure suit and cabin window. The launch uses a water and heat model to drive a three-dimensional vapour field. JPL state vectors inform two gravity assists. The story then leaves observational astronomy for a hypothetical wormhole. In the final shot we follow the light reaching a distant camera.

The website ties 6,885 frame records to the edit. Pause at ignition, compare two exposures or drag Seven along a flyby to see how the reference frame changes its speed. The repository includes the original C# equations, a browser implementation, tests, production code and the prompts that shaped the work.

## A short review route

1. [Peak vaporisation](https://wwwkkx.github.io/sea-of-no-light/#flight/1438) occurs two frames before liftoff. Step forward using the right arrow beside the timecode.
2. [Jupiter and Uranus](https://wwwkkx.github.io/sea-of-no-light/#making/jupiter) use the same encounter parameters in the diagram and on screen. Compare inbound and outbound readings.
3. [The last light](https://wwwkkx.github.io/sea-of-no-light/#studies/23) compares the ship at two reception times. [Calculation notes](MAKING.md) explain why the signal fades before the body visibly breaks.

The international cut runs 5 minutes 56 seconds at 24 fps. It has English dialogue and captions. The original software is MIT licensed. [Credits and rights](CREDITS.md) cover the film, data and external tools.
