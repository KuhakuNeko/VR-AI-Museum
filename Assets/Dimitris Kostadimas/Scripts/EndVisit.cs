using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using System.Diagnostics;
using TMPro;

using Debug = UnityEngine.Debug;

public class EndVisit : MonoBehaviour
{
    public TMP_Text[] teleportText;
    public string SurveyURL;
    
    // prevents multiple runs
    private bool hasTriggered = false;

    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    void OnTriggerEnter(Collider other)
    {
        // if the collider was already triggered before, ignore
        if (hasTriggered) return;
        hasTriggered = true;

        Debug.Log("Visit is over, saving data...");
        
        StartCoroutine(WaitAndLoadScene());
    }

    IEnumerator WaitAndLoadScene()
    {
        // Activate all assigned text objects
        foreach (TMP_Text text in teleportText)
        {
            if (text != null)
            {
                text.gameObject.SetActive(true);

                // Fade in each text
                Color startColor = text.color;
                startColor.a = 0f;
                text.color = startColor;

                float duration = 1f;
                float elapsed = 0f;

                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float alpha = Mathf.Clamp01(elapsed / duration);
                    text.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
                    yield return null;
                }
            }
        }

        //Get visitors ID and convert it to string
        string PlayerID = PersistentID.Instance.currentID.ToString();
        
        //Creates final survey url that passes the ID as an identifier in the web browser for automatic file naming
        string FinalSurveyURL = SurveyURL + "?id=" + PlayerID;
        //Debug.Log($"{FinalSurveyURL}");

        // Open survey page URL
        //Application.OpenURL(FinalSurveyURL);

        // Open Firefox explicitly (important for compatibility issues)
        string firefoxPath = @"C:\Program Files\Mozilla Firefox\firefox.exe"; // adjust if needed
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = firefoxPath,
                Arguments = $"\"{FinalSurveyURL}\"",
                UseShellExecute = true
            };
            Process.Start(psi);
        }
        catch
        {
            Debug.LogWarning("Firefox not found at path. Opening in default browser instead.");
            Application.OpenURL(FinalSurveyURL);
        }

        // Wait for seconds
        yield return new WaitForSeconds(5f);

        //Load survey scene
        SceneManager.LoadScene("SurveyCollectMode");
    }
}