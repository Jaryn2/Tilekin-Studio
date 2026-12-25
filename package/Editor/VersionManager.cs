using System;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using static Tilekin.Editor.StudioWindow;
using Info = UnityEditor.PackageManager.PackageInfo;

namespace Tilekin.Editor
{
    public sealed class VersionManager : EditorWindow
    {
        internal const string GitUrl = "https://github.com/Jaryn2/Tilekin-Studio.git?path=/package";
        const string AssetVersion = "4.5.0";
        const string ExtrasName = "com.unity.2d.tilemap.extras";
        const string Releases = "https://github.com/Jaryn2/Tilekin-Studio/releases";
        AddRequest request;
        [NonSerialized] string message;
        [NonSerialized] bool failed;
        Info studio, extras;

        [MenuItem("Tools/Tilekin/Version Manager", false, 3)]
        public static void Open()
        {
            var window = GetWindow<VersionManager>(true, "Tilekin Version Manager", true);
            window.minSize = new Vector2(430, 365);
            window.Refresh();
        }

        // Unity resolves the package graph before compiling our editor assembly.
        // Read its actual result, leaving existing projects and their pins alone.
        internal static string TestedExtras(string editor)
        {
            if (editor.StartsWith("6000.7.", StringComparison.Ordinal)) return "10.0.2";
            if (editor.StartsWith("6000.3.", StringComparison.Ordinal)) return "6.0.3";
            return null;
        }

        internal static bool StandardGit(Info package) =>
            package != null && package.source == PackageSource.Git && package.isDirectDependency &&
            package.packageId == "com.tilekin.pixel-tileset-maker@" + GitUrl;

        void OnEnable() => Refresh();
        void OnFocus() => Refresh();
        void Refresh()
        {
            studio = Info.FindForAssembly(typeof(VersionManager).Assembly);
            extras = Info.FindForAssembly(typeof(RuleTile).Assembly);
            Repaint();
        }

        void Install(string id)
        {
            if (request != null) return;
            failed = false;
            message = "Waiting for Unity Package Manager…";
            try
            {
                request = Client.Add(id);
                EditorApplication.update += Poll;
            }
            catch (Exception e) { failed = true; message = e.Message; }
        }

        void Poll()
        {
            if (!request.IsCompleted) return;
            EditorApplication.update -= Poll;
            failed = request.Status != StatusCode.Success;
            message = failed ? request.Error.message : request.Result.displayName + " " + request.Result.version + " is installed.";
            request = null;
            if (this) Refresh();
            else if (failed) Debug.LogError(message);
        }

        static readonly Color Mint = new Color32(116,227,193,255), Text = new Color32(241,246,237,255);
        void OnGUI()
        {
            float width = Mathf.Min(position.width - 36, 570), x = (position.width - width) / 2;
            float half = (width - 8) / 2;
            var target = TestedExtras(Application.unityVersion);
            var actual = extras?.version;
            bool git = StandardGit(studio);
            var source = studio == null ? "Assets" : studio.source.ToString();
            string hash = studio?.git?.hash;
            if (!string.IsNullOrEmpty(hash)) source += "   /   " + hash.Substring(0, Math.Min(8,hash.Length));
            EditorGUI.DrawRect(new Rect(0,0,position.width,position.height), new Color32(20,24,30,255));
            Label(new Rect(x,12,width,24),"TILEKIN    /    VERSION MANAGER",12,Mint,true);
            Label(new Rect(x,39,width,28),"Unity " + Application.unityVersion,21,Text,true);
            EditorGUI.DrawRect(new Rect(x,79,width,98),new Color32(34,40,47,255));
            void Row(int i, string key, string value)
            {
                Label(new Rect(x+12,84+30*i,145,25),key,12,Text);
                Label(new Rect(x+154,84+30*i,width-166,25),value,12,Mint,true,TextAnchor.MiddleRight);
            }
            Row(0,"Tilekin Studio",(studio?.version ?? AssetVersion) + "   /   " + source);
            Row(1,"Tilemap Extras",actual ?? "Unavailable");
            Row(2,"Tested Extras version",target ?? "Unverified Editor");
            string status = target == null ? "Tested in Unity 6000.3 and 6000.7. This Editor is unverified." :
                target == actual ? "Your project uses the tested Tilemap Extras version. No changes needed." :
                "Your Extras version differs from the tested version. Check compatibility before changing project dependencies.";
            GUILayout.BeginArea(new Rect(x,187,width,53));
            EditorGUILayout.HelpBox(message ?? status, failed || (message == null && target != actual) ? MessageType.Warning : MessageType.Info);
            GUILayout.EndArea();

            bool older = target != null && extras?.source == PackageSource.Registry &&
                Version.TryParse(actual,out var installed) && installed < new Version(target);
            using (new EditorGUI.DisabledScope(request != null || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (git && ActionButton(new Rect(x,243,half,33),"Update from Git",true) &&
                    EditorUtility.DisplayDialog("Update Tilekin Studio?", "Save your draft first. Unity will fetch the latest main branch and may reload scripts.", "Update", "Cancel"))
                    Install(GitUrl);
                if (!git && ActionButton(new Rect(x,243,half,33),"View releases")) Application.OpenURL(Releases);
                if (older)
                {
                    if (ActionButton(new Rect(x+half+8,243,half,33),"Use Extras " + target) &&
                        EditorUtility.DisplayDialog("Change Tilemap Extras?", "This sets Tilemap Extras " + target + " as a direct dependency for the entire project. Other tools may be affected.", "Install", "Cancel"))
                        Install(ExtrasName + "@" + target);
                }
                else if (ActionButton(new Rect(x+half+8,243,half,33),"Package Manager"))
                    UnityEditor.PackageManager.UI.Window.Open(ExtrasName);
            }
            if (ActionButton(new Rect(x,284,half,31),"Copy Git URL")) { EditorGUIUtility.systemCopyBuffer = GitUrl; ShowNotification(new GUIContent("Git URL copied")); }
            if (ActionButton(new Rect(x+half+8,284,half,31),"Refresh status")) { if (request == null) { message = null; failed = false; } Refresh(); }
            Label(new Rect(x,324,width,24),git ? "Git updates run only when you request them." : "Use the same install method to update this copy.",11,Text);
        }
    }
}
