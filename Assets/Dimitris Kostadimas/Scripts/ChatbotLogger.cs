using UnityEngine;
using System.IO;

public class ChatbotLogger : MonoBehaviour
{
    public static ChatbotLogger Instance;

    [Header("File Settings")]
    [Tooltip("Relative folder inside the project to store the chat log file.")]
    public string relativeFolder = "Dimitris Kostadimas/Logs";

    [Tooltip("Chat log file name.")]
    public string fileName = "ChatLog.txt";

    [Tooltip("Add current date and time to the chat log file name.")]
    public bool addTimestampToFileName = false;

    [Tooltip("Append unique ID to the chat log file name (The timestamp option should be disabled for this to work).")]
    public bool enableIDNamingSystem = false;

    [Header("Header Settings")]
    [Tooltip("Enable to include a custom header at the top of the chat log file.")]
    public bool enableHeader = false;

    [Tooltip("Custom header text to include at the top of the file if enabled.")]
    [TextArea]
    public string customHeaderText = "=== Chat Log Started ===";

    [Header("Debug Settings")]
    [Tooltip("Show chat logs in Unity console.")]
    public bool EnableConsoleLog = false;

    private string filePath;
    private float sessionStartTime;

    private void Start()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        sessionStartTime = Time.time;

        // Add timestamp to filename if enabled
        if (addTimestampToFileName)
        {
            string timestamp = System.DateTime.Now.ToString("dd-MM-yyyy+HH-mm-ss");
            string baseName = Path.GetFileNameWithoutExtension(fileName);
            string extension = Path.GetExtension(fileName);
            fileName = $"{baseName}_{timestamp}{extension}";
        }
        else if (enableIDNamingSystem)
        {
            // Get the current player ID from the live instance and convert it to string
            string PlayerID = PersistentID.Instance.currentID.ToString();
            string baseName = Path.GetFileNameWithoutExtension(fileName);
            string extension = Path.GetExtension(fileName);
            fileName = $"{baseName}_ID{PlayerID}{extension}";
        }

        // Build full path
        string folderPath = Path.Combine(Application.dataPath, relativeFolder);
        filePath = Path.Combine(folderPath, fileName);

        // Ensure directory exists
        if (!Directory.Exists(folderPath))
        {
            Directory.CreateDirectory(folderPath);
        }

        // Create file with optional header (this appears inside the txt/csv)
        if (!File.Exists(filePath))
        {
            if (enableHeader && !string.IsNullOrEmpty(customHeaderText))
            {
                File.WriteAllText(filePath, customHeaderText + "\n");
            }
            else
            {
                File.WriteAllText(filePath, string.Empty);
            }
        }
    }

    //Gets time and appends time, speaker and message to the log file (e.g. 01:24 AI: How could i assist you today?)
    public void LogMessage(string speaker, string message)
    {
        float elapsed = Time.time - sessionStartTime;
        int minutes = Mathf.FloorToInt(elapsed / 60f);
        int seconds = Mathf.FloorToInt(elapsed % 60f);
        string timeStamp = $"[{minutes}:{seconds:00}]";

        string line = $"{timeStamp} {speaker}: {message}\n";
        File.AppendAllText(filePath, line);

        if (EnableConsoleLog)
            Debug.Log($"Logged chat: {line.Trim()}");
    }

    //This is to get called by the rest of the scripts so they know where to write stuff
    //(obsolete for now since i pass the message through the function LogMessage)
    public string GetLogPath()
    {
        return filePath;
    }
}
