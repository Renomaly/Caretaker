# Caretaker

Caretaker is a small 3D house with a lantern who answers questions inside Renomaly's Dalamud plugins. He works offline: there's no AI service, and nothing a player types is sent anywhere.

This repository holds what every plugin shares: how he looks, moves and dresses, his small talk, what he says about jobs, what he remembers about the player, and how several plugins share him. What he knows about a subject stays in the plugin it belongs to, such as housing in EstateKeeper.

| Folder | What's in it |
| --- | --- |
| `src/Renomaly.Caretaker.Core/Look` | The 3D model, poses, movement, little acts with their props, a pose for each job, outfits, sparks, and where he stands on the screen. Also when he dozes, and what counts as a pat |
| `src/Renomaly.Caretaker.Core/Talk` | Small talk, also over several turns, job lines, what the player told him about themselves, how he speaks, and matching a question to a known one |
| `src/Renomaly.Caretaker.Core/Sharing` | One Caretaker for several plugins: who shows him, who answers, and what plugins tell each other |
| `src/Renomaly.Caretaker` | Him in the game: the figure, his bubble, carrying, size, head pats, sleep, his own corner, his introduction, the light on the page, and changing jobs. Also how a plugin shares him, his typefaces, and the colours to pick from |
| `assets` | The model, the picture on its surface, eight seasonal outfits, and his two typefaces, built into the DLL |
| `tests` | Tests for all of it |

`Renomaly.Caretaker.Core` needs neither the game nor Dalamud. `Renomaly.Caretaker` needs Dalamud: a plugin references it and gives him an `ICaretakerHost`, which holds the plugin's windows, answers, and what the player chose.

## One Caretaker for all plugins

Every plugin carries him, and the one with the newest Caretaker shows him. While he's out, he stays with the plugin that shows him, and the newest takes over once he's home. A plugin uses him through `CaretakerShare`:

- It makes its windows first, then a `CaretakerShare` with its `ICaretakerHost` and a `DalamudWire`. It draws that after its windows, and disposes of it when it unloads or pauses. When it unloads, it also calls `CaretakerLight.Shutdown`.
- It calls `Leave` when the player logs out, or he stays on the title screen. The one exception is a logout during a trip that the plugin itself takes the player on.
- `Claim` in its host says whether a question is one for it: `Sure`, `Maybe` or `No`, `Follows` for one that goes on from its last answer, `Himself` for small talk, and `Everyone` for one that every plugin can answer. It mustn't change anything, because another plugin may answer.
- What a button does stays in the plugin that gave the answer. The others only get a name for it.
- Its header asks `Standing` whether he can be called, or which plugin needs an update first.
- Without EstateKeeper installed, a clear question about homes or the lottery that no plugin claims gets one sentence that names it, once per conversation. So `Claim` is asked for those even when a plugin is alone, and must say `No` to what it doesn't know.
- `Away` says whether the game shows the player as away from the keyboard. He waves when they're back.
- What the player chooses for him is kept by every plugin, and the last change counts for all.

Plugins pass only text to each other, through Dalamud. A part that a version doesn't know is ignored. Raise `CaretakerCard.Newest` with everything that changes him. Raise `Speaks` and `Understands` only when older versions couldn't follow any more.

`tests/Renomaly.Caretaker.Pretend` is a second plugin for trying this in the game. Build it, add `CaretakerGuest.dll` to Dalamud's dev plugins, and open it with `/guest`. It's also a small example of a plugin that uses him, though it doesn't send him home at a logout. It's never published.

## Updating plugins

Every plugin is built with its own copy of him. Once a change to `src` or `assets` is on main and its tests pass, `.github/workflows/update-plugins.yml` opens a pull request in each plugin that has him as the submodule `shared/Caretaker`. It lists what's new, the QA notes, and what the plugin may have to add. It never merges one. A change to anything else, such as this file, opens none.

- Changes that come while it's open are added to it as new commits. While another pull request in the plugin moves him, it waits, and looks again once a day.
- Write what plugins have to add in a pull request here, in a paragraph that begins with `**For plugins that use him:**`. It's passed on with the "QA notes" section.
- Another plugin needs a line in `PLUGINS` in `.github/scripts/update_plugins.py`, and the token in the secret `PLUGINS_TOKEN` has to reach its repository.

## One look

His bubble looks the same in every plugin and beside every window. `CaretakerColours` has its colours and `CaretakerFonts` its typefaces, which a plugin makes once, passes on through `ICaretakerLook.Push`, and disposes of. `ICaretakerLook` holds nothing else but whether pictures move.

Players can make him as small as 60% and as large as 160%. His bubble is as large as he is, down to 80%, where its words can still be read, and no larger than there's room for. It gets smaller before he has to leave his place beside the window for it. So that its letters stay sharp, a plugin passes on both forms of `ICaretakerLook.Push`, to `CaretakerFonts`, or to `CaretakerSizedFonts` when it has the same typefaces already.

Players pick the bubble's colour from eight, five dark and three light, and it counts in every plugin like their other choices. A plugin keeps it as `Colour`, draws `CaretakerSwatches` in its settings, and gives what was picked to `CaretakerShare.Paint`.

Of each choice, the one that was made last counts. So a plugin also keeps `ChangedAt` and `ChangeTimes`, and never sets them itself.

## His little acts

`CaretakerSkits` holds them, and `PropMesh` builds what he holds out of simple shapes. A plugin has him do one with an answer through `CaretakerReply.Mood`, such as `CaretakerAct.Water` for a garden, `CaretakerAct.Sold` for a plot, or `CaretakerAct.Job` with the job's number in `CaretakerReply.Job`. When nobody needs him, `CaretakerPastime` picks one: the first after 15 to 20 seconds, then one every 45 to 90 seconds, and a rare one every 10 to 20 minutes. Players who turned moving pictures off don't see them. From 11 PM to 5 AM on the player's clock, he dozes off after three quiet minutes (`CaretakerRest`).

Renomaly approves each one as a moving picture before it goes in.

## Building and tests

Everything is built with the .NET 10 SDK. `Renomaly.Caretaker` also needs Dalamud's files, and finds them by itself where XIVLauncher puts them. To build it without the game, unzip https://goatcorp.github.io/dalamud-distrib/latest.zip and set `DALAMUD_HOME` to that folder, with a slash at the end. The Core tests don't need it.

```
dotnet test tests/Renomaly.Caretaker.Core.Tests
dotnet test tests/Renomaly.Caretaker.Tests
python3 -m unittest discover .github/scripts
```

The second line tests several plugins sharing him. Its tests that draw real windows run only on Windows and are skipped elsewhere. The third tests the script that updates plugins. GitHub runs all of them for each pull request, except one that changes only this file.

`CaretakerSays.txt` holds the answers Renomaly wrote. They are never reworded.

## What he remembers

What the player wants to be called and their favourite crop are kept by the plugin (`IMemoryKept`), on the player's computer only. So are his own corner and the place where the player put him. Plugins that share him pass all of it to each other, and he forgets the name and the crop when he's asked to. A plugin must keep the name and the crop out of its logs and bug reports.

## Licence

Copyright (c) 2026 Renomaly. The code and art are under the [GNU Affero General Public License, version 3 only](LICENSE) (AGPL-3.0-only).

The typefaces in `assets/fonts` are Noto Sans, under the [SIL Open Font License](assets/fonts/OFL.txt).
