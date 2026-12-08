# Labyrinth on Meta Quest 3S

## Install the APK

1. Pair the Quest 3S with the **Meta Horizon** phone app. In the app, select the headset, open **Headset Settings → Developer Mode**, and turn it on.
2. Connect the headset to your computer with a data-capable USB-C cable. Put on the headset and accept the **Allow USB debugging** prompt.
3. With Android SDK Platform-Tools available, run `adb devices` to confirm the headset is listed as `device`. Run `adb install "Labyrinth-Quest.apk"` from the folder containing the APK.
4. In the headset, open **Library → Unknown Sources → Labyrinth Final Project**.

[Meta's developer mode and APK installation guide](https://developers.meta.com/vr/documentation/android-apps/enable-developer-mode/)

## Build and run from Unity

1. Install **Unity 6000.5.9f1** with **Android Build Support**, its **SDK & NDK Tools**, and **OpenJDK** through Unity Hub.
2. Open the repository as a Unity project. Open `Assets/Labyrinth/Scenes/LabyrinthMaze 5.unity`. This scene already has the Meta camera rig, controller movement, tracked hitboxes, and world-space menu.
3. In **File → Build Profiles**, activate the checked-in **Meta Quest** profile. Confirm **LabyrinthMaze 5** is enabled in the inherited scene list. In **Project Settings → XR Plug-in Management**, check that Android uses **OpenXR** with **Meta XR Feature** and **Meta Quest Touch Plus Controller Profile** enabled.
4. In **Build Profiles**, choose your Quest 3S under **Run Device**, then select **Build and Run**. Unity builds the APK, installs it, and launches it on the headset.

[Meta's Unity deployment guide](https://developers.meta.com/vr/documentation/unity/unity-deploy-and-test/)

## Play with Touch Plus controllers

Stand upright in a clear play area and aim either controller at **Enter the maze**. Squeeze its index trigger to start, or press **A on the right controller**. Use the **left thumbstick** to move and flick the **right thumbstick** left or right to turn 30°. Turn your head to look and crouch under the moving amber beam. Avoid the red lasers and reach the green exit before losing all three lives.

Press **X on the left controller** to pause or resume. Select **Restart** from the pause menu to return to the spawn. Stand upright again before confirming a new run so the beam can calibrate to your height. Use the left thumbstick to go around corners. Physical movement can carry the headset through virtual walls.

For a headset check, try both controller triggers in the start menu. Listen for the start chime, a hum near the amber beam and red lasers, and the hit sound when you lose a life. Check the HUD while walking and snap-turning, then test crouching, pause, restart, and the exit results screen.
