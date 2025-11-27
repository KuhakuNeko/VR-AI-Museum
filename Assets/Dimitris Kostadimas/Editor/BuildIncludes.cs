using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using System.IO;
using System.Collections.Generic;

public class BuildIncludes : IPostprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPostprocessBuild(BuildReport report)
    {
        string buildDataPath = Path.Combine(
            Path.GetDirectoryName(report.summary.outputPath),
            Path.GetFileNameWithoutExtension(report.summary.outputPath) + "_Data"
        );

        // Define source-destination pairs
        var includes = new List<(string source, string relativeDest)>
        {
            ("Dimitris Kostadimas/Models", "Dimitris Kostadimas/Models"),
            ("Dimitris Kostadimas/Readme.txt", "Dimitris Kostadimas/Readme.txt")
        };

        foreach (var (sourceRel, destRel) in includes)
        {
            string sourcePath = Path.Combine(Application.dataPath, sourceRel);
            string destPath = Path.Combine(buildDataPath, destRel);

            if (Directory.Exists(sourcePath))
            {
                Directory.CreateDirectory(destPath);
                foreach (var file in Directory.GetFiles(sourcePath, "*", SearchOption.AllDirectories))
                {
                    string targetFile = file.Replace(sourcePath, destPath);
                    Directory.CreateDirectory(Path.GetDirectoryName(targetFile));
                    File.Copy(file, targetFile, true);
                }
                Debug.Log($"Copied folder: {sourceRel} -> {destPath}");
            }
            else if (File.Exists(sourcePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destPath));
                File.Copy(sourcePath, destPath, true);
                Debug.Log($"Copied file: {sourceRel} -> {destPath}");
            }
            else
            {
                Debug.LogWarning($"Source not found: {sourcePath}");
            }
        }
    }
}
