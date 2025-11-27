using UnityEngine;
using System.IO;

public class PersistentID : MonoBehaviour
{
    [Header("ID Settings")]
    [Tooltip("Relative folder to store the ID file.")]
    public string relativeFolder = "Dimitris Kostadimas/Logs";

    [Tooltip("Current ID (Visible in Inspector).")]
    public int currentID;

    [Tooltip("Enable debug logs.")]
    public bool enableDebugLog = false;

    private string idFilePath;

    // Public instance for the ID to be accessible from scripts everywhere
    public static PersistentID Instance;

    private void Awake()
    {
        Instance = this;
        
        string folderPath = Path.Combine(Application.dataPath, relativeFolder);
        idFilePath = Path.Combine(folderPath, "PlayerID.txt");

        // Ensure folder exists
        if (!Directory.Exists(folderPath))
            Directory.CreateDirectory(folderPath);

        // Load current ID from file
        if (File.Exists(idFilePath))
        {
            string text = File.ReadAllText(idFilePath);
            int.TryParse(text, out currentID);
        }
        else
        {
            currentID = 0;
        }

        // Increment ID on scene load and write it on file
        currentID++;
        File.WriteAllText(idFilePath, currentID.ToString());

        if (enableDebugLog)
            Debug.Log($"PlayerID incremented. CurrentID = {currentID}");
    }
}