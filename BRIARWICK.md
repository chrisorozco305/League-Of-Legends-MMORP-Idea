# Briarwick

Open Assets/Scenes/SampleScene.unity in Unity 6000.6.7f1 and press Play. The editor view keeps the original test arena. BriarVillage builds the village at runtime, retires the old targets, and places the existing wizard at the south entrance to the square. The Briarwick menu builds a Windows player into Builds/Briarwick.

## First outing

Click Mara in the square. Take the road to the right, cross the wooden bridge and defeat two wolves. Return to Mara for 100 XP and a full heal. Nell at the market also heals you. Try petting the pigs for 15 XP each. Knights retaliate if you hit them, even with an area spell. Defeated enemies return after 35 seconds.

| Control | Effect |
| --- | --- |
| Left or right click | Walk, approach a villager, pet a pig, or start firing at a combat target |
| Hold right mouse | Keep walking toward the pointer |
| Click, Enter or Esc during dialogue | Dismiss the conversation |
| Q · Lance | Pierce targets in a line toward the pointer, up to 12 m |
| W · Ward | Heal 25% of maximum health and halve damage for three seconds |
| E · Nova | Hit enemies within 5 m |
| R · Meteor | Strike a 4.5 m circle after 0.8 seconds, up to 13 m away |
| A then left click | Attack the selected or nearest combat target |
| Wheel | Zoom |
| Y | Toggle camera follow. Use arrows or screen edges to pan while unlocked |
| Space | Recenter on the wizard |

Kindling makes offensive spells and basic attacks ignite their targets. Spells hit burning enemies for 25% extra damage. The first level takes 100 XP. Each subsequent threshold increases by 50. Each level restores health and adds 15 maximum HP and 12% of base direct damage. Death returns you to the village with your progress. Progress lasts for the current play session.

## Sources

- Assets/Scripts/BriarLandscape.cs defines the layout, ground painting, scenery and walkable surfaces. BriarVillage.cs owns encounters, objectives and dialogue. VillageResident.cs handles wandering, provocation and combat.
- Tools/Actors*.blend contain the five animated models. Frames 1–45 are idle, 46–62 are walking, and 63–76 are interaction or attack. Tools/Actors.py generates the models and bakes transforms to the binary files read by VillageActor. Run Blender with `-b -P Tools/Actors.py -- --save` to regenerate both. Back up manual changes to the Blender files before regenerating.
- Tools/WizardGestures.blend contains four marked casts for the existing wizard. Tools/WizardGestures.py reads the original wizard FBX and generates the Blender scene and additive joint rotations.
- Tools/Buildings.py and Tools/Nature.py regenerate the scenery FBXs. Run each with Blender 5.3 in background mode from the project root. The material suffix is an sRGB paint color.
- Tools/Audio.py synthesizes the score, ambience, short voices and effects into Assets/Resources/Village/Audio. VillageAudio manages spatial playback.
- Tools/BriarSmoke.cs is for isolated development builds only. Copy it into the test project's Assets directory and run BriarBuild.TestPlayer through Unity batch mode. Launch the resulting development player with graphics enabled. It captures gameplay, checks interactions and exits with a pass or fail status.
