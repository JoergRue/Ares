# Editor issues

Bugs found by code review of the Ares Editor (`Ares.Editor`, `Ares.Editor.Controls`, `Ares.Editor.Actions`). One file per issue in [issues/](issues/); this file is the index. Read this file and only the issue files you need.
Line numbers refer to branch `bugfix/editor-bugs`, which is based on upstream commit `34cf3a2` (Joerg Ruedenauer, 2017-10-29).

**Checked:** the bug was confirmed by reading the code paths involved. **Plausible:** not fully confirmed. **Reported:** found by a review pass but not yet re-checked line by line. Nothing has been reproduced in the running editor yet. Open manual checks of fixes: [MANUAL_TESTS.md](MANUAL_TESTS.md).

## Overview by severity

Within each tier: Checked before Reported/Plausible, then by how commonly a user would hit it.

**Critical**: permanent data loss on disk or in the shared tags database, or silent project corruption that is hard to notice.

| ID | Summary | Area | Status |
|----|---------|------|--------|
| [F1](issues/F1.md) | Root-node Delete wipes the whole library; also disable drag & drop inside the explorers. | File Explorer | Checked; **fixed, not verified in the app** |
| [E1](issues/E1.md) | Delete key in a container grid removes the wrong element from the model. | Element editor lists | Checked; **fixed, not verified in the app** |
| [U1](issues/U1.md) | Edits after Undo bypass the undo stack and unsaved flag, so changes get lost. | Undo/redo | Checked; **fixed, not verified in the app** |
| [U2](issues/U2.md) | After undo plus a new edit, the editor may report no unsaved changes. | Undo/redo | Checked; **fixed, not verified in the app** |
| [U8](issues/U8.md) | A slider/text edit right after saving merges into the saved action, so there is no save prompt. | Undo/redo | Checked; **fixed, not verified in the app** |
| [T1](issues/T1.md) | A short drag of a node onto itself deletes the element. | Project Explorer | Checked; **fixed, not verified in the app** |
| [X1](issues/X1.md) | Undoing a tree delete inside a container restores the wrong element. | Explorers, dialogs | Checked; **fixed, not verified in the app** |
| [U3](issues/U3.md) | Editing one file's volume can overwrite the values of other files. | Undo/redo | Checked; **fixed, not verified in the app** |
| [F2](issues/F2.md) | Copying or pasting files silently overwrites same-named files on disk. | File Explorer | Checked; **fixed, not verified in the app** |
| [U7](issues/U7.md) | Undoing a file-tag change removes tags the files already had in the database. | Undo/redo | Checked; **fixed** (unit tests on a temp tags DB, no GUI change) |
| [M1](issues/M1.md) | Light-effects editor merges edits into another element's undo action, changing the wrong element. | master only | Checked |
| [T2](issues/T2.md) | Drag-move deletes source elements that could not be dropped at the target. | Project Explorer | Checked; **fixed, not verified in the app** |
| [U6](issues/U6.md) | Undoing "apply to all" for pitch/tempo/balance/volume-dB corrupts random ranges. | Undo/redo | Checked; **fixed** (unit tests, no GUI change) |
| [F3](issues/F3.md) | A failed or cancelled move loses tags and breaks project paths of moved files. | File Explorer | Checked; **fixed, not verified in the app** |
| [F6](issues/F6.md) | After a File Explorer move, the project is not marked as changed, so the adapted paths are lost. | File Explorer | Checked; **fixed, not verified in the app** |
| [F7](issues/F7.md) | A move between the music and the sounds directory breaks element paths and drops tags. | File Explorer | Checked; **fixed, not verified in the app** |

**High**: crashes in common workflows, wrong data saved that the user can notice, security issues.

