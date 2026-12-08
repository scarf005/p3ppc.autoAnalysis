# Auto Analysis

Reloaded-II mod for Persona 3 Portable (Steam). When you win a battle, every enemy you defeated in it counts as
analysed. The analysis screen then shows its affinities, so you do not need to wait for the navigator.

## Install

1. Install [Reloaded-II](https://github.com/Reloaded-Project/Reloaded-II/releases/latest) and add `P3P.exe` to it.
2. Drag the mod archive into Reloaded-II.
3. Enable **Auto Analysis** for P3P and start the game from Reloaded-II.

The mod needs the Reloaded Hooks (`reloaded.sharedlib.hooks`) and Memory SigScan (`Reloaded.Memory.SigScan.ReloadedII`)
library mods.

## Config

| Option             | Default | Effect                                                        |
| ------------------ | ------- | ------------------------------------------------------------- |
| Analyse On Victory | on      | Marks every enemy you defeat in a battle you win as analysed. |

## How it works

The navigator's analysis sets game flag `0x3240 + enemy id`. The mod records each enemy whose defeat gives exp. When the
game builds the battle result screen, which happens only after a win, the mod sets the flag for those enemies.

## Build

```sh
RELOADEDIIMODS=<Reloaded-II>/Mods dotnet build -c Release -p:EnableWindowsTargeting=true
```

Then enable `p3ppc.autoAnalysis` for P3P in Reloaded-II.

## License

[AGPL-3.0-only](LICENSE)
