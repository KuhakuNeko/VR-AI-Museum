using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.InputSystem.Controls; // ButtonControl + AxisControl

public class ControllerMapping : MonoBehaviour
{
    [Tooltip("Enable or disable VR controller log messages.")]
    public bool EnableLogs = true;

    void Update()
    {
        if (!EnableLogs)
            return; // Skip all logging if disabled

        // --- Right Hand (A, B, Trigger, Grip) ---
        var rightHand = XRController.rightHand;
        if (rightHand != null)
        {
            var aButton = rightHand["primaryButton"] as ButtonControl;
            var bButton = rightHand["secondaryButton"] as ButtonControl;
            var trigger = rightHand["trigger"] as AxisControl;   // index trigger
            var grip = rightHand["grip"] as AxisControl;         // grip trigger (side)

            if (aButton != null && aButton.wasPressedThisFrame)
                Debug.Log("A pressed (Right Controller)");
            if (bButton != null && bButton.wasPressedThisFrame)
                Debug.Log("B pressed (Right Controller)");

            if (trigger != null && trigger.ReadValue() > 0.1f)
                Debug.Log($"Right Trigger: {trigger.ReadValue():F2}");

            if (grip != null && grip.ReadValue() > 0.1f)
                Debug.Log($"Right Grip: {grip.ReadValue():F2}");
        }

        // --- Left Hand (X, Y, Trigger, Grip) ---
        var leftHand = XRController.leftHand;
        if (leftHand != null)
        {
            var xButton = leftHand["primaryButton"] as ButtonControl;
            var yButton = leftHand["secondaryButton"] as ButtonControl;
            var trigger = leftHand["trigger"] as AxisControl;   // index trigger
            var grip = leftHand["grip"] as AxisControl;         // grip trigger (side)

            if (xButton != null && xButton.wasPressedThisFrame)
                Debug.Log("X pressed (Left Controller)");
            if (yButton != null && yButton.wasPressedThisFrame)
                Debug.Log("Y pressed (Left Controller)");

            if (trigger != null && trigger.ReadValue() > 0.1f)
                Debug.Log($"Left Trigger: {trigger.ReadValue():F2}");

            if (grip != null && grip.ReadValue() > 0.1f)
                Debug.Log($"Left Grip: {grip.ReadValue():F2}");
        }
    }
}
