using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Orchard.EditorTools
{
    // menu Orchard > Build For Web makes the browser version in the docs folder,
    // github pages can show that folder as a web page
    public static class OrchardWebBuild
    {
        const string SceneFile = "Assets/Orchard/Orchard.unity";
        const string OutputFolder = "docs";

        [MenuItem("Orchard/Build For Web")]
        static void Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                EditorUtility.DisplayDialog("Orchard", "Web Build Support is not installed. Add it in Unity Hub > Installs > Add modules.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // game builds itself when it starts, so an empty scene is enough
            if (!File.Exists(SceneFile))
            {
                Scene emptyScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(emptyScene, SceneFile);
            }

            PlayerSettings.productName = "Orchard of the Last Season";
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.defaultWebScreenWidth = 1252;
            PlayerSettings.defaultWebScreenHeight = 704;
            // github pages does not say that files are compressed, so the page unpacks them itself
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;

            BuildPlayerOptions options = new BuildPlayerOptions();
            options.scenes = new string[] { SceneFile };
            options.locationPathName = OutputFolder;
            options.target = BuildTarget.WebGL;
            options.targetGroup = BuildTargetGroup.WebGL;
            options.options = BuildOptions.None;

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                EditorUtility.DisplayDialog("Orchard", "The web build did not finish. Look at the red lines in the Console.", "OK");
                return;
            }

            // main .gitignore skips every folder called Build, this keeps docs/Build in git
            File.WriteAllText(Path.Combine(OutputFolder, ".gitignore"), "!Build/\n");
            File.WriteAllText(Path.Combine(OutputFolder, ".nojekyll"), "");

            EditorUtility.DisplayDialog("Orchard", "The web version is ready in the docs folder.", "OK");
            EditorUtility.RevealInFinder(Path.Combine(OutputFolder, "index.html"));
        }
    }
}
