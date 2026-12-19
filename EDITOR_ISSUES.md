# Editor issues

Bugs found by code review of the Ares Editor (`Ares.Editor`, `Ares.Editor.Controls`, `Ares.Editor.Actions`).
Line numbers refer to branch `bugfix/editor-bugs`, which is based on upstream commit `34cf3a2` (Joerg Ruedenauer, 2017-10-29).

**Checked:** the bug was confirmed by reading the code paths involved. **Reported:** found by a review pass but not yet re-checked line by line. Nothing has been reproduced in the running editor yet.

## Overview by severity

Within each tier: Checked before Reported/Plausible, then by how commonly a user would hit it.

**Critical**: permanent data loss on disk or in the shared tags database, or silent project corruption that is hard to notice.

| ID | Summary | Area | Status |
|----|---------|------|--------|
| F1 | Root-node Delete wipes the whole library; also disable drag & drop inside the explorers. | File Explorer | Checked; **fixed, not verified in the app** |
| E1 | Delete key in a container grid removes the wrong element from the model. | Element editor lists | Checked; **fixed, not verified in the app** |
| U1 | Edits after Undo bypass the undo stack and unsaved flag, so changes get lost. | Undo/redo | Checked; **fixed, not verified in the app** |
| U2 | After undo plus a new edit, the editor may report no unsaved changes. | Undo/redo | Checked; **fixed, not verified in the app** |
| U8 | A slider/text edit right after saving merges into the saved action, so there is no save prompt. | Undo/redo | Checked; **fixed, not verified in the app** |
| T1 | A short drag of a node onto itself deletes the element. | Project Explorer | Checked; **fixed, not verified in the app** |
| X1 | Undoing a tree delete inside a container restores the wrong element. | Explorers, dialogs | Checked; **fixed, not verified in the app** |
| U3 | Editing one file's volume can overwrite the values of other files. | Undo/redo | Checked; **fixed, not verified in the app** |
| F2 | Copying or pasting files silently overwrites same-named files on disk. | File Explorer | Checked; **fixed, not verified in the app** |
| U7 | Undoing a file-tag change removes tags the files already had in the database. | Undo/redo | Checked; **fixed** (unit tests on a temp tags DB, no GUI change) |
| M1 | Light-effects editor merges edits into another element's undo action, changing the wrong element. | master only | Checked |
| T2 | Drag-move deletes source elements that could not be dropped at the target. | Project Explorer | Checked; **fixed, not verified in the app** |
| U6 | Undoing "apply to all" for pitch/tempo/balance/volume-dB corrupts random ranges. | Undo/redo | Checked; **fixed** (unit tests, no GUI change) |
| F3 | A failed or cancelled move loses tags and breaks project paths of moved files. | File Explorer | Checked; **fixed, not verified in the app** |
| F6 | After a File Explorer move, the project is not marked as changed, so the adapted paths are lost. | File Explorer | Checked; **fixed, not verified in the app** |
| F7 | A move between the music and the sounds directory breaks element paths and drops tags. | File Explorer | Checked; **fixed, not verified in the app** |

**High**: crashes in common workflows, wrong data saved that the user can notice, security issues.

| ID | Summary | Area | Status |
|----|---------|------|--------|
| F5 | Moving files breaks references in all projects except the open one. | File Explorer | Checked |
| F8 | With one library nested two levels inside the other, deleting or moving its parent folder deletes or moves the whole library (rare setup, so High). | File Explorer | Checked |
| E3 | Dropping rows below the last grid row crashes. | Element editor lists | Checked |
| E4 | Chance edits in random playlists and background-sound choices are not saved. | Element editor lists | Checked |
| E5 | Delay edits in sequential containers are not saved. | Element editor lists | Checked |
| X2 | After undoing an add, Move Up/Down crash on the detached selected node. | Explorers, dialogs | Checked |
| E6 | Double-clicking a grid column header crashes. | Element editor lists | Checked |
| E2 | Undo of a non-contiguous delete restores elements in the wrong order. | Element editor lists | Checked |
| T4 | Setting a key with F3 / "Set key" resets the trigger's stop/fade settings. | Project Explorer | Checked |
| T7 | A container that links to itself crashes or hangs the Player when played. | Project Explorer, Player | Checked |
| W1 | Export packs the last saved project file, not the current unsaved state. | Main window, tags, search | Checked |
| V1 | "Apply tempo to all" uses the pitch checkbox, disabling tempo for every file. | Effects controls | Checked |
| W2 | Failed online downloads leave empty or partial files in the library. | Main window, tags, search | Checked |
| S2 | Cancelling an export leaves a partial package that looks complete. | Sort, export, import | Checked |
| S3 | Cancelling or failing an import leaves truncated audio files in the library. | Sort, export, import | Checked |
| S5 | Package entries with `..` are extracted outside the library (zip slip). | Sort, export, import | Checked |
| V2 | Changing a time field's unit can silently truncate the stored value. | Effects controls | Reported |
| U5 | OK in an effect dialog during preview can silently revert the change. | Undo/redo | Reported |
| X8 | Renaming a current-language translation overwrites another language's name in the tags DB. | Explorers, dialogs | Plausible |

**Medium**: crashes in rarer edge cases, UI out of sync with the model, wrong behaviour with a workaround.

| ID | Summary | Area | Status |
|----|---------|------|--------|
| X7 | File Explorer project filter goes stale, and refills reset the selection. | Explorers, dialogs | Checked |
| F9 | Copies/moves write tags to wrong paths if a directory name starts with the music directory's name. | File Explorer | Checked |
| T3 | Delete/Cut/Rename/Set-key shortcuts bypass the "not while playing" guard. | Project Explorer | Checked |
| S6 | Grid column sorting misplaces drops and Artist/Album values, misleads Up/Down. | Sort, export, import | Checked |
| S4 | File watcher is re-enabled before the import has run. | Sort, export, import | Checked |
| X4 | Import dialog checkboxes don't scroll, so wrong items get deselected. | Explorers, dialogs | Checked |
| X3 | Macro wait times over 1000 s crash the macro command dialog. | Explorers, dialogs | Checked |
| S1 | Projects whose file name starts with "Music" or "Sounds" can't be imported. | Sort, export, import | Checked |
| X6 | Selecting an error node in the File Explorer crashes. | Explorers, dialogs | Checked |
| X5 | Dropping a mode onto the project node throws and leaves a broken undo entry. | Explorers, dialogs | Checked |
| M2 | Light-effects source files are missing from Mono/Android project files. | master only | Checked |
| U4 | Undoing a URL change leaves the old text in the web radio editor; the next keystroke brings the undone URL back. | Undo/redo | Checked |
| X10 | Adding via an element editor or undoing a tree delete leaves the `ElementRepository` with the wrapper and without the sub-elements, breaking links. | Explorers, dialogs | Checked (sub-elements); Plausible (wrapper links) |
| E7 | After sorting a grid by column header, updates hit the wrong row. | Element editor lists | Reported |
| E8 | Background Artist/Album refresh task can run twice after drop/paste. | Element editor lists | Reported |
| T5 | "Paste as link" can link to an element deleted elsewhere. | Project Explorer | Plausible |
| P1 | "Playing" state can get stuck, disabling Undo/Redo and Settings. | Playback, threading | Plausible |
| P2 | Model checks run on the file-watcher thread, racing the UI thread. | Playback, threading | Plausible |

**Low**: minor/cosmetic items, the grouped "Minor" entries, resource leaks.

| ID | Summary | Area | Status |
|----|---------|------|--------|
| X9 | Minor: key dialog modifiers, multi-step undo, temp files, display and filter glitches. | Explorers, dialogs | Checked |
| W3 | Minor: Save As naming, tag language not saved, File Tags editor glitches. | Main window, tags, search | Checked |
| F4 | Minor: path prefix checks, trailing backslash, stale tags, stale cut clipboard. | File Explorer | Checked |
| T6 | Deleting several tree nodes creates one undo step per node. | Project Explorer | Checked |
| S7 | Minor: duplicate package entries, export/import edge cases, leftover temp files. | Sort, export, import | Checked |
| V3 | Minor: effect dialogs truncate trackbar values; random min can exceed max. | Effects controls | Reported |
| R1 | Closed editors are never released from `ElementChanges`. | Resource leaks | Reported |

## Lists in element editors (`ContainerControl` and subclasses)

