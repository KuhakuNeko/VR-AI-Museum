using System;
using UnityEngine;

public class ChatbotTTS_Powershell : MonoBehaviour
{

    [SerializeField]
    public bool EnableDebug = false;

    void Start()
    {
        
    }

    public void Speak(string text)
    {
        if (EnableDebug)
            Debug.Log("TTS async speak: " + text);

        StartCoroutine(RunPowerShellAsync(text));
    }

    // Basically just calls the built-in windows tts through a powershell command
    private System.Collections.IEnumerator RunPowerShellAsync(string text)
    {
        string escapedText = text.Replace("'", "''");

        var psi = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "powershell",
            Arguments = $"-Command \"Add-Type -AssemblyName System.Speech; " +
                        $"(New-Object System.Speech.Synthesis.SpeechSynthesizer).Speak('{escapedText}')\"",
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };

        var process = System.Diagnostics.Process.Start(psi);

        // Wait until process exits without blocking the main thread
        while (!process.HasExited)
            yield return null;

        string error = process.StandardError.ReadToEnd();
        if (!string.IsNullOrEmpty(error))
            Debug.LogError("PS Error: " + error);
    }

}