# Performance, platforms, size

Measured in December on an AMD Ryzen AI Max (Radeon 8060S), 1920x1080, with other work on the machine, so every time is a little too long.
"Worst" is the Eye with everything bought, twelve kinds, five friends and all boots flying. Chromium and Chrome, real GPU (ANGLE on Vulkan).

## Frame time (ms, median; lowest tenth in brackets)

| | browser before | browser now | native now (Vulkan) | target |
|---|---|---|---|---|
| Ocean (2), worst | | 7.8 (6.5) | 6 to 10, of it GPU 3.5 | native under 11 |
| Pond (1), worst | 12 to 15 (10 to 13) | 3.4 to 7.2 (2.3 to 4.4) | 3 to 10, GPU 2 to 3 | web under 10 |
| Pond (1), worst, shop open | 17.8 (14.8) | 5.6 to 9.9 (4.3 to 7.4) | | |
| Puddle (0), worst | | 2.8 to 4.2 (2.4 to 3.2) | 2 to 6, GPU 1 to 1.5 | web under 6 |
| Pond (1), early game | 5 to 6.5 | 2.3 to 4.6 (1.6 to 3.3) | 3 to 4, GPU 1.7 | |
| draw calls, Pond, worst | 796 | 211 | 260 | |

With the machine fully taken (load 60 and more on 32 threads) the browser needs 11.8 (8.7) at Pond and 7.9 (5.8) at Puddle in the worst scene.
No garbage while playing (0 to 0.3 kB a frame). Automatic quality does not depend on any of these numbers.

## Longest frames in the browser

| | ms |
|---|---|
| start, behind the loading picture | 1900 (engine and data) and 600 to 800 (first picture, shaders) |
| a place is built | 60 to 80 |
| first shot, first ceremony, kit roll, wireless | none over 50 |

## Size (MB)

| | before | now | |
|---|---|---|---|
| browser, until Play | 65.3 | 33.2 | data 23.0, code 10.1. Phones 33.6 |
| browser, music of the four places and the ending | in the above | 3.0 to 3.7 a place, 1.4 the ending | fetched when a place is reached |
| Linux folder | 239 | 144 | of it engine and .NET 84 |
| Windows, Mac folder | | 133, 124 | |
| Android APK | | 66 | arm64, 16 kB pages, API 26 to 36, landscape |
| iOS data | | 47 | both exports complete |

## What made the difference

* **The browser is limited by the processor, not by the graphics chip.** A quarter of the pixels is hardly quicker. Draw calls and cameras count, pixels do not.
* `World/Herd.cs`: figures that come in numbers (frogs, lily pads, vanes) are instanced part by part. `World/Troupe.cs`: everything that moves and exists once
  shares one mesh, its transforms go along as 64 x 3 rows. `World/Quads.cs`: all painted effects are one dynamic mesh. `PlaceBuilder` glues what stands still:
  near in one piece, far by direction.
* WebGL cannot copy a multisampled depth buffer, so URP draws everything twice when the water wants depth. Only layers `Water.Wades` and `Water.Yours`
  (what stands in water, and what is near you) are in that prepass.
* The mirror is drawn every second frame below Ocean, and looked up where the mirror camera stood then, so nothing swims. Puddle has no mirror: the
  place is filmed once all round (`Water.Film`) and the water shows that.
* Brolly detail steps are nearer at lower levels. Shadows: one 1024 map at Pond, none at Puddle.

## Traps

* A Chromium from Playwright has no AAC and is silent. Test sound with `--browser chrome`.
* Unity packs web sound at 128 kbit/s whatever the importer says. `tools/shims/ffmpeg` halves that, `tools/unity.sh` puts it on the path.
* Chrome with JSPI: the first touch on a phone ended in "trying to suspend without WebAssembly.promising" and no sound ever. The page deletes the two functions before Unity looks.
* Managed stripping High breaks engine modules on desktop (CoreCLR). Medium there, High everywhere with IL2CPP.
* `ShaderVariantCollection.WarmUp` crashes on Vulkan. `World/Warm.cs` runs on OpenGL and WebGL only, where it is needed.
* An import rule that changes needs a higher `GetVersion()`, or old files stay as they were.
* Computers read DXT, phones ETC2. `Builder.Web` builds twice and the page picks the data file. `BS_WEB=desktop` builds one, for quick work only: never ship it.
* While a web build runs, the tunes lie in `game/Aside`. If a build is killed they stay there: the next build of anything puts them back.
* The graphics memory a browser reports is a fiction. `Quality.Guess` goes by the name of the chip.
* Shadow distance lives in `Resources/Render/Post.asset` (a volume), not in the pipeline asset.

## Measuring

    BS_WEB=desktop BS_SYMBOLS=1 tools/unity.sh build web
    tools/web.mjs OUT "wait=2;stage=quality=1,place=3,up=1,mates=5,kinds=12,fire=60;wait=8;measure=worst,5;draws=list,1;profile=who,5;shot=worst" --size 1920x1080
    Bumbershooter.x86_64 -bs-perf -bs-free -bs-quality 2 -bs-stage "place=3;up=1;mates=5;kinds=12;fire=60"
    tools/web.mjs OUT "wait=45;shot=end" --url "stage=1&slow=60"          pretends to be slow: level 1 at 48 ms, 0 at 31, 0 with fewer lines at 21, then it stays
    tools/web.mjs OUT "wait=45;shot=end" --url "stage=1&slow=45&stuck"    nothing helps: back to the level it came from

`measure` prints "thread ms ran": the time without queueing behind other programs, the number to compare on a busy machine. Every build writes what is in it
to `logs/build-*.log`, lines with `[Size]`.