### E1. Delete key removes the wrong element and corrupts the list (Checked)
- **Where:** `Ares.Editor.Controls/ContainerControl.cs:249-265` (`Grid_RowsRemoved`)
- **Problem:** the handler runs after the row has already been removed, so `Grid.Rows[e.RowIndex]` is the row *below* the deleted one. The element below is removed from the model instead of the selected one. When deleting the last row, the index is out of range and an exception is thrown. The grid is also never rebuilt afterwards, so the remaining rows' stored indices (`row.Tag`) go stale.
- **Repro:** list `[A, B, C, D]`, select B, press Delete. The grid shows `[A, C, D]` but the model is `[A, B, D]`. Selecting the last row and pressing Delete throws.
- **Note:** master commit `cc303a0` fixed the wrong-element and last-row parts but not the missing rebuild. Multi-row Delete and any later Delete/Edit still act on wrong indices there.
- **Fix:** set `AllowUserToDeleteRows = false`, handle the Delete key with `RemoveSelectedRows()` (the context-menu path, which rebuilds the grid and creates one undo step), and remove `Grid_RowsRemoved`.
- **Fixed (not verified in the running Editor):** done as described above, in `ContainerControl.AttachGridEvents`, so it applies to all four list editors. Covered by `ContainerControlTests`, which hosts a random-playlist control in a form and sends Delete through the grid's `OnKeyDown`. The red reproduced all three symptoms.
  - After a deletion, the row that moved into place is selected, so repeated Delete removes the following elements.
  - **Manual check:** see `MANUAL_TESTS.md`.

### E2. Undo of a non-contiguous delete restores the wrong order (Checked)
- **Where:** `Ares.Editor.Actions/ElementEditorActions.cs:734-748` (`RemoveContainerElementsAction.Undo`)
- **Problem:** only the smallest index is stored. Undo reinserts all removed elements next to each other from that index.
- **Repro:** `[A, B, C, D, E]`, select B and D, Delete via context menu, Ctrl+Z gives `[A, B, D, C, E]`.
- **Fix:** store each element's original index and reinsert in ascending order.

### E3. Dropping rows below the last row crashes (Checked)
- **Where:** `Ares.Editor.Controls/ContainerControl.cs:459-472` (`PerformDrop`)
- **Problem:** a drop on empty space sets `targetRow = Grid.RowCount`, then reads `Grid.Rows[targetRow]`, which throws `ArgumentOutOfRangeException`.
- **Fix:** use `ElementsContainer.GetGeneralElements().Count` as the target index when `targetRow == Grid.RowCount`.

### E4. Chance edits in random playlists / background-sound choices are not saved (Checked)
- **Where:** `Ares.Editor.Controls/ChoiceContainerControl.cs:62` (`CellEndEdit`), `:132` (`CellDoubleClick`)
- **Problem:** the code treats column 1 as Chance. Since the Artist and Album columns were added, Chance is column 3. No action is created, so the grid shows the new value while the model keeps the old one. Double-clicking Chance opens the element editor instead of editing.
- **Fix:** use the Chance column's index (better: compare against `ChanceColumn.Index`).

### E5. Delay edits in sequential containers are not saved (Checked)
- **Where:** `Ares.Editor.Controls/SequentialContainerControl.cs:121-126`
- **Problem:** same stale column indices as E4. Delays are columns 3/4, but the code checks 1/2.
- **Note:** already fixed on master in `a31da40`. Port that commit here.

### E6. Double-clicking a column header crashes (Checked)
- **Where:** `SequentialContainerControl.cs:179`, `ParallelContainerControl.cs:99`, `ChoiceContainerControl.cs:134`, `MacroControl.cs:143`
- **Problem:** `CellDoubleClick` fires with `RowIndex == -1` for headers, which is then used as an index.
- **Fix:** `if (e.RowIndex < 0) return;`

### E7. After sorting a grid by column header, updates hit the wrong row (Reported)
- **Where:** `ContainerControl.cs:594-605` (`Update`)
- **Problem:** `m_ElementsToRows` holds model indices but is used as visual row indices. It also rewrites `Rows[row].Tag`.
- **Repro:** random playlist C, A, B. Sort by Name, then change A's volume. Row "B" now shows "A" and is tagged as A.
- **Fix:** disable column sorting, or look rows up by `Tag`.

### E8. Background refresh task can run twice after drop/paste (Reported, timing-dependent)
- **Where:** `ContainerControl.cs:486-487`, paste handler
- **Problem:** `FireElementsImported` already refills the grid and starts the task, then `StartRefillTask()` is called again. The first continuation disposes the second task's token source, which can cause a NullReferenceException or misaligned Artist/Album values.

## Undo / redo and "unsaved changes"

### U1. Edits after Undo bypass the undo stack and the unsaved flag (Checked)
- **Where:** `Ares.Editor.Actions/Actions.cs:37` (`LastAction`)
- **Problem:** returns the last entry in the list even if it has been undone. Controls that merge slider/text changes into `LastAction` then modify the undone action.
- **Affected:** `VolumeControl`, `DelayableControl`, `RepeatableControl`, `FileVolumeControl`, `CutControl`, `WebRadioEditor`, `FileElementEditor`.
- **Repro:** save, move a volume slider, Ctrl+Z, move it again. Undo is disabled, Redo is enabled, and closing gives no save prompt, so the change is lost.
- **Fix:** return `m_Index > 0 ? m_Actions[m_Index - 1] : null`.
- **Fixed (not verified in the running Editor):** `LastAction` now returns `null` whenever there are undone actions (`m_Index < m_Actions.Count`), not only the topmost done action. This is stricter than the fix above: merging into `m_Actions[m_Index - 1]` would keep stale redo entries and leave Redo enabled after a new edit. Now the next edit after an Undo always goes through `AddNew`, which discards the redo entries and moves the index. Covered by the `LastAction_*` tests in `ActionsTests`. The controls themselves are unchanged.
  - Fixed together with U2: without it, this fix makes U2 reachable with a single slider (move, save, Ctrl+Z, move again gave no save prompt).
  - **Manual check:** see `MANUAL_TESTS.md` (U1 + U2).

