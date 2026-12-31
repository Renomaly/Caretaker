# Caretaker

Caretaker is a small 3D house with a lantern who answers questions inside Renomaly's Dalamud plugins. He works offline: there's no AI service, and nothing a player types is sent anywhere.

This repository holds what every plugin shares: how he looks, moves and dresses, his small talk, what he says about jobs, and what he remembers about the player. What he knows about a subject stays in the plugin it belongs to, such as housing in EstateKeeper.

| Folder | What's in it |
| --- | --- |
| `src/Renomaly.Caretaker.Core/Look` | The 3D model, poses, movement, outfits, sparks, and where he stands on the screen |
| `src/Renomaly.Caretaker.Core/Talk` | Small talk, job lines, what the player told him about themselves, how he speaks, and matching a question to a known one |
| `src/Renomaly.Caretaker` | Him in the game: the figure, his bubble, carrying, size, head pats, sleep, his own corner, his introduction, the light on the page, and changing jobs |
| `assets` | The model, the picture on its surface, and eight seasonal outfits, built into the DLL |
| `tests` | Tests for all of it |

`Renomaly.Caretaker.Core` needs neither the game nor Dalamud. `Renomaly.Caretaker` needs Dalamud: a plugin references it and gives him an `ICaretakerHost`, which holds the plugin's windows, colours, typefaces, answers, and what the player chose.

## Building and tests

To build `Renomaly.Caretaker` without the game, unzip https://goatcorp.github.io/dalamud-distrib/latest.zip and set `DALAMUD_HOME` to that folder, with a slash at the end. The tests don't need it.

```
dotnet test tests/Renomaly.Caretaker.Core.Tests
```

`CaretakerSays.txt` holds the answers Renomaly wrote. They are never reworded.

## What he remembers

What the player wants to be called and their favourite crop are kept by the plugin (`IMemoryKept`), on the player's computer only. A plugin must keep both out of its logs and bug reports.

## Licence

Copyright (c) 2026 Renomaly. The code and art are under the [GNU Affero General Public License, version 3 only](LICENSE) (AGPL-3.0-only).
