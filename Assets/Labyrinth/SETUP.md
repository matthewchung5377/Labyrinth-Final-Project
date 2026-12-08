# Labyrinth starter

## New maze layout

The latest generated enclosed maze is `Assets/Labyrinth/Scenes/LabyrinthMaze 5.unity`. It has a full ceiling, thirteen warm point-light sconces anchored to east or west wall faces, very low ambient light and no directional light. The colored junction labels have been removed. The starting instructions are on the side wall at H2. The desktop preview has Start/Pause/Resume/Restart controls with lives and time; Enter starts and Esc pauses or resumes. These desktop buttons do not receive Quest controller ray input. For Quest, connect world-space XR UI buttons to `LabyrinthGame.StartGame()` and `LabyrinthGame.TogglePause()` and test lighting on the device.

Choose **Labyrinth > Create Maze Layout** (outside Play mode). This creates a separate, uniquely named **Assets/Labyrinth/Scenes/LabyrinthMaze.unity**, preserving the starter scene. The generator builds the agreed 9x9 layout: start H2, beam across B4-B6, lasers D8-D6, exit H8, and dead ends H4 and F8. Each cell is 3m, with north along +Z. Walls are named by grid coordinate for easy editing.

Press Play and Enter. Existing desktop controls apply. The orange spheres are preview hands that follow the camera; ducking lowers them. They are not independently controlled hands. Laser triggers accept head, hands and torso. The orange moving beam accepts head only. All hitboxes share the existing 1.5-second cooldown, so simultaneous contacts do not remove multiple lives. The torso is a chest approximation beneath the tracked head and follows crouching/leaning.

When switching to Quest, add the head hitbox using the existing menu, then select GameManager's **Body Hitboxes** component. Set Head to the tracked camera, Floor Origin to the XR Origin root at floor height, Left Hand and Right Hand to the tracked controller/hand transforms (not controller meshes). The camera setup menu clears old preview references so they cannot remain connected accidentally. Missing hand references disable the respective hand collider. Use a unit-scale rig. Keep Body Hitboxes enabled when disabling locomotion. The hand and torso colliders are created at runtime and are visible in the Hierarchy during Play mode.

For older starter scenes, existing lasers retain their serialized head-only setting. Change each laser's Hazard Trigger > Accepted Parts to All and add/configure Body Hitboxes if upgrading that scene. Newly generated courses use All for lasers. The head-only notes below describe the original starter before adding body hitboxes.

Maze verification: check a hand-only laser contact, torso-only contact, simultaneous contacts, crouching under the last laser, both dead ends, victory, loss and restart. Headset testing is still needed to tune the torso approximation and laser clearances.

## First run (no headset required)

1. Allow Unity to import and compile Assets/Labyrinth.
2. Choose Labyrinth > Create Starter Course in the top menu. Save any existing scene when prompted. This creates a new, uniquely named scene under Assets/Labyrinth/Scenes and preserves SampleScene.
3. Press Play, click the Game view, stand the preview player upright (release Ctrl), and press Enter or the Start button.
4. WASD moves; hold right mouse to look; Q/E snap turns; left Ctrl ducks. Enter starts/restarts after victory or defeat.
5. Walk down the orange beam corridor, pass the first laser on the right, the second on the left, duck under the last, and reach the green exit.

The generated course is a test corridor, not the final maze. The scene generator has not been run merely by importing these files.

## Gameplay rules

- Three lives; one shared 1.5-second damage cooldown across all traps.
- Remaining inside a laser causes repeated damage after the cooldown.
- Only HeadHitbox registers damage. Hands, torso and movement capsule do not. This is an intentional prototype rule.
- Orange beam moves horizontally along the corridor. At Start it calibrates to standing head height minus 0.15 m. Stand upright when starting/restarting.
- Red lasers are static visible thin boxes with matching trigger volumes. Their heights are fixed and editable; test reachability with different players.
- Timer and traps stop on victory/defeat. Movement providers assigned to GameManager are disabled, but headset tracking must stay enabled.
- No audio, haptics, pause menu, controller models or polished VR menu are included yet. GameManager has events for damage/win/lose feedback.

## Edit the course

