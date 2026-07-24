#nullable enable
#if UNITY_IOS
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace WareefsWorld.Editor
{
    /// <summary>
    /// Post-processes the generated Xcode project to add the Info.plist keys iOS requires at runtime.
    /// </summary>
    /// <remarks>
    /// The one that is not optional: <c>NSFaceIDUsageDescription</c>. Without it, the first call to the
    /// diary's Face ID prompt terminates the app — iOS treats a missing usage string as a privacy
    /// violation. Injecting it at build time (rather than relying on a hand-edited plist that a Unity
    /// re-export would clobber) keeps the guarantee attached to the code that needs it. The string is
    /// user-facing and deliberately plain about why the prompt appears.
    /// </remarks>
    public static class IOSPostProcess
    {
        [PostProcessBuild(100)]
        public static void OnPostProcessBuild(BuildTarget target, string pathToBuiltProject)
        {
            if (target != BuildTarget.iOS) return;

            string plistPath = pathToBuiltProject + "/Info.plist";
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);

            var root = plist.root;
            root.SetString("NSFaceIDUsageDescription",
                "Wareef's World uses Face ID to keep your diary private — only you can open it.");

            // The app is fully offline; declare no exception domains and disallow arbitrary loads.
            var ats = root.CreateDict("NSAppTransportSecurity");
            ats.SetBoolean("NSAllowsArbitraryLoads", false);

            // Portrait only, matching the room framing.
            var orientations = root.CreateArray("UISupportedInterfaceOrientations");
            orientations.AddString("UIInterfaceOrientationPortrait");

            plist.WriteToFile(plistPath);
            Debug.Log("[IOSPostProcess] Info.plist keys injected (Face ID usage, ATS, orientation).");
        }
    }
}
#endif
