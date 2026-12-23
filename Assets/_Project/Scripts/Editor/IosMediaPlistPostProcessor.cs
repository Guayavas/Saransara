#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace HablaConmigo.Editor
{
    public static class IosMediaPlistPostProcessor
    {
        private const string PhotoLibraryDescription =
            "Necesitamos acceso a tus fotos para personalizar tarjetas familiares localmente.";
        private const string CameraDescription =
            "Necesitamos acceso a la cámara para tomar fotos familiares localmente.";

        [PostProcessBuild(99)]
        public static void OnPostProcessBuild(BuildTarget target, string pathToBuiltProject)
        {
            if (target != BuildTarget.iOS) return;

            string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
            if (!File.Exists(plistPath)) return;

            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            PlistElementDict root = plist.root;

            EnsureKey(root, "NSPhotoLibraryUsageDescription", PhotoLibraryDescription);
            EnsureKey(root, "NSCameraUsageDescription", CameraDescription);

            plist.WriteToFile(plistPath);
        }

        private static void EnsureKey(PlistElementDict root, string key, string value)
        {
            if (!root.values.ContainsKey(key) || string.IsNullOrWhiteSpace(root[key]?.AsString()))
            {
                root.SetString(key, value);
            }
        }
    }
}
#endif