Expand Environment to edit walls. Expand Obstacles/DuckingBeam: PointA and PointB are stationary siblings of MovingBeam. Move endpoints to set travel; edit speed and endpointPause on MovingBeam. If duplicating the whole obstacle, add its MovingBeam component to GameManager's Moving Beams array so it resets/calibrates on every run.

Expand Obstacles/LaserMaze to move, rotate, resize or duplicate lasers. Each laser's visible box and trigger are on the same object, so they stay aligned. Keep a head-sized gap plus clearance. Suggested side gap: at least 0.8 m. Do not require jumping or crawling.

Save completed obstacle groups as prefabs by dragging them from Hierarchy into a Project folder. Reassign their Game reference to the scene GameManager when placing prefab instances. Scene references do not persist inside prefab assets.

## Connect a Quest rig

This fresh project has no XR packages yet. The starter deliberately compiles using its existing Input System and URP packages. Complete the following in Unity before headset testing:

1. In Unity Hub, ensure this editor has Android Build Support, Android SDK & NDK Tools, and OpenJDK installed.
2. In Package Manager, install OpenXR Plugin and XR Interaction Toolkit from Unity Registry. Import XR Interaction Toolkit's Starter Assets sample. Use the package versions offered for this editor.
3. In Build Profiles, choose Meta Quest (or Android if Meta Quest is absent) and switch platform. In Project Settings > XR Plug-in Management, enable OpenXR for Android. In OpenXR settings, enable Meta Quest Support and the Oculus Touch Controller interaction profile. Follow Project Validation and resolve reported errors. Enable OpenXR separately on the desktop tab if using Quest Link for Editor Play mode.
4. Use the complete XR Origin rig prefab supplied by the installed Starter Assets (commonly XR Origin (XR Rig)), including its input action management. Configure floor tracking, continuous movement at 1.5 m/s, and snap turning at 30 degrees. Ensure it includes a CharacterController and the toolkit's matching collider/locomotion setup. Package sample names can vary by version.
5. Disable DesktopPreviewPlayer and its children. Keep only one active camera and AudioListener. Position the XR Origin at PlayerSpawn.
6. Select the XR rig's tracked camera and choose Labyrinth > Add Head Hitbox to Selected Camera.
7. On GameManager, set Player Root to the XR Origin root, Head to its camera, and Spawn to PlayerSpawn. Replace Locomotion array contents with the actual continuous-move and snap-turn provider components. Do not add camera tracking, input management, or UI ray interactors to that array.
8. Reparent the PrototypeHUD TextMesh from the disabled preview camera to the tracked XR camera, retaining local position (0, -0.35, 1.5), rotation (0,0,0), scale (1,1,1). This is temporary HUD placement.
9. Create a world-space Canvas in front of spawn with Start/Restart buttons. Use the toolkit's tracked-device graphic raycaster and XR UI input module plus the rig's UI ray interaction. Connect each button's On Click event to GameManager > LabyrinthGame.StartGame(). OnGUI buttons are desktop-only and will not appear in the headset.
10. Add the generated scene to the active Build Profile's scene list, with it first. Use IL2CPP, ARM64 and the Android settings required by Project Validation, then Build and Run to a development-enabled Quest.

Do not add a second Meta OVRCameraRig alongside the XR Origin. If you prefer using the Meta SDK rig from an earlier project, replace step 4 with that rig and connect the same GameManager fields and hitbox.

## Verify before building the full maze

- Start upright: three lives, timer at zero, beam at calibrated height.
- Standing contact costs one life; ducking below the beam avoids contact.
- Standing inside a laser costs lives at 1.5-second intervals, not every physics tick.
- All three laser encounters have a reachable route.
- Third hit loses; green exit wins only during play.
- Restart restores lives, timer, spawn, beam position and movement.
- In VR: physical ducking moves HeadHitbox; thumbstick movement collides with walls; snap turning works; tracking and menu interaction continue after losing.

Physical room-scale movement can still carry the tracked head through a virtual wall; a wall-fade/anti-peeking system is a later improvement. Test in a clear physical play area within the headset boundary.

References: https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.4/manual/index.html and https://developers.meta.com/vr/documentation/unity/unity-tutorial-hello-world-manual-steps/
