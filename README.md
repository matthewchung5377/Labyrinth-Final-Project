# Labyrinth

Labyrinth is a standalone VR escape maze for Meta Quest 3S. Follow the torchlit passages, duck under the moving amber beam, and avoid the red lasers on the way to the green exit. Each run starts with three lives.

## Play on Quest 3S

Install the APK on the headset, or build it from this repository in **Unity 6000.5.9f1** using **File → Build Profiles → Meta Quest → Build and Run**. The profile already includes `LabyrinthMaze 5` with the Meta camera rig and world-space menu. [Quest 3S setup and installation](Assets/Labyrinth/SETUP.md)

| Action | Touch Plus controls |
| --- | --- |
| Start or choose a menu action | Point either controller and squeeze its index trigger, or press A for the main button |
| Move | Left thumbstick |
| Snap turn 30° | Flick the right thumbstick left or right |
| Look | Turn your head |
| Duck | Physically crouch within your play area |
| Pause or resume | Press X on the left controller |
| Restart | Select **Restart** from pause or use the action on the results screen |

Stand upright before starting or restarting so the moving beam can calibrate to your height. Use the left stick to navigate through the maze. Red lasers react to the head, torso, and tracked controller hands. The moving beam reacts to the head. A hit removes one life, flashes the HUD, and allows a short recovery period before the next hit. Pausing stops the timer, stick movement, and beam.

Listen for the mechanical sound of the amber beam and the electric hum of red lasers. A sharp hit sound confirms when you lose a life.

## Desktop preview

To preview the level in Unity without a headset, open `Assets/Labyrinth/Scenes/LabyrinthMaze 5.unity` and press Play. Click or press Enter to begin, use WASD to move, Q/E to snap turn, hold the right mouse button to look, and hold Ctrl to duck. Esc pauses or resumes. Press R at pause or on a results screen to restart.

## Assets

The maze layout, sandstone and slate textures, bronze sconces, wall plaques, exit gate, and synthesized sound effects are project assets. The rig comes from the Meta XR SDK package. Unity provides the render pipeline, primitive meshes, and UI font.

The inscription lettering uses Cinzel Bold by Natanael Gama. [SIL Open Font License](Assets/Resources/LabyrinthFonts/Cinzel-OFL.txt)