| ID | Summary | Area | Status |
|----|---------|------|--------|
| [F5](issues/F5.md) | Moving files breaks references in all projects except the open one. | File Explorer | Checked |
| [F8](issues/F8.md) | With one library nested two levels inside the other, deleting or moving its parent folder deletes or moves the whole library (rare setup, so High). | File Explorer | Checked |
| [E3](issues/E3.md) | Dropping rows below the last grid row crashes. | Element editor lists | Checked; **fixed, not verified in the app** |
| [E4](issues/E4.md) | Chance edits in random playlists and background-sound choices are not saved. | Element editor lists | Checked; **fixed, not verified in the app** |
| [E5](issues/E5.md) | Delay edits in sequential containers are not saved. | Element editor lists | Checked; **fixed, not verified in the app** |
| [X2](issues/X2.md) | After undoing an add, Move Up/Down crash on the detached selected node. | Explorers, dialogs | Checked; **fixed, not verified in the app** |
| [E6](issues/E6.md) | Double-clicking a grid column header crashes. | Element editor lists | Checked; **fixed, not verified in the app** |
| [E2](issues/E2.md) | Undo of a non-contiguous delete restores elements in the wrong order. | Element editor lists | Checked; **fixed** |
| [T4](issues/T4.md) | Setting a key with F3 / "Set key" resets the trigger's stop/fade settings. | Project Explorer | Checked; **fixed, not verified in the app** |
| [T7](issues/T7.md) | A container that links to itself crashes or hangs the Player when played. | Project Explorer, Player | Checked |
| [W1](issues/W1.md) | Export packs the last saved project file, not the current unsaved state. | Main window, tags, search | Checked |
| [V1](issues/V1.md) | "Apply tempo to all" uses the pitch checkbox, disabling tempo for every file. | Effects controls | Checked; **fixed** (control hosted in a test, handler covered) |
| [W2](issues/W2.md) | Failed online downloads leave empty or partial files in the library. | Main window, tags, search | Checked |
| [S2](issues/S2.md) | Cancelling an export leaves a partial package that looks complete. | Sort, export, import | Checked |
| [S3](issues/S3.md) | Cancelling or failing an import leaves truncated audio files in the library. | Sort, export, import | Checked |
| [S5](issues/S5.md) | Package entries with `..` are extracted outside the library (zip slip). | Sort, export, import | Checked |
| [U5](issues/U5.md) | OK in an effect dialog during preview can silently revert the change (race with the "playback finished" callback). | Undo/redo | Checked; **fixed, not verified in the app** |
| [V2](issues/V2.md) | Changing a time field's unit can silently truncate the stored value. | Effects controls | Reported |
| [X8](issues/X8.md) | Renaming a current-language translation overwrites another language's name in the tags DB. | Explorers, dialogs | Plausible |

**Medium**: crashes in rarer edge cases, UI out of sync with the model, wrong behaviour with a workaround.

