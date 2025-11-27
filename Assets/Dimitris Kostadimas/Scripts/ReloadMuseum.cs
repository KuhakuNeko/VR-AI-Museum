using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.SceneManagement;

public class ReloadMuseum : MonoBehaviour
{
    public Button ResetButton;
    public Button ExitButton;

    void Start()
    {
        // Ensure cursor is visible and unlocked
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // Add listeners to buttons
        if (ResetButton != null)
            ResetButton.onClick.AddListener(OnClickReset);

        if (ExitButton != null)
            ExitButton.onClick.AddListener(OnClickExit);
    }

    void OnClickReset()
    {
        SceneManager.LoadScene("VR-AI Museum");
    }

    void OnClickExit()
    {
        // Close the application
        Application.Quit();

        // Optional: For testing inside the Unity Editor
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
}
