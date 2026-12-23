#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

namespace NumberDrop.Editor
{
    public sealed class AndroidVibratePermissionPostprocessor : IPostGenerateGradleAndroidProject
    {
        private const string VibratePermission = "android.permission.VIBRATE";

        public int callbackOrder { get { return 100; } }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifestPath)) return;

            string xml = File.ReadAllText(manifestPath);
            if (xml.Contains(VibratePermission)) return;

            int insertIndex = xml.IndexOf("<application", System.StringComparison.Ordinal);
            if (insertIndex < 0) return;

            string permissionTag = "    <uses-permission android:name=\"" + VibratePermission + "\" />\n";
            xml = xml.Insert(insertIndex, permissionTag);
            File.WriteAllText(manifestPath, xml);
        }
    }
}
#endif