| ID | Summary | Area | Status |
|----|---------|------|--------|
| [X7](issues/X7.md) | File Explorer project filter goes stale, and refills reset the selection. | Explorers, dialogs | Checked |
| [F9](issues/F9.md) | Copies/moves write tags to wrong paths if a directory name starts with the music directory's name. | File Explorer | Checked |
| [T3](issues/T3.md) | Delete/Cut/Rename/Set-key shortcuts bypass the "not while playing" guard. | Project Explorer | Checked |
| [S6](issues/S6.md) | Grid column sorting misplaces drops and Artist/Album values, misleads Up/Down. | Sort, export, import | Checked |
| [S4](issues/S4.md) | File watcher is re-enabled before the import has run. | Sort, export, import | Checked |
| [X4](issues/X4.md) | Import dialog checkboxes don't scroll, so wrong items get deselected. | Explorers, dialogs | Checked |
| [X3](issues/X3.md) | Macro wait times over 1000 s crash the macro command dialog. | Explorers, dialogs | Checked |
| [S1](issues/S1.md) | Projects whose file name starts with "Music" or "Sounds" can't be imported. | Sort, export, import | Checked |
| [X6](issues/X6.md) | Selecting an error node in the File Explorer crashes. | Explorers, dialogs | Checked |
| [X12](issues/X12.md) | Double-clicking a column header in the error window crashes. | Explorers, dialogs | Checked |
| [X5](issues/X5.md) | Dropping a mode onto the project node throws and leaves a broken undo entry. | Explorers, dialogs | Checked |
| [M2](issues/M2.md) | Light-effects source files are missing from Mono/Android project files. | master only | Checked |
| [U4](issues/U4.md) | Undoing a URL change leaves the old text in the web radio editor; the next keystroke brings the undone URL back. | Undo/redo | Checked |
| [X10](issues/X10.md) | Adding via an element editor or undoing a tree delete leaves the `ElementRepository` with the wrapper and without the sub-elements, breaking links. | Explorers, dialogs | Checked (sub-elements); Plausible (wrapper links) |
| [E7](issues/E7.md) | After sorting a grid by column header, updates hit the wrong row. | Element editor lists | Reported |
| [E8](issues/E8.md) | Background Artist/Album refresh task can run twice after drop/paste. | Element editor lists | Reported |
| [T5](issues/T5.md) | "Paste as link" can link to an element deleted elsewhere. | Project Explorer | Plausible |
| [X11](issues/X11.md) | After undoing an add, the removed node stays selected; Paste, Play, Set key act on it. | Project Explorer | Plausible |
| [P1](issues/P1.md) | "Playing" state can get stuck, disabling Undo/Redo and Settings. | Playback, threading | Plausible |
| [P2](issues/P2.md) | Model checks run on the file-watcher thread, racing the UI thread. | Playback, threading | Plausible |

**Low**: minor/cosmetic items, the grouped "Minor" entries, resource leaks.

| ID | Summary | Area | Status |
|----|---------|------|--------|
| [X9](issues/X9.md) | Minor: key dialog modifiers, multi-step undo, temp files, display and filter glitches. | Explorers, dialogs | Checked |
| [W3](issues/W3.md) | Minor: Save As naming, tag language not saved, File Tags editor glitches. | Main window, tags, search | Checked |
| [F4](issues/F4.md) | Minor: path prefix checks, trailing backslash, stale tags, stale cut clipboard. | File Explorer | Checked |
| [T6](issues/T6.md) | Deleting several tree nodes creates one undo step per node. | Project Explorer | Checked |
| [S7](issues/S7.md) | Minor: duplicate package entries, export/import edge cases, leftover temp files. | Sort, export, import | Checked |
| [V3](issues/V3.md) | Minor: effect dialogs truncate trackbar values; random min can exceed max. | Effects controls | Reported |
| [R1](issues/R1.md) | Closed editors are never released from `ElementChanges`. | Resource leaks | Reported |

## Checked, no issue found

Sorting of modes and mode elements (`ModesSortAction`, `ModeElementsSortAction`, `Ares.Editor.Actions/ModeActions.cs:265`, `:371`; menu handlers `ProjectExplorer.cs:2476-2524`) was checked and looks correct: model and tree are reordered together, the tree nodes are reused, and undo/redo restore the captured order. The only problem found there is the [X2](issues/X2.md) crash, which can also happen through the `AdaptMoveButtons` callback of the sort actions.

## Not reviewed yet

- `Ares.Editor/ProjectExplorer.cs`: tags-for-element, "Set fading for all triggers" (only skimmed)
- `Ares.Editor/ElementEditors/TagsEditor.cs`: translations/languages handling (only the dialog side was reviewed, see [X8](issues/X8.md))
- `Ares.Tags/ImportExport.cs`: `ImportDatabase` merge semantics (relevant to [S7](issues/S7.md))
- `Ares.Editor.Controls/GUIExtensions/MultiSelectTreeview.cs` (selection handling, only checked as far as [X2](issues/X2.md) needed)
- `Ares.Editor/MainForm.cs`: everything except new/open/save/close/export/import is only skimmed
- `Ares.Editor/AudioSourceSearchWindow.cs`: search and paging (drag, download and preview are done)
