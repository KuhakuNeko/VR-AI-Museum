using UnityEngine;
using System.Collections.Generic;

public class RoomSense : MonoBehaviour
{
    public static RoomSense Instance;

    public enum DetectionMode { Triggers, PositionCheck, Auto }

    [Header("Settings")]
    [Tooltip("Detection method:\n\n" +
             "Triggers: Uses dedicated trigger colliders\n" +
             "PositionCheck: Checks player position every frame\n" +
             "Auto: Chooses the best method automatically")]
    public DetectionMode detectionMode = DetectionMode.Auto;

    [Tooltip("The player's Transform. If empty, searches for GameObject with 'Player' tag.")]
    public Transform player;

    [Space(10)]
    [Tooltip("Log room entry/exit events to the console.")]
    public bool EnableConsoleDebug = true;

    [Header("Public Variables")]
    [Tooltip("Name of the room the player is currently inside.")]
    [SerializeField] 
    private string CurrentRoomName = "";

    private List<RoomTrigger> roomTriggers = new List<RoomTrigger>();
    private Collider[] roomColliders;

    /// Returns the current room name or empty if not in any room.
    public string currentRoomName => 
        string.IsNullOrEmpty(CurrentRoomName) ? "" : CurrentRoomName;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // Auto-detect player if not assigned
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj) player = playerObj.transform;
            else Debug.LogError("No player assigned and no GameObject with 'Player' tag found!");
        }

        roomColliders = GetComponentsInChildren<Collider>(true);
        InitializeDetectionSystem();
    }

    private void InitializeDetectionSystem()
    {
        // Auto-select detection mode
        if (detectionMode == DetectionMode.Auto)
        {
            detectionMode = (player && player.GetComponent<Rigidbody>())
                ? DetectionMode.Triggers
                : DetectionMode.PositionCheck;
        }

        if (detectionMode == DetectionMode.Triggers)
        {
            SetupTriggerSystem();
        }
        else if (detectionMode == DetectionMode.PositionCheck)
        {
            SetupPositionCheckSystem();
        }
    }

    private void SetupTriggerSystem()
    {
        // Clear any existing triggers
        foreach (RoomTrigger trigger in roomTriggers)
        {
            if (trigger != null) Destroy(trigger);
        }
        roomTriggers.Clear();

        // Create dedicated trigger components for each room
        foreach (Collider col in roomColliders)
        {
            // Ensure the collider is set up correctly
            col.isTrigger = true;
            col.enabled = true;

            // Add our custom trigger component
            RoomTrigger roomTrigger = col.gameObject.AddComponent<RoomTrigger>();
            roomTrigger.roomName = col.gameObject.name;
            roomTriggers.Add(roomTrigger);
        }

        if (EnableConsoleDebug) Debug.Log("Trigger mode initialized with " + roomTriggers.Count + " room triggers");
    }

    private void SetupPositionCheckSystem()
    {
        // For position check mode, ensure colliders are not triggers
        foreach (Collider col in roomColliders)
        {
            col.isTrigger = true;
            col.enabled = true;
        }
    }

    private void Update()
    {
        if (detectionMode == DetectionMode.PositionCheck && player != null)
        {
            CheckPosition();
        }
    }

    private void CheckPosition()
    {
        string newRoom = "";
        
        foreach (Collider col in roomColliders)
        {
            if (col.enabled && col.bounds.Contains(player.position))
            {
                newRoom = col.gameObject.name;
                break;
            }
        }

        // Update room state if changed
        if (newRoom != CurrentRoomName)
        {
            if (EnableConsoleDebug)
            {
                if (!string.IsNullOrEmpty(newRoom)) 
                    Debug.Log($"Entered: {newRoom}");
                else if (!string.IsNullOrEmpty(CurrentRoomName))
                    Debug.Log($"Exited: {CurrentRoomName}");
            }

            CurrentRoomName = newRoom;
        }
    }

    // Called by RoomTrigger components
    public void OnRoomEnter(string roomName)
    {
        if (detectionMode != DetectionMode.Triggers) return;
        
        if (EnableConsoleDebug) Debug.Log($"Entered: {roomName}");
        CurrentRoomName = roomName;
    }

    // Called by RoomTrigger components
    public void OnRoomExit(string roomName)
    {
        if (detectionMode != DetectionMode.Triggers) return;
        
        if (CurrentRoomName == roomName)
        {
            if (EnableConsoleDebug) Debug.Log($"Exited: {roomName}");
            CurrentRoomName = "";
        }
    }

    /// Checks if the player is in a specific room.
    public bool IsPlayerInRoom(string roomName) => 
        CurrentRoomName == roomName;

    // Custom trigger component for each room
    private class RoomTrigger : MonoBehaviour
    {
        public string roomName;
        private int playerCount = 0;

        private void OnTriggerEnter(Collider other)
        {
            if (!RoomSense.Instance.player) return;
            if (!other.transform.IsChildOf(RoomSense.Instance.player)) return;

            playerCount++;
            if (playerCount == 1) // First entry
            {
                RoomSense.Instance.OnRoomEnter(roomName);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (!RoomSense.Instance.player) return;
            if (!other.transform.IsChildOf(RoomSense.Instance.player)) return;

            playerCount--;
            if (playerCount == 0) // Last exit
            {
                RoomSense.Instance.OnRoomExit(roomName);
            }
        }
    }
}