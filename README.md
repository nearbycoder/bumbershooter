<p align="center"><a href="https://nearbycoder.github.io/bumbershooter/"><img src="site/img/logo-whole.webp" width="520" alt="Bumbershooter"></a></p>

<p align="center">One million runaway umbrellas, a blunderbuss that fires wellies, and a frog.<br>A free first-person incremental: shut them, fetch them, get paid in buttons, and lose sight of the sky.</p>

<p align="center"><b><a href="https://nearbycoder.github.io/bumbershooter/play/">Play it in your browser</a></b> &nbsp;·&nbsp; <a href="https://nearbycoder.github.io/bumbershooter/">Website and trailer</a></p>

![Umbrellas crossing a flooded meadow, a neighbour firing boots at them, and frogs collecting what falls](site/img/readme.webp)

## Take it home

Free, no account, nothing phones anywhere.

| | | |
|---|---|---|
| Windows | [.zip](https://github.com/nearbycoder/bumbershooter/releases/latest/download/Bumbershooter-Windows.zip) | Unzip and run. If Windows frets: More info, Run anyway. |
| Mac | [.dmg](https://github.com/nearbycoder/bumbershooter/releases/latest/download/Bumbershooter-Mac.dmg) | Apple silicon. Not notarised: open it once, let the Mac refuse, then System Settings > Privacy & Security > Open Anyway. |
| Linux | [.AppImage](https://github.com/nearbycoder/bumbershooter/releases/latest/download/Bumbershooter-x86_64.AppImage), [.tar.gz](https://github.com/nearbycoder/bumbershooter/releases/latest/download/Bumbershooter-Linux.tar.gz) | Make the AppImage executable. |
| Android | [.apk](https://github.com/nearbycoder/bumbershooter/releases/latest/download/Bumbershooter-Android.apk) | Allow unknown sources when it asks. |
| iPhone, iPad | [.ipa](https://github.com/nearbycoder/bumbershooter/releases/latest/download/Bumbershooter-iOS-unsigned.ipa), [for the Simulator](https://github.com/nearbycoder/bumbershooter/releases/latest/download/Bumbershooter-iOS-Simulator.zip) | Unsigned, for sideloading. |
| Web | [.zip](https://github.com/nearbycoder/bumbershooter/releases/latest/download/Bumbershooter-Web.zip) | The browser version, for your own server. |

## Controls

| | Mouse and keys | Pad | Touch |
|---|---|---|---|
| Wade | <kbd>W</kbd> <kbd>A</kbd> <kbd>S</kbd> <kbd>D</kbd> or arrows | Left stick | Drag on the left |
| Look | Mouse, or <kbd>I</kbd> <kbd>J</kbd> <kbd>K</kbd> <kbd>L</kbd> | Right stick | Drag on the right |
| Fire a boot | Left button, or <kbd>F</kbd> | <kbd>RT</kbd> | Boot button |
| Float on your own umbrella | <kbd>Space</kbd> | <kbd>A</kbd> or <kbd>LT</kbd> | Umbrella button |
| Take, stow, pet the frog | <kbd>E</kbd> | <kbd>X</kbd> | Tap it |
| Ring the bell, get paid | <kbd>R</kbd> | <kbd>Y</kbd> | Tap the bell |
| Open the kit and spend it | <kbd>Tab</kbd> or <kbd>Q</kbd> | <kbd>B</kbd> | Tap the roll |
| Pause | <kbd>Esc</kbd> or <kbd>P</kbd> | <kbd>Start</kbd> | Pause button |

## Building it

Unity **7000.0.0b1** with the modules for the platforms you want, and a shell. Nobody needs to open the editor.

```sh
tools/unity.sh compile                # import and compile
tools/unity.sh build linux            # or windows, mac, web, android, ios, ios-simulator: ends up in Builds/
tools/package.sh                      # packs the builds into dist/ the way a release wants them
tools/shot.sh OUT "place=0;wait=5;shot=marsh"     # photographs a staged moment, no window needed
```

`UNITY=/path/to/Unity` points the script at another editor. The pictures and films for the website come out of a Linux build as well:

```sh
tools/media.sh                        # site/img, site/media and the film above
tools/trailer.sh                      # dist/Bumbershooter-Trailer.mp4, shot and cut by script
```

## What is where

| | |
|---|---|
| `game/` | The Unity project. The scene is empty: `Assets/Scripts/Core/Game.cs` builds everything in code. |
| `art/` | Blender and Python scripts that make every model and texture, and the drawings of the interface. |
| `audio/` | Python scripts that play every instrument, splash and frog. |
| `docs/` | Design, story, art, interface and sound, each on a page. |
| `site/` | The website. Hand-written, no build step. |
| `tools/` | Building, packing, photographing, filming, and a simulator that plays the economy. |

Nothing in the game was drawn by hand, recorded or bought. Models and textures are made by `blender -b -P art/<script>.py`, interface drawings by the scripts in `art/ui/`, sound and music by `audio/*.py`. Change a number, run the script, get a different frog.

## With thanks

To **One Billion Ducks** by Kukatoo, for how good it feels to play. Bumbershooter is its own game, with its own everything, and is not connected with its makers.

Made with Unity 7 and Blender. Lettering: Londrina Solid by Marcelo Magalhães and Grandstander by Tyler Finck, both under the SIL Open Font License.

[Buy me a coffee](https://buymeacoffee.com/nearbycoder), if you like. The frog drinks rain.
