using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// This script checks whether the player is physically inside specific trigger zones (colliders)
public class PositionSense : MonoBehaviour
{
    public Transform player; // Assign the player Transform in the Inspector | used to get player position
    private Collider[] childColliders; // Stores all colliders attached to this GameObject and its children
    private Dictionary<Collider, bool> colliderStates = new Dictionary<Collider, bool>(); // Tracks whether the player is currently inside each collider with pairs like (collider1, true)
    public bool EnableConsoleDebug;
    
    private void Start()
    {
        // Finds all colliders attached to this GameObject and its children
        childColliders = GetComponentsInChildren<Collider>();

        // Initialize states (false = player not inside)
        foreach (var col in childColliders)
        {
            if (col.isTrigger)
                colliderStates[col] = false;
        }
    }

    private void Update()
    {
        // Loop through all child colliders
        foreach (var col in childColliders)
        {
            // Skip non-trigger colliders
            if (!col.isTrigger) continue;

            // Check if the player's position is inside the collider's bounding box
            bool isInside = col.bounds.Contains(player.position);

            // Get the previous state / frame by frame check (was the player inside?)
            bool wasInside = colliderStates[col];

            // Debug
            if(EnableConsoleDebug){
                if (isInside && !wasInside)
                {
                    // Player just entered
                    Debug.Log("Player entered: " + col.name);
                }
                else if (!isInside && wasInside)
                {
                    // Player just exited
                    Debug.Log("Player left: " + col.name);
                }
            }

            // Update the current state for this collider
            colliderStates[col] = isInside;

        }
    }

    //This one is getting called by the GazeSense script in order to check whether the player is position inside the matching collider or not.
    public bool IsInsideCollider(string colliderName)
    {
        foreach (var kvp in colliderStates)
        {
            // If the name matches and the player is inside, return true (is inside)
            if (kvp.Key.name == colliderName && kvp.Value)
                return true;
        }

        // If no match is found or the player is outside, return false
        return false;
    }

}