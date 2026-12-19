# Manual tests

Open checks for fixes that unit tests can't fully cover. Build first: Debug output is in `bin\Debug` (the `Libraries\` files must be copied in), or build the installer.

Work on test data only: a copy of a project and a test music/sounds directory set in the Editor's settings, never the real library.

When an entry passes, tell Claude; the entry is then deleted (the issue stays documented in `EDITOR_ISSUES.md` and the commit). If a step fails, note what happened under the step.

## F1: library root protected, no drag & drop inside the File Explorer (`b2ee394`)

1. Right-click "Music": Delete and Cut are greyed out.
2. Select "Music" and press Ctrl+X, then right-click a subfolder > Paste: nothing is moved.
3. Ctrl+click a file and the root, then right-click: Delete and Cut are greyed out. With only the file selected, they are enabled.
4. Drag a file onto another folder in the same explorer: the cursor shows "not allowed", and nothing moves on drop. Same from the Music explorer into the Sounds explorer.
5. Drag a file into an element editor (e.g. a random playlist): the file is still added.
6. Drag a file from Windows Explorer into a folder of the File Explorer: it is still copied or moved in.
7. Right-click a normal file > Delete: it still asks and deletes.
8. Drag the test music folder itself from Windows Explorer onto the Sounds explorer: nothing is moved.

## E1: Delete key in element lists (`f52a6c1`)

1. Create a random playlist `[A, B, C, D]`, select B, press Delete: the list shows `[A, C, D]`. Save, close and reopen the project: still `[A, C, D]`.
2. Select the last row, press Delete: no error, and it's removed.
3. Select B in `[A, B, C, D]` and press Delete twice: B, then C are removed. After each Delete, the row that moved into place is selected. Same after Delete and Cut from the context menu.
4. Hide the name column via the column header's right-click menu, then delete a row: no error.
5. Ctrl+Z: the element comes back.
6. Repeat step 1 in a sequential list, a parallel list and a macro.
7. Double-click into the chance column of a random playlist and press Delete while editing: it only edits the text, no row is removed.
