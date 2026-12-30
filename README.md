# Caretaker

Caretaker is a small 3D house with a lantern who answers questions inside Renomaly's Dalamud plugins. He works offline: there's no AI service, and nothing a player types is sent anywhere.

This repository holds what every plugin shares: how he looks, moves and dresses, his small talk, and what he says about jobs. What he knows about a subject stays in the plugin it belongs to, such as housing in EstateKeeper.

| Folder | What's in it |
| --- | --- |
| `src/Renomaly.Caretaker.Core/Look` | The 3D model, poses, movement, outfits, sparks, and where he stands on the screen |
| `src/Renomaly.Caretaker.Core/Talk` | Small talk, job lines, how he speaks, and matching a question to a known one |
| `assets` | The model, the picture on its surface, and eight seasonal outfits, built into the DLL |
| `tests` | Tests for all of it |

Nothing here needs the game or Dalamud. The part that draws him in a plugin's window is still in EstateKeeper and moves here next.

## Tests

```
dotnet test tests/Renomaly.Caretaker.Core.Tests
```

`CaretakerSays.txt` holds the answers Renomaly wrote. They are never reworded.

## Licence

Copyright (c) 2026 Renomaly. The code and art are under the [GNU Affero General Public License, version 3 only](LICENSE) (AGPL-3.0-only).
