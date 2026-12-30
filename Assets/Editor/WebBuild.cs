using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class WebBuild
{
	private const string OutputPath = "builds/WebGL";

	// Batch mode: -executeMethod WebBuild.Build
	[MenuItem("Build/WebGL")]
	public static void Build()
	{
		BuildPlayerOptions options = new BuildPlayerOptions
		{
			scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
			locationPathName = OutputPath,
			target = BuildTarget.WebGL,
			targetGroup = BuildTargetGroup.WebGL,
			options = BuildOptions.None
		};

		BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
		bool succeeded = summary.result == BuildResult.Succeeded;

		if (succeeded)
		{
			Debug.Log("WebGL build written to " + OutputPath);
		}
		else
		{
			Debug.LogError("WebGL build " + summary.result + " with " + summary.totalErrors + " error(s)");
		}

		if (Application.isBatchMode)
		{
			EditorApplication.Exit(succeeded ? 0 : 1);
		}
	}
}
