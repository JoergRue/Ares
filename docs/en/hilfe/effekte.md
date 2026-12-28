# Effects

[Help](Start.md) · [Model](Modell.md) · [Tutorial](Tutorial.md) · [Editor](Editor.md) · [Player](Player.md) · [Controller](Controller.md) · [Tags](Tags.md) · [Effects](effekte.md) · [Homepage](../index.md) · [Deutsch](../../hilfe/effekte.md)

## General

You set special effects by double-clicking a file in a music list or sound choice. In the editor of the file you can turn the effects on and off and change their settings.

In each dialog with the settings of an effect you can listen to the file with all current effects. While it plays, you can't change the settings.

With the last button of each effect you apply the effect with its settings to all files of the music list or sound choice.

## Balance

With this effect you set whether the sound is heard from the left, from the right or somewhere in between. You can also choose that it appears randomly between two positions. -10 means far left and +10 far right.

Alternatively you can let the sound move from one position to another while it plays. A movement from -10 to 10 goes from left to right, a movement from 0 to -5 from the middle halfway to the left.

For a more complex movement, you can put the sound into a sequential list several times and give each one a position of its own.

Balance can't be combined with a fixed speaker assignment.

## Pitch

With this effect you change the pitch of a sound without changing its speed. That way you can turn one bell into several bells, or a single wolf into a pack.

The pitch can be fixed or chosen randomly within a range.

## Volume (dB)

Here you change the volume once more, but not relative to the normal volume, in absolute steps instead. That way you can also play a sound louder than normal.

You can choose a fixed volume or have one chosen randomly when it plays.

## Reverb

With this effect you create reverb as in a large room. The settings are a bit more difficult: the delay (the reverb time) must fit the length of the sound, normally you have to lower the volume, and often you have to try a bit until everything fits.

## Speakers

Here you assign the sound to one or two fixed speakers, for example the left rear speaker of a surround system. You can also have the speaker chosen randomly.

Freely mixing the speakers or a movement from one speaker to another isn't possible, unfortunately. Also, the speaker must of course exist when the sound is played.

Assigning a single speaker only works for mono files; if you get an error message when playing that the speaker isn't available, maybe the file is stereo. With a speaker assignment you can't choose a balance at the same time.

## Tempo

With this effect you change the speed at which a sound is played. The tempo is given in percent: values below zero mean slower, values above zero faster. So 0 % is the original tempo and 100 % twice as fast.