### U8. Edit right after saving merges into the saved action (Checked)
- **Where:** `Ares.Editor.Actions/Actions.cs:37` (`LastAction`), `:65` (`SetCurrentAsNoChange`); same controls as U1.
- **Problem:** after a save, `m_NoChangeIndex == m_Index`. The merging controls (U1's list) merge the next edit into `LastAction`, the action that was just saved, without calling `AddNew`, so `m_Index` doesn't move and `IsChanged` stays false.
- **Repro:** move a volume slider, save, move the same slider again, close: no save prompt, the second change is lost. Ctrl+Z also reverts past the saved state.
- **Fix:** `LastAction` also returns `null` when `m_Index == m_NoChangeIndex`, so the first edit after a save is a new action.
- **Fixed (not verified in the running Editor):** done as described above. All `LastAction` callers (the U1 list) treat `null` as "create a new action via `AddNew`", so the first edit after a save moves the index and sets the unsaved flag; later edits merge into that new action as before. `SetCurrentAsNoChange` is only called by `MainForm.SaveProject`. Covered by `LastAction_RightAfterSave_IsNullSoTheNextEditIsANewAction` and `LastAction_AfterSaveAndNewEdit_IsTheNewAction` in `ActionsTests`.
  - **Manual check:** see `MANUAL_TESTS.md`.

### U2. Unsaved-changes flag can be wrong after undo + new edit (Checked)
- **Where:** `Ares.Editor.Actions/Actions.cs:45` (`AddNew`), `:65` (`SetCurrentAsNoChange`)
- **Problem:** "changed" is `m_Index != m_NoChangeIndex`. When `AddNew` discards redo entries that include the saved position, a later index can coincide with the old saved index.
- **Repro:** make 3 changes, save, Ctrl+Z once, make a different change. The editor reports no unsaved changes, and closing doesn't prompt.
- **Fix:** in `AddNew`, if `m_NoChangeIndex > m_Index` before truncating, set `m_NoChangeIndex = -1`.
- **Fixed (not verified in the running Editor):** done as described above, together with U1. Covered by the `IsChanged_*` tests in `ActionsTests` (the repro above, and the single-edit sequence move, save, Ctrl+Z, move).
  - **Manual check:** see `MANUAL_TESTS.md` (U1 + U2).

### U3. Editing one file's volume can overwrite other files (Checked)
- **Where:** `Ares.Editor.Controls/FileVolumeControl.cs:116`
- **Problem:** the merge check only compares `Elements[0]`. If the last action came from the multi-row Effects > Volume dialog, the merged edit is applied to every file in it.
- **Repro:** select rows A and B, Effects > Volume, OK. Open A's file editor and move fade-in. B gets A's values.
- **Fix:** only merge if the action has exactly one element and it is `m_Element`.
- **Fixed (not verified in the running Editor):** done as described above in `FileVolumeControl.Commit`. Covered by `FileVolumeControlTests`, which hosts the control in a form and changes the fade-in after a two-file `ElementVolumeEffectsChangeAction`. The red showed B getting A's fade-in, and Undo of the fade-in edit also reverting the dialog's volume. `CutControl` has the same `Elements[0]` check, but its cue actions are only ever created for one element, so it is not affected.
  - **Manual check:** see `MANUAL_TESTS.md`.

### U4. Undoing a URL change leaves the old text in the web radio editor (Checked)
- **Where:** `Ares.Editor/ElementEditors/WebRadioEditor.cs:60-86` (`Update` handles only Renamed/Removed/Played/Stopped), `Ares.Editor.Actions/ElementEditorActions.cs:418-422` (`WebRadioElementUrlChangeAction.Undo` fires `ElementChanged`, i.e. `ChangeType.Changed`)
- **Problem:** after Undo/Redo of a URL edit the model has the restored URL, but `urlBox` keeps showing the text from before the Undo. The next keystroke in the box commits the stale text plus the keystroke, so the undone change silently comes back. Saving without typing stores a URL different from the one shown.
- **Repro:** web radio with URL `a`, type `b` (URL `ab`), Ctrl+Z: the box still shows `ab` while the model has `a`. Type `c`: the URL becomes `abc`.
- **Fix:** handle `ChangeType.Changed` in `Update`: set `urlBox.Text = m_Element.Url` with `listen = false`.

### U5. Clicking OK in an effect dialog during preview may revert the change (Reported, timing-dependent)
- **Where:** `FileVolumeDialog.cs:88-101` and the same preview code in Pitch/Balance/VolumeDB/Tempo/Reverb/Speakers dialogs
- **Problem:** preview runs `Action.Do` and schedules `Action.Undo` for when playback ends. If that happens after the caller's `AddNew`, the model is reverted while the undo stack shows the change as applied.

### U6. Undo of "apply pitch/tempo/balance/volume-dB to all" corrupts the random range (Checked)
- **Where:** `Ares.Editor.Actions/EffectActions.cs:594-595` (`AllFileElementsIntEffectChangeAction.Undo`)
- **Problem:** copy-paste error. The second line assigns `MinRandomValue = m_OldMaxRandoms[i]`, so the min gets the old max and the max is never restored.
- **Repro:** files with random pitch 10..50. Click "all" next to pitch with other values, then Ctrl+Z. Every file now has min 50 and keeps the new max.
- **Fix:** `effect.MaxRandomValue = m_OldMaxRandoms[i];`
- **Fixed:** as proposed. All four subclasses share this `Undo`; covered by `AllFileElementsIntEffectChangeActionTests` (pitch, tempo, balance, volume dB). No GUI change, so no manual test.

### U7. Undoing a file-tag change removes tags the files already had (Checked)
- **Where:** `Ares.Editor.Actions/TagActions.cs:83` (`ChangeFileTagsAction.Undo`), with `Ares.Editor/Dialogs/FileTagsDialog.cs:229-246`
- **Problem:** the dialog records a tag as "added" whenever it ends up checked, even if some or all files already had it. Undo removes every "added" tag from every file, and re-adds every "removed" tag to every file.
- **Repro:** select files X (has tag T) and Y (doesn't). T shows as indeterminate. Check it, OK, then Ctrl+Z. T is removed from X too. The same happens with a single file if you uncheck and recheck a tag.
- **Impact:** the tags database is shared and not part of the project file, so closing without saving doesn't bring the tags back.
- **Fix:** at construction, compute per file which tags are really added (not present before) and really removed (present before), and undo only those.
- **Fixed:** the `ChangeFileTagsAction` constructor looks up, per tag and language-independently (`GetAllFilesWithAllTags`), which files have it, and stores per file the tags to remove/re-add on Undo. `Do` is unchanged. Covered by `ChangeFileTagsActionTests`, which run on a fresh tags DB in a temp directory (`Ares.Tests` now copies the x86 `SQLite.Interop.dll` into its output). No GUI change, so no manual test.
- **Not fixed here (minor, pre-existing):** `RemoveFileTags` writes a "removed tag" (downvote) record, so undoing an added tag leaves such a record, and undoing a removal never deletes the downvote records that `Do` wrote for files which didn't have the tag. These only affect what is uploaded to the global tags DB.

## Project Explorer (tree)

### T1. A short drag onto itself makes an element disappear (Checked)
- **Where:** `Ares.Editor/ProjectExplorer.cs:2209` (`projectTree_DragDrop`), `:1728` (`IsImportPossible`), `:2145` (source deletion after a Move)
- **Problem:** nothing prevents dropping an element onto itself or onto one of its own descendants. The drop imports a copy *into* the dragged element, then the Move deletes the original, which takes the new copy with it.
- **Repro:** click a container (e.g. a sequential list), move the mouse a few pixels so a drag starts, and release over the same node. The element vanishes from the tree. Two Ctrl+Z steps bring it back.
- **Fix:** in `CheckAllowedDrop` and `projectTree_DragDrop`, reject targets that are a dragged node or a descendant of one.
- **Fixed (not verified in the running Editor):** only for Move, the effect that deletes. The decision is in `TreeDropRules.AllowedEffect` (`Ares.Editor.Controls/GUIExtensions/TreeDropRules.cs`). `projectTree_MouseMove` keeps the dragged nodes in `m_DragNodes` during `DoDragDrop`. `CheckAllowedDrop` turns Move into None there, and `projectTree_DragDrop` refuses such a drop, so `DoDragDrop` doesn't return Move and nothing is deleted. Copy into the dragged node stays allowed, as does Link (but see the note on links below). Covered by `TreeDropRulesTests`.
- **Not fixed here:** Link-dropping a container onto itself or a descendant still creates a reference to itself. See T7.

### T2. Drag-move deletes elements that could not be dropped (Checked)
- **Where:** `ProjectExplorer.cs:2145-2153`
- **Problem:** after a Move, every dragged node is deleted, even the ones `IsImportPossible` rejected at the target.
- **Repro:** select mode A and a mode element from mode B, drag them onto mode C. Only the mode element is copied to C, but mode A is deleted too.
- **Fix:** have the drop report which elements were imported, and only delete those. Or refuse the Move if not all of them can be imported.
- **Fixed (not verified in the running Editor):** `projectTree_DragDrop` records, per dragged element, whether its copy was added at the target (`m_AddedAtDropTarget`). After a Move, `projectTree_MouseMove` deletes only the nodes `TreeDropRules.NodesToRemoveAfterMove` returns: those that were added. If the drop result is missing or doesn't match the dragged nodes, nothing is deleted. So a drag into a second Editor process now acts as a copy: the source stays. Undo is unchanged (one step per added and per deleted element, as before). Covered by `TreeDropRulesTests`.

### T3. Keyboard shortcuts bypass the "not while playing" guard (Checked; consequences not verified)
- **Where:** `ProjectExplorer.cs:1430-1484` (`projectTree_KeyDown`)
- **Problem:** the context menu disables Delete/Cut/Rename/Set key while the node is playing (`UpdateContextMenuDueToPlaying`, `:1361`), and Undo/Redo are disabled during playback. Delete, Ctrl+X, F2 and F3 don't check this, so a playing element can be deleted or changed.
- **Also:** Delete with no selected node dereferences `SelectedNode.Parent` (`:1464`).
- **Fix:** apply the same `IsNodePlaying` check in `KeyDown`, and guard against a null `SelectedNode`.

### T4. Setting a key with F3 / "Set key" resets the trigger's fade settings (Checked)
- **Where:** `ProjectExplorer.cs:921-952` (`SelectModeElementKey`)
- **Problem:** the new key trigger copies only `StopMusic`/`StopSounds` from the old key trigger. `FadeMusic`, `CrossFadeMusic`, `FadeMusicTime`, `FadeSounds` and `FadeSoundTime` fall back to defaults. If the old trigger was not a key trigger, even `StopMusic`/`StopSounds` are reset to false (`:948`), including values set by "Set fading for all triggers".
- **Repro:** give an element a key and cross-fade of 2000 ms in the trigger editor, then press F3 and choose another key. The cross-fade is gone.
- **Fix:** copy all stop/fade properties from the old trigger, whatever its type.

### T5. "Paste as link" can link to a deleted element (Plausible)
- **Where:** `ProjectExplorer.cs:1622-1658` (`PasteElementsAsLink`)
- **Problem:** `m_ExportItems` is only cleared when deleting from the tree. Deleting the copied element elsewhere, e.g. from a container editor's grid, leaves it in place.
- **Repro:** copy element X in the tree, delete X in its parent's editor grid, then Paste as link. A reference to a deleted element is created.

### T6. Minor (Checked)
- Deleting several selected tree nodes creates one undo step per node (`DeleteElements`, `:881`).

### T7. A self-linking container crashes or hangs the Player (Checked)
- **Where:** `Ares.Playing/Player.cs:233-240` (`ElementPlayerBase.VisitReference`, follows references without a cycle guard), with `:578` (`VisitSequentialContainer`) and `:589` (`VisitParallelContainer`). Created in the Editor by "Paste as link" (`Ares.Editor/ProjectExplorer.cs:1637-1656`, `PasteElementsAsLink`) and by a Link drag (Ctrl+Shift) onto the node itself or a descendant (`projectTree_DragDrop`, Link branch at `:2243`). `IsImportPossible` (`:1728`) and `AddLink` (`:1772`) have no cycle check.
- **Problem:** a container can contain a reference to itself (directly, or indirectly: A links B, B links A). The Editor's own traversals and the model checks are cycle-guarded, so the Editor doesn't crash, but no model check warns either. The Player (and the Editor's preview) follows the reference:
  - Sequential list A = [link to A], or only empty/zero-delay non-playable elements before the link: `Next` → `VisitReference` → `VisitSequentialContainer` → `Next` … recurses synchronously until a `StackOverflowException` kills the process. It can't be caught.
  - Parallel container A = [file, link to A]: every level starts another sub-player on the thread pool. The number of players and streams grows without limit, so CPU and memory run away and the Player effectively hangs.
  - Sequential A = [file, link to A] only plays forever (like an endless repeat), without a crash.
- **Repro:** create a sequential list A in a mode, copy A in the Project Explorer, right-click A > Paste as link. Save, open the project in the Player and trigger A: the Player terminates. With a parallel container containing a file and a link to itself, the Player hangs.
- **Impact:** the Player dies or hangs during a session, from a project the Editor accepts without a warning.
- **Fix options:**
  - Editor: refuse links whose referenced element (following references) contains the target container, or is the target itself, in `IsImportPossible` / `AddLink`. That covers paste and drag.
  - `Ares.ModelChecks`: a warning or error for reference cycles, so existing projects are flagged.
  - Player: a recursion guard in `VisitReference` (skip a reference whose element is already on the current playing path).

## File Explorer (files on disk)

### F1. "Delete" on the root node deletes the whole music or sounds folder (Checked) — data loss
- **Where:** `Ares.Editor/FileExplorer.cs:903-947` (`DeleteFiles`), root node set up at `:156-159`, context menu `:550-566`
- **Problem:** the root node ("Music"/"Sounds") has the same context menu as files and folders, and Delete is never disabled. Its relative path is empty, so the path becomes the library folder itself, and `Directory.Delete(MusicDirectory, true)` runs after one "Really delete?" prompt. The deletion is permanent (no Recycle Bin). The tags database lives in the music folder, so the delete probably fails part-way on that locked file, after many files are already gone. The root is also selected by default after every refresh, and a multi-selection containing it collapses to it.
- **Repro:** right-click "Music" > Delete > Yes. Don't try this on a real library.
- **Fix:** disable Delete/Cut for the root node, and refuse in `DeleteFiles` if any path equals the library root. Consider deleting to the Recycle Bin (`Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(..., RecycleOption.SendToRecycleBin)`).
- **Also (user request): disable drag & drop within the Music and Sounds explorers.** A slightly-moved click easily drags a file or folder onto another folder, which moves it on disk. That breaks the references in the `.ares` project files (see F5), and it also brings the F2/F3 overwrite and stale-path problems. This is extremely annoying in practice. Make the File Explorer tree reject drops from itself (`DragOver`/`DragDrop` in `FileExplorer.cs`, `DropFiles` at `:828`). Keep dragging *out* of the File Explorer into the Project Explorer and element editors, since that's how files are added to the project. Moving files stays possible via Cut/Paste.
- **Fixed (not verified in the running Editor):**
  - `FileOperations.ContainsLibraryRoot` is unit-tested.
  - Delete and Cut are disabled in the context menu when the selection contains a library root. `DeleteFiles` and `CutFiles` (also reached via Ctrl+X) refuse such a selection.
  - The File Explorer rejects drops whose data comes from a File Explorer (`FileSource.LocalFileSystem`). That covers drops within one explorer and between the Music and Sounds explorers.
  - `DropFiles` refuses to move a library root, for example when the library folder is dropped in from Windows Explorer or pasted. Error nodes (no `Tag`) are skipped when collecting the selected paths.
  - Recycle Bin deletion is not part of this fix.
  - Known limits: only exact root paths are caught. A folder that contains the other library's root (Sounds nested inside Music) can still be deleted or moved, and so can a path with mixed `/` and `\` separators.
  - The Project Explorer never accepted file drops; only element editors do.
  - **Manual check:** see `MANUAL_TESTS.md`.

### F2. Copying files silently overwrites files with the same name (Checked) — data loss
- **Where:** `Ares.TagsImport/FileOperations.cs:120` (`File.Copy(..., true)`) and `:253` (`CopyDirectory`); fix at `:95` / `:140` (`GetFreeCopyTargetPath`)
- **Problem:** copy or paste into a folder that already contains a file with the same name overwrites it without asking. Copying a folder onto a same-named folder merges and overwrites.
- **Repro:** copy `AlbumA/01 Intro.mp3` into `AlbumB/`, which has its own `01 Intro.mp3`. AlbumB's file is replaced.
- **Fix:** detect conflicts first and ask (overwrite / skip / rename).
- **Correction:** a folder copied onto a same-named folder did not merge or overwrite. `CopyDirectory` silently skipped it, but the source files' tags were still added to the existing files with the same names in the tags DB. The same happened for overwritten files.
- **Fixed (not verified in the running Editor):** a copy never overwrites. If the name is taken by a file or folder, the copy gets the next free name `name (2).ext`, `name (3).ext`, ..., like Windows Explorer's "keep both files". Folder names are numbered as a whole (`Vol. 2 (2)`). Tags are copied to the new name. No prompt, no new strings. Moves are unchanged: they still fail on a name conflict (see F3). Copying into the item's own folder is still a no-op. Unit tests: `FileOperationsCopyTests`. **Manual check:** see `MANUAL_TESTS.md`.

### F3. A failed or cancelled move leaves project references and tags pointing to old paths (Checked)
- **Where:** `Ares.TagsImport/FileOperations.cs:68-143` (`DoCopyOrMove`), called from `Ares.Editor/FileExplorer.cs:857` (`DropFiles`)
- **Problem:** project paths and tag-database paths are adapted only after the whole loop. If a move fails part-way (`File.Move` throws when the target exists, or a file is locked) or the user cancels, the files already moved are never adapted. Their project elements show as missing, and their tags are lost, because tags are keyed by path.
- **Repro:** move folder X, which contains `a.mp3` and `b.mp3`, into a folder that already contains `b.mp3`. `a.mp3` moves, then the move of `b.mp3` throws. Elements using `a.mp3` now point to the old path.
- **Fix:** adapt paths in a `finally` block for the files that were actually moved, or pre-check conflicts before moving anything.
- **Correction:** moving a single folder can't fail part-way: `Directory.Move` moves it as a whole or not at all. A move fails part-way when several files or folders are selected, e.g. `a.mp3` and `b.mp3` cut together and pasted into a folder that already has a `b.mp3`.
- **Fixed (not verified in the running Editor):** a file or folder is recorded as moved only after `File.Move`/`Directory.Move` (or the copy) succeeded. Project paths (open project only, see F5; marking the project as changed: see F6) and tags are adapted in a `finally` block for exactly the recorded files, so after an error or a cancel, the moved files keep their tags and project paths, and the others are unchanged. Copies also get their tags in the `finally` block; a folder copy that was cancelled half-way gets no tags. Unit tests: `FileOperationsMoveTests` (temp folders and a temp tags DB). **Manual check:** see `MANUAL_TESTS.md`.
  - Known limit: if adapting the tags itself fails (tags DB error) after a failed move, its error replaces the move's error message.

### F4. Minor (Checked)
- `DropFiles` (`FileExplorer.cs:828`) uses a plain `StartsWith` to detect "parent into child". Moving folder `Rock` into `Rock2` is wrongly refused. Compare with a trailing separator.
- `DeleteFiles` updates the tags database only after all deletions succeed. If one fails, tags for the files already deleted stay in the database.
- Paths are cut with `Substring(basePath.Length + 1)` (`FileExplorer.cs:930`, `FileOperations.cs` `AdaptTags`). If the music directory setting ends with a backslash, the first character of each relative path is dropped, and tag updates miss.
- After a cut-and-paste, the clipboard still holds the "cut" list, so a second paste tries to move files that no longer exist.

### F5. Moving files breaks references in every project except the open one (Checked)
- **Where:** `Ares.TagsImport/FileOperations.cs:126` (`AdaptElementPaths`, `:169-175`)
- **Problem:** after a move, element paths are adapted only in the project currently open in the Editor. If no project is open, nothing is adapted. All other `.ares` files that use the moved files or folders keep the old paths and show them as missing, with no warning. Tags are adapted, since the tags DB is global. This was the main damage of the accidental drag & drop moves (see F1). Cut/Paste still causes it on purpose.
- **Repro:** projects A and B both use `Music\Rock\01.mp3`. With A open, cut `Rock` and paste it into `Music\Old`. A is adapted, but B now references a missing file.
- **Fix (options):** warn before a move that other projects aren't updated. Or let the user pick project files or a folder of `.ares` files to adapt as well. At minimum, the File Explorer's "missing files" check in the error window helps afterwards.

### F6. After a File Explorer move, the project is not marked as changed, so the adapted paths are lost (Checked) — silent project corruption
- **Where:** `Ares.TagsImport/FileOperations.cs:213-233` (`AdaptElementPaths`, sets `element.FilePath` at `:229`), called from the task started in `Ares.Editor/FileExplorer.cs:857` (`DropFiles`, continuation `:858-867`); unsaved guard `Ares.Editor/MainForm.cs:513` (`SaveCurrentProject`), title `*` at `:471`.
- **Problem:** after a move (cut/paste or a drop from Windows Explorer), `AdaptElementPaths` changes the open project's file elements directly on the worker thread. It adds no action (`Actions.Instance.AddNew`) and fires no `ElementChanges`. The unsaved guard and the title `*` only check `Actions.Instance.IsChanged`, and the continuation only refreshes the file tree. So the project is not shown as changed and closing it doesn't ask to save. The `.ares` file keeps the old paths, and after reopening, the moved files are missing (in a live session, they silently don't play). This happens on every successful move and predates F3, which only extends it to partial moves. Also: open element editors and the Project Explorer can show stale paths, and the project is changed from a background thread while the UI or model checks may read it. Not the same as F5 (other projects).
- **Repro:** open a saved project with no other edits whose playlist uses `AlbumA\a.mp3`. Cut `a.mp3`, paste it into `AlbumB`: no `*` in the title. Close the project: no save prompt. Reopen: the element points to `AlbumA\a.mp3`, which is missing.
- **Fix (options):** in the continuation on the UI thread, mark the project as changed (e.g. a marker action via `AddNew`, or set `m_Project.Changed` and let the guard check it as W1 proposes). Better: let the worker only collect the moved pairs, and apply the path changes on the UI thread as one undoable action that fires `ElementChanges`.
- **Fixed (not verified in the running Editor):** `FileOperations.CopyOrMoveAsync` takes a collection that receives every element whose path was adapted, also after a failed or cancelled move. The continuation in `DropFiles` (UI thread) calls the new `Actions.SetChangedNotUndoable()` if any element was adapted, and fires `ElementChanges.ElementChanged` for each. `SetChangedNotUndoable` sets the saved index to -1 (like U2), so the project stays unsaved even if undo/redo returns to the old saved position, until the next save. The move itself stays non-undoable. After it, the next slider/text edit is a new undo step, not merged into an action from before the move (as U8 does after a save). The continuation resets the tree lock in a `finally`, and `CopyOrMoveAsync` throws `ArgumentNullException` without a collection. Unit tests: `ActionsTests.SetChangedNotUndoable_*`, `ActionsTests.LastAction_*SetChangedNotUndoable*`, `FileOperationsMoveTests.Move_*Reports*`, `FileOperationsCopyTests.CopyOrMoveAsync_WithoutAdaptedElementsCollection_Throws`. **Manual check:** see `MANUAL_TESTS.md`.
  - Also fixed (pre-existing, found in review): `AdaptElementPaths` used `new FileLists()`, which drops elements with a path already seen (`DuplicateRemoval.PathBased`). If the same file was in two playlists, only the first element was adapted and the other kept the old, now missing path. It now uses `DuplicateRemoval.IdBased`. Test: `Move_TwoElementsUseTheSameFile_AdaptsAndReportsBoth`.
  - Known limits: the paths are still changed on the worker thread (only the flag and notifications run on the UI thread). An open file editor (`FileElementEditor`) doesn't refresh its path label on `Changed`, so it shows the old path until reopened. The error window's model checks aren't re-run after a move. Moves between the music and the sounds directory: see F7.

### F7. A move between the music and the sounds directory breaks element paths and drops tags (Checked) — silent project corruption
- **Where:** `Ares.Editor/FileExplorer.cs` `PasteFiles` (`:1090-1097`) and the Windows Explorer drop path into `DropFiles` (`:815`, `:820`), neither checks the source library; `Ares.TagsImport/FileOperations.cs` `AdaptElementPaths` (`newPath.StartsWith(basePath)`, `:231`) and `AdaptTags` (`:183-192`).
- **Problem:** the cut list holds full paths (`GetFilesForClipboard`, `:1024`), so a cut in the Music File Explorer can be pasted into the Sounds File Explorer (and vice versa), and a file from the music directory can be dropped from Windows Explorer onto the Sounds explorer. The file is moved. `AdaptElementPaths` skips every element whose new path is outside its own library (`SoundFileType` is not changed), so these elements keep the old, now missing path. No element is adapted, so F6's fix doesn't mark the project as changed and nothing is shown. `AdaptTags` removes the moved files' tags from the shared tags database (the target is outside the music directory), and moving the file back doesn't restore them.
- **Repro:** a playlist uses `Music\AlbumA\a.mp3`, which has a tag. In the Music File Explorer cut `a.mp3`, in the Sounds File Explorer paste it into the root. The file is in the sounds directory, the playlist entry is missing (no `*`), and the tag is gone, also after cutting the file back.
- **Fix (options):** refuse moves across libraries in `DropFiles` (copy only, with a message), or adapt `SoundFileType` and the path. Rare, since it takes a deliberate cross-library cut/paste.
- **Fixed (not verified in the running Editor):** `DropFiles` refuses a move (cut/paste or a move-drop from Windows Explorer) if any source lies in the music directory and the target in the sounds directory, or vice versa, and shows the new message `MoveAcrossLibraries` (English and German). Nothing is moved, so tags and element paths stay valid. Copies across the libraries are still allowed, as are moves from outside both libraries. Adapting the move was rejected: only music files have tags (keyed by the path relative to the music directory), so tags can't follow a file into the sounds directory, and changing an element's `SoundFileType` would silently change how it plays (volume channel, music list behaviour) and still break other projects (F5). The decision is `FileOperations.IsMoveAcrossLibraries` (if one library lies inside the other, the inner one counts). Unit tests: `FileOperationsTests.IsMoveAcrossLibraries_*`. **Manual check:** see `MANUAL_TESTS.md`.
  - Known limit: `FileOperations.CopyOrMoveAsync` itself still removes tags on a move out of the music directory; only `DropFiles` guards it.
  - Also fixed (found in review): a drop from Windows Explorer always reported `DragDropEffects.Move` back to Explorer, also when `DropFiles` refused it (F7, F1's library-root guard, parent into child, missing target) or skipped files (a file dropped into its own folder). For a move, Explorer may then delete the source itself, so a refused move could lose the file. Now `DragDrop` reports `None` for every drop that starts nothing, and for every move, because Ares moves the files itself (shell "optimized move"). `DragOver` already shows "not allowed" for moves the F1/F7 guards refuse, and error nodes (no tag) are refused instead of crashing. GUI-only, built on the tested `ContainsLibraryRoot`/`IsMoveAcrossLibraries`; manual steps in `MANUAL_TESTS.md` (F7 step 3, F1 step 8).

### F8. Deleting or moving a folder that contains the other library deletes or moves that whole library (Checked) — data loss, nested libraries only
- **Where:** `Ares.TagsImport/FileOperations.cs` `ContainsLibraryRoot` (only exact matches of a root), used by `Ares.Editor/FileExplorer.cs` `DeleteFiles` (`Directory.Delete(file, true)`), `CutFiles`, the context-menu state and `DropFiles`; `IsMoveAcrossLibraries` sees such a folder as part of the outer library.
- **Problem:** if one library lies at least two levels inside the other (e.g. music `D:\RPG`, sounds `D:\RPG\Audio\Sounds`), the outer File Explorer shows `Audio` as an ordinary folder. Delete is enabled and permanently deletes `Audio` including the whole sounds library (no recycle bin). Cut/Paste moves `Audio` with the sounds library into another music folder: the sounds setting now points to a missing directory, and the sound elements are not adapted (their new path is outside the configured sounds directory). F1's guard only protects the roots themselves; a root one level deep is the root node itself and is protected.
- **Repro:** set music `C:\AresTest\Music`, sounds `C:\AresTest\Music\Audio\Sounds`. In the Music File Explorer, right-click `Audio` > Delete, confirm: the sounds library is gone.
- **Fix:** let `ContainsLibraryRoot` also match ancestors of a root (a path that is a root or contains one), so Delete/Cut are disabled and drops are refused.

### F9. Tags are copied or moved to wrong paths when a directory's name starts with the music directory's name (Checked)
- **Where:** `Ares.TagsImport/FileOperations.cs` `AdaptTags` (`entry.Key/Value.StartsWith(basePath)` without a separator, then `Substring(basePath.Length + 1)`).
- **Problem:** a path in a sibling folder whose name starts with the music directory's name counts as inside the music directory, and its relative key loses the folder name's rest. With music `D:\Audio` and sounds `D:\Audio Sounds`, copying `D:\Audio\x.mp3` into the sounds root copies its tags to the key `Sounds\x.mp3`, i.e. to the music file `D:\Audio\Sounds\x.mp3` (wrong tags if it exists, otherwise an orphan entry that a later file inherits). A copy back from sounds copies the tags of `D:\Audio\Sounds\...` to the new file. A move dropped from Windows Explorer out of `D:\Audio Backup\Rock\a.mp3` moves the tags of `D:\Audio\Backup\Rock\a.mp3`. Needs such directory names and a matching relative path, so rare. The trailing-separator variant (setting ends with `\`) is listed in F4.
- **Fix:** compare with the root plus a separator (as `IsMoveAcrossLibraries` does) and trim trailing separators from the setting.

## Main window, tag editors, online audio search

### W1. Export packs the last saved project file, not the current state (Checked)
- **Where:** `Ares.Editor/MainForm.cs:1102` (`exportToolStripMenuItem_Click`)
- **Problem:** export saves first only if `m_CurrentProject.Changed` is true. That flag is set only for new projects and by a few grid edits (`ChoiceContainerControl.cs:159/168`, `SequentialContainerControl.cs:199/208`). Normal edits go through `Actions` and only set `Actions.Instance.IsChanged`. The exporter then zips the project file from disk (`Ares.ModelChecks/ImportExport.cs:375-378`) but collects the audio files from the in-memory project (`:386`).
- **Repro:** open a saved project, add a file element, Export without saving. The package contains the new audio file but the old project file without the element. Unsaved deletions are also missing.
- **Fix:** check `Actions.Actions.Instance.IsChanged || m_CurrentProject.Changed` (the same check the title bar and close prompt use).

### W2. Online audio downloads: failures leave broken files in the library (Checked)
- **Where:** `Ares.Editor/AudioSourceSearchWindow.cs:463-512` (stubs), `:523-590` (`DeployRequiredFilesForSearchResults`), `Ares.AudioSource/ISearchResult.cs:208-225` (`Download`)
- **Problem:** a drag creates empty stub files in the library, and the actual download runs after the drop. If a download fails, the error is shown (with the "search error" text) but the empty stub stays, and the project element points to it. If the connection drops mid-download, `WebClient.DownloadFile` leaves a partial file. `Download` only re-downloads empty files, so a partial file is kept permanently. The progress dialog's cancel token is never checked, so cancel does nothing.
- **Fix:** download to a temp file and rename on success; delete the stub on failure; report failures using the deployment results (currently ignored, `:576`).
- **Minor:** progress is increased twice per file (`ISearchResult.cs:222` and `AudioSourceSearchWindow.cs:566`).

### W3. Minor (Checked)
- `SaveProjectAs` (`MainForm.cs:569`) sets the new file name before saving. If the save fails, the project keeps the new name, and the next Ctrl+S writes there without asking.
- Changing the tag language in the Tags editor (`TagsEditor.cs:80-93`) sets `m_Project.TagLanguageId` directly, so the project isn't marked as changed and the new language isn't saved unless something else changes.
- File Tags editor: adding a tag whose name already exists in the category does nothing (`FileTagsEditor.cs:507-540`). The existing tag isn't assigned to the selected files and no message is shown.
- File Tags editor: checking or unchecking a tag (`tagsBox_ItemCheck`, `:490`) writes to the tags database without catching `TagsDbException`, so a database error crashes the editor.

## Project Explorer, File Explorer filters, dialogs (agent review)

### X1. Undoing a tree delete inside a container restores the wrong element (Checked) — data loss
- **Where:** `Ares.Editor.Actions/ElementActions.cs:333-336` (`DeleteElementAction` constructor), `:351-352` (`Undo`)
- **Problem:** `m_Index` is the node's index in the tree, but the tree does not show file elements (`ProjectExplorer.cs:261`). The constructor uses it as a model index (`GetGeneralElements()[m_Index]`), so it stores the wrong element if file elements come before the deleted one. `Do` removes the correct element (by Id). `Undo` re-inserts the wrong one at the wrong index. Then `ElementChanged` rebuilds the node from the model, so the tree shows the broken state too.
- **Repro:** a sequential list L containing `[file F, list S]`. Delete S in the tree, then Ctrl+Z. L now contains F twice (the same wrapper object), S is gone, and the tree shows nothing under L.
- **Fix:** store the model element and its model index (look it up by `(node.Tag as IElement).Id`). Keep the tree index separately for the node.
- **Fixed:** `DeleteElementAction` looks up the model index by the node element's Id (`m_ElementIndex`) and uses it for the stored element and for `InsertGeneralElement` in `Undo`; `m_Index` stays the tree index. Tests: `Ares.Tests/Editor/Actions/DeleteElementActionTests.cs`. The tree refresh after undo is GUI-only: see `MANUAL_TESTS.md`.

### X2. After undoing an "add", the removed node stays selected and Move Up/Down crash (Checked)
- **Where:** `ProjectExplorer.cs:805-812` (`AddModeElement` selects the new node), `MultiSelectTreeview` keeps its own `m_SelectedNode`. Crashes at `ProjectExplorer.cs:2333`/`:2372` (`MoveUp`/`MoveDown`) and `:2451`/`:2418` (`CanMoveUp`/`CanMoveDown`)
- **Problem:** undoing an add removes the node from the tree, but nothing clears the selection. `SelectedNode` is then a detached node with `Parent == null`, and code that uses `SelectedNode.Parent.Tag` throws.
- **Repro:** in a mode that already has elements, add a random list (it is selected and Move Up is enabled). Press Esc to skip the rename, Ctrl+Z, then click Move Up: NullReferenceException. The same happens without clicking: move some mode element, add a new element, then Ctrl+Z until the move is undone. `ModeElementMoveAction.Undo` calls `AdaptMoveButtons` → `CanMoveUp` → NRE in the middle of the undo.
- **Also (Plausible):** keyboard commands (Ctrl+V, F2) on the detached node act on an element that is no longer in the project.
- **Fix:** in the add/remove actions (or after every undo/redo), select the parent if the selected node is no longer in the tree. Guard `SelectedNode.Parent` in `MoveUp`/`MoveDown`/`CanMove*`.

### X3. Macro "wait time" over 1000 s crashes the macro command dialog (Checked)
- **Where:** `Ares.Editor/Dialogs/MacroCommandDialog.cs:77` (`SetData`), `:186` (`waitUnitCombo_SelectedIndexChanged`). `waitTimeUpDown.Maximum` is 1,000,000 (`MacroCommandDialog.Designer.cs:103`)
- **Problem:** the up-down holds the value in the selected unit, but its maximum is fixed. `SetData` always switches to ms and sets `Value = TimeInMillis`. Switching the unit converts the value without clamping. The `NumericUpDown.Value` setter throws `ArgumentOutOfRangeException` in both cases.
- **Repro:** add a macro command "Wait", unit minutes, value 20, OK (saved as 1,200,000 ms). Double-click the command to edit it: exception. Or type 20 in minutes and switch the unit to ms.
- **Also:** in `okButton_Click` (`:302`), `value * 60000` overflows `int` above about 35,791 minutes. Switching ms → s/min truncates (1500 ms → 1 s), as in V2.
- **Fix:** store the time in ms and choose a unit on load that fits. Clamp, or adjust `Maximum` per unit.

### X4. Import dialog: checkboxes don't scroll with the list (Checked; not run)
- **Where:** `Ares.Editor/Dialogs/ImportDialog.cs:55-76` (`SetElements`)
- **Problem:** each checkbox is a child control placed at `ItemHeight * i` inside an owner-drawn `ListBox` (134 px high, about 10 items). The ListBox scrolls its items but not child controls. With more than about 10 importable elements, the extra checkboxes are outside the visible area. After scrolling, the visible checkboxes sit next to other items.
- **Repro:** import an export file or project with 15 modes. Items 11-15 cannot be deselected (all importable items are selected by default). Scroll down and uncheck the box next to item 13: item 3 is deselected.
- **Fix:** use a `CheckedListBox` (items that can't be imported shown greyed and not checkable), or a `ListView` with checkboxes.

### X5. Dropping a mode onto the project node throws and leaves a broken undo entry (Checked)
- **Where:** `ProjectExplorer.cs:1842` (`AddImportedElement`, `IProject` branch)
- **Problem:** it passes `SelectedNode` instead of `parent` to `AddModeAction`. In import and paste these are the same node. In drag & drop, `SelectedNode` is the dragged mode node, so `m_ProjectNode.Tag as IProject` is null and `Do` throws. `Actions.AddNew` adds the action to the list before calling `Do` (`Actions.cs:51-54`), so the broken action stays on the undo stack, and its `Undo` throws again.
- **Repro:** Ctrl+drag (copy) a mode onto the project root node. No mode is added, and Ctrl+Z then throws.
- **Fix:** use `parent`. In `AddNew`, consider adding the action only after `Do` succeeded.

### X6. Selecting an error node in the File Explorer crashes (Checked)
- **Where:** `FileExplorer.cs:377-378` (`updateInformationPanel`), error nodes created at `:251`
- **Problem:** when a folder can't be read, `FillTreeNode` adds a node with the exception text and no `Tag`. `updateInformationPanel` (called from `AfterSelect`) does `node.Tag as DraggedItem` and then `item.RelativePath` without a null check. Starting a drag on that node also puts `null` into the dragged list (`:282`).
- **Repro:** set the music directory to a folder that doesn't exist, or one with a subfolder you have no access to (e.g. a drive root with `System Volume Information`). Click the red error node: NullReferenceException.
- **Fix:** `if (item == null) { informationBox.Text = String.Empty; return; }`, and skip nodes without a `DraggedItem` tag when dragging.

### X7. Project filter in the File Explorer goes stale or resets the tree (Checked)
- **Where:** `FileExplorer.cs:115-118` (`SetProject`), `:46-67` (`ElementChanged`), `:164` (`ReFillTree` selects the root)
- **Problem:**
  - `SetProject` doesn't refill the tree. After opening another project or closing the project, a "used"/"unused" filter still shows the files of the previous project until something else triggers a refill. The info panel isn't refreshed either.
  - With auto-update on, every `Changed`/`Removed` element event (any add/delete/edit in the project, including slider edits) rescans the whole library and searches the project for every file. The refill also resets the selection to the root and loses the scroll position.
  - The refill only uses the change type of the first event in a burst (`updatePending`). If that is e.g. `Renamed`, a following `Changed` in the same burst doesn't refill.
- **Fix:** call `ReFillTree()` (and `updateInformationPanel()`) in `SetProject`. Keep the selection across `ReFillTree` (save the selected relative paths, as is already done for expansion). Refill only on structural changes, or debounce.

### X8. Renaming a translation in the current language overwrites another language (Plausible)
- **Where:** `Ares.Editor/Dialogs/AddTranslationDialog.cs:44-62` (`SetData`), called from `TagsEditor.cs:819`
- **Problem:** the dialog leaves the current language out of the language combo. If the translation to rename belongs to the current language, `selLangId` isn't found and the dialog silently selects the first other language. OK then writes the text into that language.
- **Repro:** Tags editor, select a tag, select the translation entry of the current language, Rename, OK. The first other language's name is replaced with the current-language text. Not verified that the current language's entry appears in the translations list.
- **Fix:** include the current language when renaming, or disable Rename for it (it can be renamed in the main list).
- **Also:** `SetData` throws (`SelectedIndex = 0` on an empty combo) if only one language exists. The caller currently prevents this (`m_Languages.Count < 2`).

### X9. Minor (Checked)
- `KeyDialog` (`KeyDialog.cs:38-50`) accepts the first key-down event, including Shift, Ctrl and Alt alone. Pressing Shift (e.g. when trying Shift+F1) assigns "ShiftKey". Alt+F4 assigns "Menu" instead of closing.
- `AddScenario` (`ProjectExplorer.cs:774`) creates 4 separate undo steps (plus renames). Undoing a scenario takes several Ctrl+Z presses, and partial undo leaves a half-built scenario.
- Undoing an "add element" (`AddModeElementAction`, `AddElementAction`, `AddSoundChoiceAction`) doesn't notify removal, so the editor that opened automatically after the add stays open for an element that is no longer in the project. The element also stays in the `ElementRepository`, and model checks are not rerun.
- Each imported element is a separate undo step (`DoImport`, `ProjectExplorer.cs:1973-1979`).
- Importing an `.apkg` from the Project Explorer (`ProjectExplorer.cs:1918`) leaves two temp files (`GetTempFileName()` creates `tmpX.tmp`, and the extracted `tmpX.tmp.ares`) that are never deleted.
- `MacroCommandDialog`: choosing element X for "Start", switching to "Wait time" (the box is cleared) and back to "Start" leaves X selected while the box shows nothing. OK then creates a command for X. The same happens with a tag via "Remove all tags".
- Info panel duration format `"HH::mm::ss.fff"` (`FileExplorer.cs:388`) shows double colons (`00::03::25.000`) and wraps at 24 h.
- With only the project filter active, folders with no remaining files are still shown (`FileExplorer.cs:203` hides empty folders only for the tag filter).
- Clicking OK in the tag filter dialog sets `m_Project.TagLanguageId` (`FileExplorer.cs:1158`) directly. If it was -1, the project silently gets the UI language, without being marked as changed (as in W3).
- `FileExplorer.Search` (`:623-669`) recurses once per sibling. A folder with many thousands of files could overflow the stack (Plausible).

### X10. Re-adding a container element puts the wrapper, not the element, into the `ElementRepository` (sub-elements: Checked; wrapper links: Plausible)
- **Where:** `Ares.Editor.Actions/ElementActions.cs` (`DeleteElementAction.Undo`, `ElementRepository.AddElement(m_Element)`). Also `ElementEditorActions.cs:603-633` (`AddContainerElementsAction`: the constructor calls `DeleteElement(newElement.Id)` at `:616`, `Do` re-adds the wrapper at `:627`), the same in `AddImportedContainerElementsAction` (`:665-682`) and at `:741`. `Ares.Data/ElementRepository.cs:57-106`
- **Problem:** `DeleteElement(id)` removes the inner element and, for containers, all its sub-elements recursively. `AddElement` is then called with the container wrapper (`IContainerElement`, `ISequentialElement`, ...), which is not an `IGeneralElementContainer` (`Interfaces.cs:433-461`), so it doesn't recurse. The repository maps the Id to the wrapper instead of the element, and the sub-elements of the container are not registered again. `ElementRemoval.NotifyUndo` likewise sends no `ElementChanged` for the sub-elements. Found while fixing X1, confirmed by the X1 review (traced statically, not run).
- **Wider than undo:** every element added through an element editor (`AddContainerElementsAction`) goes through this path, even without any undo.
- **Effect (until the project is reloaded):** links (`IReferenceElement`) to sub-elements of such a container resolve to null: model checks report missing references, playing the link does nothing (Checked). Links to the element itself resolve to the wrapper; the wrapper's `Visit` delegates to the inner element (`Containers.cs:90-92`), so visitor-based use mostly still works, but code that casts the result (e.g. `as IGeneralElementContainer`) gets nothing (Plausible).
- **Fix:** register `(element as IContainerElement).InnerElement` instead of the wrapper in these actions.

## Sorting, export and import (agent review)

Sorting of modes and mode elements (`ModesSortAction`, `ModeElementsSortAction`, `Ares.Editor.Actions/ModeActions.cs:265`, `:371`; menu handlers `ProjectExplorer.cs:2476-2524`) was checked and looks correct: model and tree are reordered together, the tree nodes are reused, and undo/redo restore the captured order. The only problem found there is the X2 crash, which can also happen through the `AdaptMoveButtons` callback of the sort actions.

### S1. Projects whose file name starts with "Music" or "Sounds" can't be imported (Checked)
- **Where:** `Ares.ModelChecks/ImportExport.cs:260`, `:274` (`Importer.GetFileName`), project entry written at `:375`
- **Problem:** the exporter stores the project file at the root of the package under its own name. The importer classifies entries with `entry.Name.StartsWith("Music")` / `StartsWith("Sounds")`, without the `/`. A project file such as `Music for Aventuria.ares` is treated as an audio file (target `<music dir>\for Aventuria.ares`), so no project entry is found and the import fails with "invalid import file".
- **Repro:** save a project as `Music night.ares`, export it, then import the `.apkg`.
- **Fix:** compare with `MUSIC_DIR + "/"` and `SOUND_DIR + "/"`.

### S2. Cancelling an export leaves a package that looks complete (Checked)
- **Where:** `ImportExport.cs:459-480` (`Exporter.m_Worker_DoWork`), `MainForm.cs:1118-1126`
- **Problem:** on cancel, the copy loop stops in the middle of the current file, then `stream.Finish()` writes a valid zip directory. The package contains the project file and only some of the audio files, the last one truncated (with a matching CRC, so nothing detects it). The callback only receives `e.Error`, which is null, so there's no message. The file is not deleted. An exception while writing (locked file, disk full) also leaves the partial file.
- **Repro:** export a project with large music files and click Cancel in the progress dialog. The `.apkg` exists and imports "successfully" with missing and truncated files.
- **Fix:** write to a temp file and move it into place on success. Delete it on cancel or error.

### S3. Cancelling or failing an import leaves truncated audio files in the library (Checked)
- **Where:** `ImportExport.cs:207-236` (`Importer.m_Worker_DoWork`)
- **Problem:** each file is written directly to its final path with `CreateFileOutputStream`, which truncates an existing file first when "overwrite" was chosen. On cancel the copy stops mid-file. On an exception (bad zip, disk full) the same happens. The partial file stays. Because the next import with "don't overwrite" skips existing files, the broken file is kept permanently. The project file (the first entry) is already written to the target path at that point, and tags are not imported.
- **Repro:** import a package containing files that already exist locally, answer Yes to "overwrite", cancel during a large file. That file is now truncated.
- **Fix:** extract each file to a temp name in the target folder and rename it on completion; delete the temp file on cancel/error.

### S4. File watcher is re-enabled before the import has run (Checked)
- **Where:** `Ares.Editor/MainForm.cs:1168-1186` (`ImportProject`)
- **Problem:** `FilesWatcher.Enabled = false` is set, then `Importer.Import` starts a `BackgroundWorker` and returns at once, and `Enabled = true` is set right after. The whole extraction therefore runs with the watcher on: each new file triggers model checks on a pool thread (see P2) and File Explorer refreshes while files are still being written.
- **Fix:** re-enable the watcher in the completion callback, and also when `Import` returns early (Cancel at the overwrite question, exceptions in the first pass).

### S5. Package entries with `..` are written outside the library (Checked; security)
- **Where:** `ImportExport.cs:262`, `:276` with `Ares.Data/ProjectManager.cs:143` (`AppendFileName` is just `Path.Combine`)
- **Problem:** entry names are not validated. An `.apkg` with an entry like `Music/../../../Users/x/AppData/.../Startup/a.exe` is extracted to that path (zip slip). `.apkg` files are meant to be shared, and double-clicking one starts the import (`MainForm.cs:936`).
- **Fix:** after combining, use `Path.GetFullPath` and reject entries that don't start with the music/sound directory plus a separator.

### S6. Sorting a container grid by column header: more consequences (Checked, extends E7)
- **Where:** `ContainerControl.cs:459-487` (`PerformDrop`), `EditorBase.cs:235-262`, `EditorBase.cs:123-129`, `ContainerControl.cs:376-382` (`SetAdditionalGridData`), `SequentialContainerControl.cs:172-173`
- **Problem:**
  - Drops from the Project Explorer or File Explorer pass the *visual* row index as the model insertion index (`FireElementsImported(..., targetRow)`, `AddElements(result, row)`). After sorting, the new elements are inserted next to whatever element is at that model index, not where they were dropped. (Moves inside the grid use `row.Tag` and are correct.)
  - The background task that fills Artist/Album writes its results by model index into visual rows. If you sort while it is still running (large list, slow tag reading), the artist/album values end up in the wrong rows (Plausible, timing-dependent).
  - In sequential lists, the Artist and Album columns can be sorted (default `SortMode`), although the order of a sequential list is the play order. After sorting, the Up/Down buttons are enabled based on the visual first/last row, not the element's model position.
- **Fix:** set `SortMode = NotSortable` on all container grid columns (the simplest fix for E7 too). Otherwise map visual rows to `row.Tag` for drops and for the Artist/Album results.

### S7. Minor
- A file referenced through two playlists, or directly and through a playlist, gets two entries in the package. Playlist entries are added to `zipEntries` without the path-based de-duplication `FileLists` does (`ImportExport.cs:410-425`). `musicFiles` gets duplicates too. (Plausible: not checked whether SharpZipLib rejects duplicate names.)
- Playlist contents (`ImportExport.cs:412-418`) are matched with `StartsWith(pathStart)` without a trailing separator, and cut with `Substring(pathStart.Length + 1)`. With a music directory setting ending in `\`, the first character of each name is dropped, and a playlist file in `C:\Music2\` is accepted for `C:\Music`. Files in a playlist outside the library are skipped without a warning. (Checked)
- A single missing audio file aborts the whole export ("could not find file" in `SetZipEntryAttributes`, `:337`). No package is created, and the message doesn't say this. (Checked)
- If the tags-database import (`:239-246`) throws after all files were extracted, the import is reported as failed and the project isn't opened, although it is complete. (Checked)
- If the user answers "No" to overwriting, the package's tags are still imported for the files that were kept, which may not match those files. (Plausible: `ImportDatabase` merge behaviour not checked.)
- Temp files left behind: `%TEMP%\aresmusictags.jsv` (export), two `GetTempFileName()` files per import (`GetFileName` runs in both passes, `:265`; the first one is never used), `%TEMP%\arestagsdbimport.log`, and for element export from the Project Explorer `tmpX.tmp` plus `tmpX.tmp.ares` (`ProjectExplorer.cs:1532`). (Checked)
- File > Import unloads the current project before the "save imported project as" dialog (`MainForm.cs:1134-1136`). Cancelling that dialog or the overwrite question leaves no project open. (Checked)
- Tags-database export and import run on the `BackgroundWorker` thread and use the shared SQLite connection, which the UI thread may use at the same time (Plausible).

## Playback state and threading

### P1. "Playing" state can get stuck, disabling Undo/Redo and Settings (Plausible)
- **Where:** `Ares.Editor.Actions/Playing.cs:111` (`DoPlayElement`)
- **Problem:** when playback finishes, the finish callback returns early if the control that started it is disposed. That callback is also where the element is removed from `m_PlayedElements` and `IsPlaying` is recomputed. If it's skipped, `IsPlaying` stays true until restart, so Undo/Redo, Settings and editing of that element stay disabled (`MainForm.cs:475-478`, `:715-744`, `EditorBase.cs:141`).
- **Possible trigger:** File Explorer and the audio-source search window pass themselves as the control, but both are `ToolWindow`s with `HideOnClose = true`, so closing them only hides them. Element editors are closed (and disposed) on project unload, so an editor that started playback is the remaining candidate. Not checked.
- **Fix:** always do the bookkeeping, and only skip the UI callback when the control is disposed.
- **Also:** `m_PlayedElements` is written outside the lock at line 31, and playing the same element twice overwrites its finish action.

### P2. Model checks run on the file-watcher thread (Plausible, timing-dependent)
- **Where:** `Ares.Editor.Actions/FilesWatcher.cs:106`, `:124` call `ModelChecks.Instance.Check` on a thread-pool thread
- **Problem:** `ModelChecks` keeps running checks in a plain `Dictionary` (`mCheckTasks`) that the UI thread also uses, with no lock. It also installs a default `SynchronizationContext` on the pool thread. If files change while you edit, both threads can modify the dictionary at once.
- **Fix:** marshal the watcher events to the UI thread (`FileSystemWatcher.SynchronizingObject` = main form) or lock `mCheckTasks`.

## Effects and value controls

### V1. "Apply tempo to all" uses the pitch checkbox (Checked)
- **Where:** `Ares.Editor.Controls/FileEffectsControl.cs:248-252`
- **Problem:** passes `pitchBox.Checked` instead of `tempoBox.Checked`. With tempo on and pitch off, tempo is disabled for every file.

### V2. Changing a time field's unit can silently change its value (Reported)
- **Where:** `DelayableControl.cs`, `RepeatableControl.cs`, `FileVolumeControl.cs`, with `TimeConversion.cs`
- **Problem:** switching to s/min displays a truncated value. The next edit of any other field saves every field from the up-downs, so 1500 ms becomes 1000 ms. `GetTimeInMillis` can also overflow for very large minute values.

### V3. Minor (Reported)
- Pitch, balance and volume-dB dialogs store trackbar value ÷ 10 with integer division, so positions between ticks are truncated.
- `FileVolumeDialog.minRandomUpDown_ValueChanged` is empty, so min can be set above max.

## Resource leaks

### R1. Closed editors are never released (Reported)
- **Where:** `EditorBase.cs:136` registers on `m_Element.Id`, but `ChoiceContainerEditor.Designer.cs:41` and `SequentialContainerEditor.Designer.cs:41` unregister `-1`. Several other editors never unregister.
- **Effect:** every closed editor stays reachable from the `ElementChanges` singleton and keeps receiving callbacks.

## Master only (fork code, not on this branch)

### M1. Light-effects editor can change the wrong element (Checked)
- **Where:** `Ares.Editor/ElementEditors/LightEffectsEditor.cs:93-99` (on master)
- **Problem:** `Commit` merges into `LastAction` if it has the same type, without checking the element.
- **Repro:** change L1's brightness, open L2 and change its brightness. L1 gets L2's value.
- **Fix:** add the element to `LightEffectsValueAction` and compare it before merging. Also depends on U1.

### M2. Light-effects files are missing from Mono/Android project files (Checked)
- `Ares.Data/LightEffects.cs` and `Ares.Playing/LightEffectsPlayer.cs` are not in the `*_Mono.csproj` / `*_Android.csproj` files, so those builds likely fail. Not built to confirm.

## Not reviewed yet

- `Ares.Editor/ProjectExplorer.cs`: tags-for-element, "Set fading for all triggers" (only skimmed)
- `Ares.Editor/ElementEditors/TagsEditor.cs`: translations/languages handling (only the dialog side was reviewed, see X8)
- `Ares.Tags/ImportExport.cs`: `ImportDatabase` merge semantics (relevant to S7)
- `Ares.Editor.Controls/GUIExtensions/MultiSelectTreeview.cs` (selection handling, only checked as far as X2 needed)
- `Ares.Editor/MainForm.cs`: everything except new/open/save/close/export/import is only skimmed
- `Ares.Editor/AudioSourceSearchWindow.cs`: search and paging (drag, download and preview are done)
