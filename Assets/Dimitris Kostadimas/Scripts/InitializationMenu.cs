using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class InitializationMenu : MonoBehaviour
{
    [Header("Objects to Disable")]
    public GameObject[] objectsToDisable;
    public Image imageToFade;

    [Tooltip("Duration of the fade-out effect in seconds.")]
    public float fadeDuration = 1.5f;

    private OllamaIntegration ollamaIntegration;
    private bool hasInitialized = false;

    void Start()
    {
        ollamaIntegration = FindObjectOfType<OllamaIntegration>();

        if (ollamaIntegration == null)
            Debug.LogError("InitializationMenu: OllamaIntegration not found in the scene.");
    }

    void Update()
    {
        if (!hasInitialized && ollamaIntegration != null && ollamaIntegration.RAGReady)
        {
            DisableInitializationElements();
            hasInitialized = true;
        }
    }

    private void DisableInitializationElements()
    {
        foreach (var obj in objectsToDisable)
        {
            if (obj != null)
                obj.SetActive(false);
        }

        if (imageToFade != null)
            StartCoroutine(FadeOutImage(imageToFade, fadeDuration));

        Debug.Log("InitializationMenu: Disabled objects and instructions image fade after RAGReady.");
    }

    private IEnumerator FadeOutImage(Image img, float duration)
    {
        float elapsed = 0f;
        Color originalColor = img.color;

        while (elapsed < duration)
        {
            float alpha = Mathf.Lerp(1f, 0f, elapsed / duration);
            img.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
            elapsed += Time.deltaTime;
            yield return null;
        }

        img.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0f);
        img.enabled = false; // Optional: disable after fade
    }
}
