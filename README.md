# Auto Analysis

Reloaded-II mod for Persona 3 Portable (Steam): when you win a battle, every enemy in it counts as analysed, so the
analysis screen shows its affinities without waiting for the navigator.

## Config

| Option             | Default | Effect                                              |
| ------------------ | ------- | --------------------------------------------------- |
| Analyse On Victory | on      | Marks every enemy in a battle you win as analysed. |

## How it works

The navigator's analysis sets game flag `0x3240 + enemy id`. The mod hooks the creation of the battle result screen,
which only happens after a win, and sets that flag for each enemy unit of the battle.

## Build

```sh
RELOADEDIIMODS=<Reloaded-II>/Mods dotnet build -c Release -p:EnableWindowsTargeting=true
```

Then enable `p3ppc.autoAnalysis` for P3P in Reloaded-II.

## License

[AGPL-3.0-only](LICENSE)
