using System.IO;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

/// <summary>
/// Packs the two packages into tarballs, with the demo of this project as the uGUI package's sample.
/// Belongs to this project, not to the packages: the demo is only kept here, where it can be edited.
/// </summary>
public static class PackageBuilder
{
    private const string CORE = "com.animaforge.dialogues";
    private const string UGUI = "com.animaforge.dialogues.ugui";
    private const string OUTPUT = "Builds/Packages";
    private const string STAGING = "Temp/PackageBuild";

    private static readonly string[] SCENES =
    {
        "Assets/Scenes/DialogueGUI.unity",
        "Assets/Scenes/DialogueBubbleChat.unity",
        "Assets/Scenes/DialogueOnScreen.unity"
    };

    private static PackRequest _request;

    [MenuItem("Tools/Dialogue System/Build Packages", false, 100)]
    public static void Build()
    {
        if (_request != null)
            return;

        if (Directory.Exists(STAGING))
            Directory.Delete(STAGING, true);

        Directory.CreateDirectory(STAGING);
        Directory.CreateDirectory(OUTPUT);

        Stage(CORE);
        Stage(UGUI);
        AddDemo($"{STAGING}/{UGUI}/Samples~/Demo");

        Pack(CORE, () => Pack(UGUI, () => Debug.Log($"Packages built in {Path.GetFullPath(OUTPUT)}")));
    }

    private static void Stage(string package) =>
        FileUtil.CopyFileOrDirectory($"Packages/{package}", $"{STAGING}/{package}");

    // With the .meta files, so the scenes keep finding their assets.
    private static void AddDemo(string folder)
    {
        Directory.CreateDirectory(folder + "/Scenes");
        FileUtil.CopyFileOrDirectory("Assets/DialogueSystem/Demo", folder + "/Content");
        FileUtil.CopyFileOrDirectory("Assets/DialogueSystem/Demo.meta", folder + "/Content.meta");

        foreach (string scene in SCENES)
        {
            string target = folder + "/Scenes/" + Path.GetFileName(scene);
            FileUtil.CopyFileOrDirectory(scene, target);
            FileUtil.CopyFileOrDirectory(scene + ".meta", target + ".meta");
        }
    }

    private static void Pack(string package, System.Action onDone)
    {
        // The newer overload signs the package for a Unity organisation, which a local tarball does not need.
#pragma warning disable 618
        _request = Client.Pack(Path.GetFullPath($"{STAGING}/{package}"), Path.GetFullPath(OUTPUT));
#pragma warning restore 618

        EditorApplication.update += Wait;

        void Wait()
        {
            if (!_request.IsCompleted)
                return;

            EditorApplication.update -= Wait;
            PackRequest done = _request;
            _request = null;

            if (done.Status == StatusCode.Success)
                onDone();
            else
                Debug.LogError($"Could not pack {package}: {done.Error.message}");
        }
    }
}
