using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;

public class GazeSense : MonoBehaviour
{
    public static GazeSense Instance;

    [Header("Settings")]
    [Tooltip("Minimum time (in seconds) before logging a gaze interaction.")]
    public float minGazeTimeThreshold = 1.0f;

    [Header("Log Files")]
    [Tooltip("Relative folder inside the project to store the CSV file.")]
    public string relativeFolder = "Dimitris Kostadimas/Logs";

    [Tooltip("Give the CSV file name (Include the .csv extension optimally).")]
    public string fileName = "GazeLog.csv";

    [Tooltip("Add current date and time to the CSV file name.")]
    public bool addTimestampToFileName = false;

    [Tooltip("Append unique ID to the gaze log file name (The timestamp option should be disabled for this to work).")]
    public bool enableIDNamingSystem = false;

    [Tooltip("Show gaze tracking logs in unity console.")]
    public bool EnableConsoleLog = false;

    [Tooltip("Show real time tracking logs in unity console by the gaze interactable script.")]
    public bool EnableConsoleLog2 = false;

    // Public variable containing the currently gazed object
    [Tooltip("For debug purposes. It shows the actual current exhibit the visitor is looking at in the unity inspector.")]
    public string currentGazedObject;

    // Narrative tracking for journey log
    [Header("Journey Tracking Narative (Natural Language Feature)")]
    [Tooltip("Relative folder inside the project to store the narrative TXT log file.")]
    public string narrativeRelativeFolder = "Dimitris Kostadimas/Journey";

    [Tooltip("Give the TXT journey narrative log file name (include .txt extension).")]
    public string narrativeFileName = "Journey.txt";

    private string lastRoom = null;
    private List<string> narrativeFragments = new List<string>();
    private Dictionary<string, float> roomTimeSpent = new Dictionary<string, float>();

    // Variation banks (simple arrays)
    // Linking words for smoother narrative flow
    private string[] linkingWords = {
        "Afterwards", "Then", "Later on", "Subsequently",
        "Shortly after", "Moments later", "Following that", "Next",
        "Eventually", "Soon after", "Immediately after", "Continuing on"
    };

    // Gaze verbs to describe visitor attention
    private string[] gazeVerbs = {
        "they spent {0:F0}s looking at \"{1}\"",
        "they observed \"{1}\" for {0:F0}s",
        "they focused on \"{1}\" for {0:F0}s",
        "they examined \"{1}\" for {0:F0}s",
        "they inspected \"{1}\" for {0:F0}s",
        "they studied \"{1}\" for {0:F0}s",
        "their eyes lingered on \"{1}\" for {0:F0}s",
        "they carefully looked at \"{1}\" for {0:F0}s",
        "they admired \"{1}\" for {0:F0}s"
    };

    // Room transition verbs
    private string[] transitionVerbs = {
        "the visitor moved on to the *{0}*",
        "the visitor entered the *{0}*",
        "the visitor walked into the *{0}*",
        "the visitor proceeded to the *{0}*",
        "the visitor stepped into the *{0}*",
        "the visitor explored the *{0}*",
        "the visitor made their way to the *{0}*",
        "the visitor continued into the *{0}*",
        "the visitor advanced to the *{0}*"
    };

    [Header("Room Detect Sense")]
    public RoomSense RoomSenseScript;

    [Header("Validate Position (Experimental!)")]
    public PositionSense positionSense;

    [Tooltip("Enable position validation before logging.")]
    public bool requirePositionMatch = false;

    //Using dictionary for key-value pairs, the key is the exhibit name and the value is the start time of the gaze
    private Dictionary<string, float> activeGazings = new Dictionary<string, float>();

    //Saves the current room name that the visitor is at
    private string roomName;

    // For debug purpose only until now (if you uncomment you get real-time gaze log updates in the console)
    private void Update()
    {
        // if (!string.IsNullOrEmpty(currentGazedObject))
        // {
        //     Debug.Log($"Currently gazing at: {currentGazedObject} (for {Time.time - activeGazings[currentGazedObject]:F2} seconds)");
        // }
        // else
        // {
        //     Debug.Log("Not currently gazing at any object");
        // }
    }

    private void Awake()
    {
        // Sets up GazeSense.Instance so other scripts can use it
        if (Instance == null) Instance = this;
        else Destroy(gameObject); // Prevents duplicates

        // If enabled, adds a timestamp to the filenames so each session gets a unique log
        if (addTimestampToFileName)
        {
            string timestamp = System.DateTime.Now.ToString("dd-MM-yyyy+HH-mm-ss");

            // For CSV file
            string baseName = Path.GetFileNameWithoutExtension(fileName);
            string extension = Path.GetExtension(fileName);
            fileName = $"{baseName}_{timestamp}{extension}";

            // For Narrative file
            baseName = Path.GetFileNameWithoutExtension(narrativeFileName);
            extension = Path.GetExtension(narrativeFileName);
            narrativeFileName = $"{baseName}_{timestamp}{extension}";
        }
        else if (enableIDNamingSystem)
        {
            // Get the current player ID from the live instance and convert it to string
            string PlayerID = PersistentID.Instance.currentID.ToString();

            // For CSV file
            string baseName = Path.GetFileNameWithoutExtension(fileName);
            string extension = Path.GetExtension(fileName);
            fileName = $"{baseName}_ID{PlayerID}{extension}";

            // For Narrative file
            baseName = Path.GetFileNameWithoutExtension(narrativeFileName);
            extension = Path.GetExtension(narrativeFileName);
            narrativeFileName = $"{baseName}_ID{PlayerID}{extension}";
        }
    }

