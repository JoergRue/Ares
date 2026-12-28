# Tags

[Help](Start.md) · [Model](Modell.md) · [Tutorial](Tutorial.md) · [Editor](Editor.md) · [Player](Player.md) · [Controller](Controller.md) · [Tags](Tags.md) · [Effects](effekte.md) · [Homepage](../index.md) · [Deutsch](../../hilfe/Tags.md)

## Concept

With tags you can classify and choose music in Ares. A tag is a short description of the music, e.g. "suspenseful" or "oriental". Once you've set tags, you can search music by them and, above all, choose the music by them during the game.

Tags belong to categories: each tag belongs to exactly one category. Categories make tags easier to find, and they also matter when playing (see below). Categories are for example "Mood" or "Situation".

Each tag and each category also has a language, but can be translated into other languages.

Tags are independent of projects, so they apply to all projects. But for each project you can set which tags are shown in the Player and the Controller.

## Editor

### Setting Tags

To set tags for music, select the files (or folders) in the Music File Explorer and choose "Edit Tags ..." in the context menu. Then you have several options:

- **Download tags** from the shared Ares tags database, with "Download ...". For this the music files must first be identified. That happens through an acoustic fingerprint and a request on the internet ([AcoustID](https://acoustid.org/)) and can therefore take a while. Normally a file only has to be identified once; the result is stored. Then the tags database is queried, and tags found are assigned to the files.

  If no ID is found for a file, you can add it to [AcoustID](https://acoustid.org/) yourself; MusicBrainz has [a description](https://musicbrainz.org/doc/AcoustID) of how to do that. Files without an ID are looked up again next time, in case someone has added them meanwhile.
- **Choose tags yourself:** if you know the music, you choose the matching tags with the check boxes. If you want to set a tag that doesn't exist yet, click "Add Tag ...", choose the category (or enter a new one) and enter the name.

  If you've selected several files that don't all have the same tags, the check boxes of the tags that don't belong to all files are shown grey. If you leave them unchanged, nothing changes for these tags of the files.
- **Get tags from ID3 information** ("Get from ID3 ..."): tags are read from the ID3 information stored in the selected files. As categories you can use artist, album, genre and mood. For role-playing games "mood" is the most useful, but unfortunately it is rarely set in files.
- **Get tags from [MusicBrainz](https://musicbrainz.org/):** for this too, the files must be identified. Then the MusicBrainz database can be asked for artist and album.

You can also set tags for all files of an existing music list. To do so, choose "Tags ..." in the context menu of the list in the Project Explorer.

If you've moved or renamed files, "Find in DB ..." finds them in the tags database again, so their tags are kept.

### Share Tags

Once you've set or downloaded tags, you can upload them to the shared Ares tags database and so share them with others. The more people share their tags, the larger the database becomes and the greater the chance of getting suitable tags for new files right away. The Ares tags database replaces the former database at rpgmusictags.org and contains its data.

To upload, use the button "Share ...". You have to give a user name (e.g. an e-mail address); it is used to count how many users gave a certain file a tag (see "Voting" below). The user name itself isn't transmitted, only a check value computed from it. For uploading too, the files must be identified; if you've downloaded tags for them before, that has already happened. What exactly is transmitted is described in the [privacy policy](../../privacy-editor-player.md).

On the "Online Tags DB" page of the Editor's settings you set the user name (field "E-Mail Address") and choose whether a message is shown after uploading and downloading. There you can also choose a test database (for development) or another server instead of the Ares tags database.

### Voting

What if you don't agree with the downloaded tags? Then simply remove the tag from the file. Ares remembers that, and the tag stays removed at the next download. When you upload tags, the database also remembers that you removed the tag. As soon as more people have removed a tag than given it, it is no longer delivered to other users.

If you do agree with the downloaded tags, you should choose "Confirm". Then the tags are treated as if you had set them yourself. First, this means that they aren't removed from the file at the next download, even if meanwhile more people have removed the tag than given it. Second, you give the tag your vote at the next upload. If you don't confirm the tags, they aren't considered when uploading; so you have to confirm explicitly that you agree with the assignment to vote for it.

### Searching with Tags

In the Music File Explorer you can filter the files shown by tags. You choose the filter with the button on the right of the explorer's toolbar. The dialog is similar to the one for setting tags; you simply choose the tags whose files you want to see. Normally the files that have any of the chosen tags are shown. In the lower part of the dialog you can also choose "Category-AND": then the files must have a tag from each category (in which a tag is chosen). That way you can for example search all files of the artist (a category) "Erdenstern" (a tag) that have the mood (category) "gloomy" or "suspenseful" (tags again). With "AND", the files must even have all chosen tags, e.g. be both "gloomy" and "suspenseful".

To change the filter, choose the button again. To remove it, choose the button and "Show all files (disable filter)" in the dialog. The third option is to show only files without tags; that way you easily find files for which you may still want to set tags.

### Music by Tags during the Game

During the game you can choose the tags directly in the Player or the Controller (see below). If you need a certain choice more often and want to put it on a button, use a "Music By Tags" element. You add it in the Project Explorer through the context menu of a mode.

### Managing Tags

Through "View" → "Tags" or F5 you open a window in which you manage tags and categories: you can add new ones and rename (e.g. to correct typos) or delete existing ones. With the "Hidden" check box you keep them from being shown in the Player and the Controller; this setting is stored per project.

In the lower part of the window you translate the tags into other languages. That's useful when you get tags in another language (e.g. by importing a project) or want to share them with someone who speaks another language.

You also choose in which language the tags are shown in the project. Except in the management window, only categories and tags with names in this language are shown.

### Macros

[Macros](Modell.md#macros) have special commands with which you change the tag choice during the game and so play the music you want.

## Player and Controller

In the Player and in the Controller you can have the program search for files with certain tags; then one of these files is always chosen randomly and played. If you turn on the tags "gloomy" and "suspenseful", for example, all music files that have the tag "gloomy" or the tag "suspenseful" (or both) qualify.

In the Player you choose the tags in an area of their own, in the Controller on the "Tags" page. First choose the category, then turn the tags of the category on or off.

As with the filter in the Music File Explorer, you can also choose how the tags are combined: whether the music must have any of the tags turned on ("OR"), a tag from each chosen category ("Category-AND") or all tags turned on ("AND"). If you choose "Category-AND" and have turned on the tags "suspenseful" and "gloomy" from the category "Mood" and the tag "Dungeon" from the category "Place", only music is played that has the tags "Dungeon" and "gloomy" or "Dungeon" and "suspenseful". If you choose "OR" instead, music is played that has any of the three tags. With "AND", the music must have all three tags.

You can also choose whether the music fades out and in on a change. If it shouldn't fade at all, set the fade time to 0. If it should only fade when the music changes because you've chosen other tags, check the corresponding box. (For technical reasons, changes here only affect the next music title, not the one playing.)

You can't choose music by tags and by music lists at the same time. If you choose music one way, the other is turned off: a music list is stopped when you choose a tag, and all tags are turned off when you start a music list.

## Technical Information

The tags are stored in the file "Ares.sqlite" in the music folder. The format is an [SQLite](https://www.sqlite.org/) database; the schema can be seen [here](../../Screenshots/Tags_Schema.png).

Music files are identified with the service of [AcoustID](https://acoustid.org/); the fingerprints are computed by [Chromaprint](https://acoustid.org/chromaprint).
