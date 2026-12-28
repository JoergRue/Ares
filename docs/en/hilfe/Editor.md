# Editor

[Help](Start.md) · [Model](Modell.md) · [Tutorial](Tutorial.md) · [Editor](Editor.md) · [Player](Player.md) · [Controller](Controller.md) · [Tags](Tags.md) · [Effects](effekte.md) · [Homepage](../index.md) · [Deutsch](../../hilfe/Editor.md)

## General

The Editor has several windows (how to arrange them is described below). The Project Explorer gives an overview of the [project](Modell.md) you edit; here you add or remove elements. In the explorers for music and sounds you choose files. There are also windows for volumes, project errors, tags and the search for sounds on the internet, and finally the editors for the elements, for example for a music list.

You can undo and redo all changes to the project with the usual buttons or the "Edit" menu.

You open the settings through "Extras" → "Settings ...". There you set the folders for music and sounds, where the settings are stored, whether Ares checks for updates at start-up and whether it looks light, dark or like the system. Further pages choose external programs for editing files and the server for the [shared tags database](Tags.md#share-tags).

## Project Explorer

In the Project Explorer you define the modes and their elements (see the [description of the model](Modell.md)). You work here mainly with the context menu: if you right-click an element, you can for example rename it, add sub-elements or choose a key for the element. By dragging with the mouse you rearrange elements, copy them (with Ctrl) or create links (with Ctrl and Shift).

At the top of the Project Explorer there are buttons to play an element as a preview, to stop playing, to choose a key for an element and to move elements up or down.

## Music and Sound File Explorers

These windows show the folders and files that contain the music and the sounds. When you edit a list, you can drag files from the explorer into the list with the mouse, also several at once. A double-click plays a file. You can drag files from the system's file manager into the explorers to copy them into the music or sounds folder.

At the top there are buttons to play and stop, to search and to read the file list again after you've copied new files onto the disk. Through the context menu you can also edit a file in an external program (e.g. [Audacity](https://www.audacityteam.org/)).

An area at the bottom shows information about the selected file: how long it is and where it's used in the project. The i button hides and shows it. With a filter you can show only the files used in the project (or only those not used).

In the Music File Explorer you can also set [tags](Tags.md) for music files and filter the files shown by tags.

## Tags

There are two windows for the [tags](Tags.md). In one you set the tags of selected files (you open it through the context menu of the Music File Explorer), in the other you manage and translate the known tags ("View" → "Tags" or F5). Both are described in more detail [here](Tags.md).

## Online Audio Sources

Through "View" → "Online Audio Sources" (F11) you search [Freesound](https://freesound.org/) for sounds. You can listen to the results, search for similar sounds and download them into the sounds or music folder. Please mind the licence of the sounds, which is shown with each result.

## Further Windows

In the "Volumes" window you set the volumes for playing, as in the [Player](Player.md). These volumes only apply to the computer and aren't stored in the project.

The "Project Errors" window shows warnings, for example when files can't be found on the disk any more or when two modes have the same key. A double-click on a message takes you directly to the element in the Project Explorer that caused the warning.

## Arranging the Windows

You can arrange the windows of the Editor freely. To do so, drag a window by its tab. While you drag, markers show where the window can go: to an edge, next to another window or as another tab in an area. If you drag a window out of the main window, it becomes a window of its own.

With the pin button of a window you put it at the edge: then only a tab is visible, and the window opens when you click it. Another click on the pin button brings it back. Through the "View" menu you hide windows completely and show them again.

The Editor saves the arrangement of the windows when it closes and restores it at the next start; open editors and floating windows aren't part of it.

## Editors

You open editors for elements with a double-click on an element in the Project Explorer. They appear in the middle of the window. Usually general settings are at the top and a list of sub-elements at the bottom, into which you can drag files from the Music or Sound File Explorer. A double-click on a sub-element opens another editor for it, a right-click a context menu.

In the editor for files you can choose another title for the file. Normally the title is read from the file's tags or made from the file name. You can also choose [effects](effekte.md) for the file and play it with "Test".

## Starting an Element

If you choose "Starting ..." in the context menu of a mode element, a special editor opens. There you can (also) choose the key, and the editor shows whether the key starts the element once or whether the element runs until the key is pressed again. You also set whether starting the element stops the music (that's always the case if the element itself starts music) and whether it stops other sounds.

If music and/or sounds are stopped, you can also choose that they fade out. For sounds, this only applies to those that run in an endless loop, as is typical for background sounds (wind, waves, crickets ...). New music then fades in as well, or you choose that old and new music crossfade. When crossfading music you can't fade out sounds, though, because it wouldn't be clear when the new element should start (immediately, to fade in the new music, or only when the sounds have stopped?).