    public void StartGaze(string exhibitName)
    {
        // Only record if this exhibit isnt already being tracked (Usually only 1 at a time.)
        if (!activeGazings.ContainsKey(exhibitName))
        {
            activeGazings[exhibitName] = Time.time; // Record start time (time since game launch)
            currentGazedObject = exhibitName; // Set as current gazed object (public variable)
            roomName = RoomSenseScript.currentRoomName; //Gets the current room name from the RoomSense script getter
        }
    }

    public void StopGaze(string exhibitName)
    {
        // Checks if exhibit is on the gazing list
        if (activeGazings.ContainsKey(exhibitName))
        {
            float startTime = activeGazings[exhibitName];
            float duration = Time.time - startTime; // Saves how long visitor looked at something by abstracting the timestamp they started looking at it by the current timestamp

            // Makes sure that the visitor looked at the exhibit for at least X seconds to allow gaze logging otherwise DO NOT log the gaze interaction
            bool canLog = duration >= minGazeTimeThreshold;

            if (requirePositionMatch && positionSense != null)
            {
                canLog = canLog && positionSense.IsInsideCollider(exhibitName);
            }

            if (canLog)
            {
                SaveToCSV(exhibitName, duration);   // Sends gaze data to be appended in the CSV
                SaveJourneyLog(exhibitName, duration);
            }

            activeGazings.Remove(exhibitName);
            
            // Clear current gazed object if it's the one we're stopping
            if (currentGazedObject == exhibitName)
            {
                currentGazedObject = null;
            }
        }
    }

    // Create CSV
    private void SaveToCSV(string exhibitName, float timeSpent)
    {
        string folderPath = Path.Combine(Application.dataPath, relativeFolder);
        string filePath = Path.Combine(folderPath, fileName);

        // Create folder and file if it doesnt exist
        if (!Directory.Exists(folderPath))
        {
            Directory.CreateDirectory(folderPath);
        }

        // If the file doesnt exist, write a header line first
        if (!File.Exists(filePath))
        {
            File.WriteAllText(filePath, "Room|Exhibit|Time In Focus (seconds)\n");
        }

        // The line with the gaze data (also adds new line here)
        string line = $"{roomName}|{exhibitName}|{timeSpent:F2}\n";

        // Append it to the file
        File.AppendAllText(filePath, line);

        // Debug
        if(EnableConsoleLog)
            Debug.Log($"GazeSense: {exhibitName} at {roomName} looked at for {timeSpent:F2} sec. | Logged to: {fileName}");
    }

    // Builds a natural language description of the visitor’s journey
    private void SaveJourneyLog(string exhibitName, float timeSpent)
    {
        string currentRoom = roomName;

        string link = linkingWords[Random.Range(0, linkingWords.Length)]; // Random linking words

        // If this is the first room, start the story
        if (lastRoom == null)
        {
            narrativeFragments.Add($"The visitor begins their journey at *{currentRoom}* in the Museum Tériade.");
        }
        // If the room changed, describe the transition
        else if (currentRoom != lastRoom)
        {
            string transition = transitionVerbs[Random.Range(0, transitionVerbs.Length)];
            narrativeFragments.Add($"{link}, {string.Format(transition, currentRoom)}.");
        }


        // Describe the gaze interaction
        // If current time spent is bigger than 0 it means the visitor still looks at the exhibit so continue to update the log
        if (timeSpent > 0)
        {
            string gazeTemplate = gazeVerbs[Random.Range(0, gazeVerbs.Length)];
            narrativeFragments.Add($"{link}, " + string.Format(gazeTemplate, timeSpent, exhibitName) + ".");
        }
        else
        {
            narrativeFragments.Add($"{link}, they stopped gazing at something specific.");
        }

        // Track time spent in this room to add in the finalization
        if (!roomTimeSpent.ContainsKey(currentRoom))
            roomTimeSpent[currentRoom] = 0;
        roomTimeSpent[currentRoom] += timeSpent;

        lastRoom = currentRoom;

        // Save real-time here
        WriteNarrativeToFile();
    }


    private void WriteNarrativeToFile()
    {
        // Gets from public variables editable from the unity GUI
        string folderPath = Path.Combine(Application.dataPath, narrativeRelativeFolder);
        string filePath = Path.Combine(folderPath, narrativeFileName);

        // If folder doesnt exist, create it
        if (!Directory.Exists(folderPath))
            Directory.CreateDirectory(folderPath);

        // Adds the individual narrative fragments to one
        string fullNarrative = string.Join(" ", narrativeFragments);

        // Builds summary of time spent in each room and calculates the total time spent in the museum
        float totalTime = 0;
        List<string> summaryParts = new List<string>();
        foreach (var entry in roomTimeSpent)
        {
            summaryParts.Add($"{entry.Value:F0}s in the *{entry.Key}*");
            totalTime += entry.Value;
        }

        // Final closing string in journey logfile
        string summary = "In summary, they spent " + string.Join(", ", summaryParts) +
                        $", with a total of {totalTime:F0}s inside the Museum Tériade.";

        // combines the full narrative with the above closing string
        string output = fullNarrative + " " + summary;

        // Creates or overwrites the file in the path
        File.WriteAllText(filePath, output);

        if (EnableConsoleLog)
            Debug.Log("Narrative Log Saved:\n" + output);
    }

}