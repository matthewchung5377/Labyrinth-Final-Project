using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Labyrinth.Editor
{
    public sealed class LabyrinthMacBuild : IPreprocessBuildWithReport, IProcessSceneWithReport
    {
        const string MacHeadsetPlugin = "Packages/com.meta.xr.sdk.core/Plugins/MacOpenXR/OVRPlugin.dylib";

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneOSX) return;

            // The macOS player is a keyboard-and-mouse demo. Loading the native headset
            // plug-in can leave its analytics worker running while the player shuts down.
            if (AssetImporter.GetAtPath(MacHeadsetPlugin) is PluginImporter plugin)
                plugin.SetIncludeInBuildDelegate(_ => false);
        }

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || report.summary.platform != BuildTarget.StandaloneOSX) return;

            // Retain the camera and hitbox anchors while removing components that call OVRPlugin.
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (component is OVRManager or OVRCameraRig or OVRHeadsetEmulator)
                        Object.DestroyImmediate(component);
                }
            }
        }
    }
}
