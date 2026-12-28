# Tutorial

[Help](Start.md) · [Model](Modell.md) · [Tutorial](Tutorial.md) · [Editor](Editor.md) · [Player](Player.md) · [Controller](Controller.md) · [Tags](Tags.md) · [Effects](effekte.md) · [Homepage](../index.md) · [Deutsch](../../hilfe/Tutorial.md)

## Introduction

This tutorial gives an introduction to Ares. You create an example project with music and sounds in the Editor and then play it with the Player and the Controller.

First, Ares must be installed (see [Download](../download.md)). On Windows, choose to install Editor and Player.

## Project and Background Music

Start the [Editor](Editor.md). First choose the folders with the music and the sounds, through the menu "Extras" → "Settings ...".

Then create a new project through the menu "Project" → "New ...". Enter the name of the project right away, for example "Tutorial", and confirm with Return. A first mode was created in the project as well, and you can enter its name now. We want to put together music and sounds for a journey over land, so enter "Journey" and confirm with Return again. Now press F3 to choose a key for the mode. Let's take "1" for the first mode.

Right-click the new mode and choose "Add Random Music List ...". Enter "Background Music" as the name of the list. An editor for the list has opened, and you can drag suitable music from the Music File Explorer into the list (for legal reasons, Ares can't bring any music, of course).

In the Project Explorer, right-click the music list and choose "Select Key ...". Press "m" for "music".

## Background Sounds

Next we add background sounds for a night under the stars. Right-click the mode and choose "Add Background Sounds ...". Name them "Camp". A sound choice is created right away; name it "Crickets". An editor has opened as well.

You can drag sound files from the Sound File Explorer into this editor. You find sounds on the internet, for example on Freesound (the Editor can search it directly through "View" → "Online Audio Sources"). Drag a single file with chirping crickets into it that can run endlessly. With the play button under "Test" you can already try how the chirping sounds in the loop. Double-click the file. In the new editor you can enter another name, e.g. "Chirping crickets". On the right you can set the volume; it probably makes sense to lower it a bit.

Close the editor again. In the Project Explorer, right-click the background sounds and choose "Add Sound Choice". Name it "Fire" and add an endless fire sound, just as for the crickets. We need a second sound choice for the fire because we don't want a random choice between fire and crickets; both should be heard all the time.

Now the night watch should become a bit restless. Add another sound choice and name it "Rustling". Add several sounds of rustling bushes or cracking twigs, as an animal might cause them. By the way, you can play files in the Sound File Explorer with a double-click. These sounds should also run in an endless loop, but not all the time, only rarely and randomly. So set the start delay to 20,000 ms (fixed) and 60,000 ms (random), and the pause between the sounds to 10,000 ms (fixed) and 30,000 ms (random). This means that the first sound is heard after 20 to 80 seconds and the next one 10 to 40 seconds later each time.

These values are only for the test. Later you may want to raise them if you want to hear the sounds less often. Alternatively you could play the rustling through a background sounds element of its own and set it to run not endlessly, but only once or maybe three times.

Give the background sounds the key "c" (for "camp"). Time to listen to them together: select them in the Project Explorer and click the play button at the top of the explorer. Click the stop button when you've listened to the night long enough.

## Another Mode

Now a second situation comes into the project: a visit to a dungeon. In the Project Explorer, right-click the project and choose "Add Mode ...". Name the mode "Dungeon" and give it the key "2". Right-click the new mode and choose "Add Scenario ...". A scenario contains music and background sounds. Name it "Damp Cave". Then you can enter a name for the sounds; water should be dripping in the background, so enter "Water drops".

Open the music choice with a double-click and choose the [tags](Tags.md) of the music that should play (if your music has no tags yet, the [description of the tags](Tags.md) explains how to set them). Then open the sound choice and add the sound of dripping water. Set a fixed pause of 3000 ms, so that a drop falls every three seconds. We want a random pause too, but only a small one, because the dripping should be fairly regular — let's take 200 ms. You can try it again with the play button at the top right.

When the settings are right, only a key for the scenario is missing. This time choose "Starting ..." in the context menu of the scenario. In this editor you can choose the key with the button (e.g. "w"), and you also see that the scenario runs until it is stopped and that it stops other music and sounds when it starts.

Finally, a door should creak. Choose "Add Sequential List ..." in the context menu of the dungeon mode and name the list "Creaking door". Add the sound and give the list the key "d".

## Player

The project is finished. Save it and start the [Player](Player.md) through "Extras" → "Start Player". The mode "Journey" is already selected because it's the first in the project. Start the music with "m" and the camp with "c" and enjoy ... Under "State" the Player shows what is playing.

Then switch to the other mode with "2". Nothing changes yet, because other sounds are only played when new elements start. But if you press "w", the music changes to the dungeon and the dripping starts in the background. With "d" you let the door creak.

## Controller

Keep the Player running and take a smartphone or tablet in the same Wi-Fi. Under "Network" the Player shows its web address; open it in the browser of the smartphone, or scan the QR code that the button next to it shows. It's even easier with the Android app "Ares Controller": it finds the Player by itself.

The [Controller](Controller.md) shows the project. Choose the journey or the dungeon under "Modes" and start and stop the elements with the buttons. Under "Player" you set the volumes and see what is playing.

That way the Player can run on a computer at the good sound system, for example, while you choose at the gaming table with your phone what is played.
