# Model

[Help](Start.md) · [Model](Modell.md) · [Tutorial](Tutorial.md) · [Editor](Editor.md) · [Player](Player.md) · [Controller](Controller.md) · [Tags](Tags.md) · [Effects](effekte.md) · [Homepage](../index.md) · [Deutsch](../../hilfe/Modell.md)

## Sounds and Music

Sounds and music are logically separated in Ares, although in the end both are just sound files that are played. The reason is that sounds are used for quite different things than music. The distinction isn't complicated and shows in a few places:

- You can set different volumes for sounds and music. Even if the music plays rather quietly in the background, you can keep the sounds loud enough not to be missed.
- Only one music title plays at a time, but many sounds can play at once. When a new music title starts, the last one is always stopped.
- In the settings you choose different root folders for music and sounds (you can choose the same folder for both, but that makes little sense). So you should sort the files on the disk into music and sounds, too.
- The [Editor](Editor.md) has separate explorers for music and sounds.

Ares doesn't classify a file as sound or music by its content, but by where it comes from: if you choose it in the Sound File Explorer, it's a sound; if you choose it in the Music File Explorer, it's music.

## Music Tags

They are described [here](Tags.md).

## Ares Projects

By and large, an Ares project is built hierarchically. It consists of modes, which contain elements, which can contain sub-elements themselves. That sounds complex, but it really isn't (unless you want it to be).

### Modes

A project consists of a number of modes. A mode is simply a group of elements, so you keep an overview. In the [Player](Player.md) and the [Controller](Controller.md) you always choose a mode first, before you start one of its elements. So it makes sense to put the elements you need in one game situation into one mode, for example one mode for fights, one for a visit to a town, one for a dungeon crawl and so on. Personally, I like to have a mode of its own for all music lists.

You can choose a key for each mode. Of course, no two modes can have the same key. You select the mode in the [Player](Player.md) with this key.

### Mode Elements

The elements of a mode are the most important parts of a project. They are what is started when you press a key in the [Player](Player.md) or tap a button in the [Controller](Controller.md). Player and Controller show a button for each element.

You can choose a key for each element of a mode, and again no two elements in the same mode can have the same key. You start the element in the [Player](Player.md) with that key.

There are different kinds of elements. You add them in the Editor through the context menu of the mode.

#### Music By Tags

Here you don't choose music files directly, only the [tags](Tags.md) the music should have. The Player then randomly chooses music that matches the tags. Above the tags you set how tags of different categories are combined and whether the music fades on a change.

#### Random Music Lists

A random music list is a selection of music files. Usually it runs in an endless loop. You can give the files different chances to be chosen. Such a list is usually exactly what you need as background music for a certain mood.

#### Sequential Music Lists

Unlike the random list, a sequential list plays in a fixed order. You can also set the pause between the titles. Good for a concert, for example; but you can also use it if you just want to play a single title.

#### Web Radio

A web radio element plays the stream of an internet radio station as music. You enter the address of the stream.

#### Background Sounds

Background sounds are just what the name says: a selection of sounds that constantly plays in the background. More precisely, the element consists of several sound choices. Why? Usually there are sounds that run all the time in an endless loop (e.g. wind, waves, the murmur of a crowd), and others that are heard only now and then (e.g. the creaking of a ship, birdsong, laughter). For each such kind of sound you create a sound choice of its own. In the sound choice you set how often one of its sounds is played (with a fixed and/or random pause) and what chance each sound has to be chosen. For the endless loop of the waves you typically put only one sound into the choice, for the birdsong maybe five different ones, so that it's not always the same bird.

A tip: choose rather long pauses for sound choices. While editing you tend to be enthusiastic, but during the game random sounds should be used sparingly.

#### Macros

With macros you can react automatically to different situations and start or stop several elements one after the other. In a macro you can start and stop elements, wait until an element runs or has finished or until some time has passed, and set or remove music tags. Each command can depend on whether a certain element is currently running. Examples are a "storm" macro that starts different sounds depending on whether the sea or a forest is currently heard, or playing a special music title after which the normal background music continues.

#### Lists

Lists group other elements, and they give you a lot of flexibility. You can add the elements described above and further lists to each list. There are three kinds of lists:

- Sequential: the sub-elements are run one after the other. Such a list could for example first play a special sound (a thunderclap) and then background sounds (for rain).
- Parallel: all sub-elements are started at the same time, for example a music list and a sound choice.
- Random: one element is chosen randomly and played.

Tip: a list (of any kind) with a single sound is also the way to go for a one-time effect (e.g. a creaking door or an explosion).

#### Scenarios

A scenario groups background sounds and music by tags, so you can start both with one key. In the end, a scenario is only a shortcut for creating a parallel list with music by tags and background sounds.

#### Links

A link points to another element, like a shortcut. When the Player meets a link, it plays the element the link points to. That way you can reuse elements in other elements. For example, you can put general music into a random list and either start it directly from the mode or play it at the end of another element through a sequential list.

You create a link by copying the original element and choosing "Paste as Link" in the context menu at the place you want, or by dragging with the Ctrl and Shift keys pressed.
