using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Tools > Bitheral > Build for web. Sets the project up for a small, quick web build, makes it, and leaves one zip to upload in the CMS.
/// The zip isn't squashed any further, because the build inside already is.
/// </summary>
public static class BitheralWebBuild
{
    private const string Template = "Bitheral";

#if !UNITY_WEBGL
    [MenuItem("Tools/Bitheral/Switch to Web")]
    private static void Switch()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            EditorUtility.DisplayDialog("Build for web", "Add Web Build Support to this version of Unity in the Unity Hub first.", "OK");
            return;
        }

        // The rest of the menu appears once Unity has switched over.
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
    }
#else
    [MenuItem("Tools/Bitheral/Build for web")]
    private static void Build()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();

        if (scenes.Length == 0)
        {
            EditorUtility.DisplayDialog("Build for web", "There are no scenes in the build. Add them in the build settings first.", "OK");
            return;
        }

        if (!Apply())
        {
            return;
        }

        string name = string.Join("-", PlayerSettings.productName.ToLowerInvariant().Split(Path.GetInvalidFileNameChars().Append(' ').ToArray(), StringSplitOptions.RemoveEmptyEntries));
        string output = Path.GetFullPath(Path.Combine("Builds", "Web", name));
        string zip = output + ".zip";

        // Files of an earlier build would end up in the zip too.
        if (Directory.Exists(output))
        {
            Directory.Delete(output, true);
        }

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = output,
            target = BuildTarget.WebGL,
            targetGroup = BuildTargetGroup.WebGL,
            options = BuildOptions.None,
        });

        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError($"The web build didn't finish: {report.summary.result}. The errors above say why.");
            return;
        }

        Zip(output, zip);
        Debug.Log($"Ready to upload: {zip} ({new FileInfo(zip).Length / 1048576f:0.0} MB)");
        EditorUtility.RevealInFinder(zip);
    }

    [MenuItem("Tools/Bitheral/Only change the settings")]
    private static void OnlyApply() => Apply();

    private static bool Apply()
    {
        if (!File.Exists($"Assets/WebGLTemplates/{Template}/index.html"))
        {
            EditorUtility.DisplayDialog("Build for web", $"Copy the {Template} folder into Assets/WebGLTemplates first.", "OK");
            return false;
        }

        PlayerSettings.WebGL.template = $"PROJECT:{Template}";

        // The CMS tells browsers how the files are squashed, so the game doesn't have to unpack itself.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.dataCaching = true;
        // Threads need headers that the sites don't send.
        PlayerSettings.WebGL.threadsSupport = false;

        // Smaller still are ManagedStrippingLevel.High and WebGLExceptionSupport.None. High can remove code that's only found by name while
        // the game runs, and with None the first exception ends the game, so try those one at a time.
        PlayerSettings.stripEngineCode = true;
        PlayerSettings.stripUnusedMeshComponents = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);

#if UNITY_6000_0_OR_NEWER
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
        PlayerSettings.WebGL.wasm2023 = true;
        // The smallest, and the slowest to build. This one is kept on this computer, not in the project.
        UnityEditor.WebGL.UserBuildSettings.codeOptimization = UnityEditor.WebGL.WasmCodeOptimization.DiskSizeLTO;
#endif

        AssetDatabase.SaveAssets();
        Debug.Log($"Web settings saved. Template: {PlayerSettings.WebGL.template}, compression: {PlayerSettings.WebGL.compressionFormat}, stripping: {PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL)}");

        return true;
    }
#endif

    /// <summary>Puts a folder's files in a zip as they are. Written out here, as not every project can reach .NET's own.</summary>
    public static void Zip(string folder, string zip)
    {
        uint[] table = Enumerable.Range(0, 256).Select(n => Enumerable.Range(0, 8).Aggregate((uint)n, (c, _) => (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1)).ToArray();
        var index = new List<byte[]>();

        using (var output = new BinaryWriter(File.Create(zip)))
        {
            foreach (string file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories).OrderBy(path => path, StringComparer.Ordinal))
            {
                byte[] name = Encoding.UTF8.GetBytes(file.Substring(folder.Length + 1).Replace('\\', '/'));
                byte[] data = File.ReadAllBytes(file);
                uint check = ~data.Aggregate(0xFFFFFFFF, (c, b) => table[(c ^ b) & 0xFF] ^ (c >> 8));
                uint start = (uint)output.BaseStream.Position;

                // Version, UTF-8 names, not squashed, 1 January 1980, then the check and both sizes
                byte[] about = Bytes(w => { w.Write((ushort)20); w.Write((ushort)0x800); w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)0x21); w.Write(check); w.Write(data.Length); w.Write(data.Length); w.Write((ushort)name.Length); w.Write((ushort)0); });
                output.Write(0x04034B50); output.Write(about); output.Write(name); output.Write(data);
                index.Add(Bytes(w => { w.Write(0x02014B50); w.Write((ushort)20); w.Write(about); w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)0); w.Write(0); w.Write(start); w.Write(name); }));
            }

            uint from = (uint)output.BaseStream.Position;
            index.ForEach(output.Write);
            output.Write(0x06054B50); output.Write(0); output.Write((ushort)index.Count); output.Write((ushort)index.Count);
            output.Write((uint)output.BaseStream.Position - 12 - from); output.Write(from); output.Write((ushort)0);
        }
    }

    private static byte[] Bytes(Action<BinaryWriter> write)
    {
        using (var memory = new MemoryStream())
        using (var writer = new BinaryWriter(memory))
        {
            write(writer);
            writer.Flush();
            return memory.ToArray();
        }
    }
}
