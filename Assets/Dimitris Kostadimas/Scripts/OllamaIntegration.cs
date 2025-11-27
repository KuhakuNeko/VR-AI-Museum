using System.Collections.Generic;
using UnityEngine.Networking;
using System.Collections;
using UnityEngine;
using System.Text;
using System.IO;
using TMPro;

public class OllamaIntegration : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Enter the name of the model Ollama model you are using. Make sure to have it downloaded and running in the background.")]
    public string OllamaModelName = "deepseek-v2:latest";

    [Tooltip("The initial promt serves as world context for the LLM as well as giving it character. If left empty it wont be used and fed at all.")]
    [TextArea(4, 10)]
    public string InitialPromt = "";

    [Tooltip("Extra text to append to the visitor's prompt repeatedly before sending to the model in order to enchance the quality of the reply. If left empty only the original visitor's promt will be sent.")]
    [TextArea(4, 8)]
    public string ExtraPromptText = "";

    [Tooltip("Set an approximate max length for the answers that the LLM will offer.")]
    public int maxReplyTokens = 100;

    [Tooltip("Enable or disable unity console logs about LLM integration.")]
    public bool EnableConsoleLog = true;

    [Tooltip("The generated reply of the model to the visitor's prompt. Visible through the inspector for testing purposes only.")]
    public string LLMReply;

    [Header("UI Settings")]
    [Tooltip("Enable visible UI subtitles for the LLM replies.")]
    public bool EnableLLMSubtitle = true;

    [Tooltip("TextMeshProUGUI element to display Ollama's reply.")]
    public TextMeshProUGUI OllamaReplyText;

    [Tooltip("Base delay in seconds per word before fading out the chatbot reply from the screen.")]
    public float SecondsPerWord = 1f;

    [Header("TTS")]
    [Tooltip("The object with the script for TTS functionality.")]
    public ChatbotTTS_Powershell ChatbotTTSScript;

    [Tooltip("Enables or disables TTS for chatbot replies.")]
    public bool EnableChatTTS = true;

    [Header("Chatbot Logger")]
    [Tooltip("Point to the chatbot logger script in order to save interaction to the txt log.")]
    public ChatbotLogger ChatbotLoggerScript;

    // This is one is used to know when the LLM is proccessing a promt and generating answers. If so the talk to LLM function is disabled in the whisper script.
    [SerializeField]
    [HideInInspector]
    private bool awaitingAnswer = false;

    // Public getter only to make sure this thing works.
    public bool AwaitingAnswer => awaitingAnswer;

    private Coroutine _replyFadeCoroutine; // Track fade coroutine to cancel


    // ============================
    // RAG Settings
    // ============================
    [Header("RAG Settings")]
    [Tooltip("Enable Retrieval-Augmented Generation. When enabled, the system will retrieve context from Documents based on semantic similarity.")]
    [SerializeField] private bool EnableRAG = false;

    [Tooltip("If RAG subsystem completed the initialization of chunks and documents this will turn true.")]
    [SerializeField] public bool RAGReady = false;

    [Tooltip("Embedding model to use for vectorization (e.g., nomic-embed-text, mxbai-embed-large). Make sure it is pulled in Ollama.")]
    [SerializeField] private string EmbedModel = "nomic-embed-text";

    [Tooltip("Phrases to search for when extracting exhibit/topic keywords from the visitor prompt. The first match will be used.")]
    [SerializeField] private string[] TopicKeywords = new string[]
    {
        "artwork / exhibit title:",
        "looking at"
    };

    [Tooltip("Documents to index into the local in-memory knowledge base.")]
    [SerializeField] private TextAsset[] Documents;

    [Tooltip("How many top chunks/documents to include in the prompt.")]
    [SerializeField] private int TopK = 3;

    [Tooltip("If you enable chunking the documents will be split into smaller parts. If turned off each document will be a whole chunk. (Do not turn off for large documents!)")]
    [SerializeField] private bool UseChunking = false;

    [Tooltip("Max characters per chunk when pre-processing documents (approximate).")]
    [SerializeField] private int ChunkCharLimit = 1500;

    [Tooltip("Header text prepended to retrieved context when EnableRAG = true.")]
    [TextArea(2,7)]
    [SerializeField] private string RagContextHeader = "Relevant Context:\n";

    // In-memory vector store
    private readonly List<string> _docTexts = new List<string>();
    private readonly List<float[]> _docVectors = new List<float[]>();
    private bool _ragReady = false;
    // ============================


    void Start()
    {
        // If RAG is enabled, build the local DB at startup
        if (EnableRAG)
            StartCoroutine(BuildKnowledgeBase());

        if (!string.IsNullOrWhiteSpace(InitialPromt))
        {
            awaitingAnswer = true;
            StartCoroutine(SendInitialPromptToOllama(InitialPromt));
        }
    }

    IEnumerator SendInitialPromptToOllama(string contextPrompt)
    {
        string jsonPayload = "{\"model\":\"" + OllamaModelName + "\",\"prompt\":\"" + EscapeForJson(contextPrompt) + "\"}";

        UnityWebRequest request = new UnityWebRequest("http://localhost:11434/api/generate", "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");

        yield return request.SendWebRequest();
        
        if (EnableConsoleLog)
            Debug.Log("Ollama raw response: " + request.downloadHandler.text);

        if (request.result != UnityWebRequest.Result.Success)
        {
            if(EnableConsoleLog)
                Debug.LogError("Ollama InitialPrompt Error: " + request.responseCode + " | " + request.error);
            awaitingAnswer = false; // reset flag on error
            yield break;
        }

        string response = request.downloadHandler.text;
        string[] chunks = response.Split('\n');
        StringBuilder fullResponse = new StringBuilder();

        foreach (string chunk in chunks)
        {
            if (string.IsNullOrWhiteSpace(chunk)) continue;
            var json = JsonUtility.FromJson<Chunk>(chunk);
            if (json != null && json.response != null)
                fullResponse.Append(json.response);
        }

        if (EnableConsoleLog)
            Debug.Log("InitialPrompt sent to Ollama: " + fullResponse.ToString());

        awaitingAnswer = false;  // Reseting the awaitingAnswer flag inside the couroutine because it runs asynchronously.
        // Do NOT assign to LLMReply, do NOT call subtitles, do NOT call TTS
    }


    // Call this function to send the visitor's prompt to Ollama
    public void SendToOllama(string VisitorPromt)
    {
        // Append the extra prompt text if it exists
        if (!string.IsNullOrWhiteSpace(ExtraPromptText))
        {
            VisitorPromt += "\n" + ExtraPromptText;
        }

        awaitingAnswer = true;  // This becomes true because the Coroutine will be called and user will be awaiting a reply.

        if (EnableRAG)
        {
            // RAG branch (manual, no external package fix)
            StartCoroutine(SendPromptToOllama_WithRAG(VisitorPromt));
        }
        else
        {
            // Normal path (No RAG)
            StartCoroutine(SendPromptToOllama(VisitorPromt));
        }
    }

    // Coroutine to send the prompt to Ollama and handle the streamed response
    IEnumerator SendPromptToOllama(string VisitorPromt)
    {
        string jsonPayload = "{\"model\":\"" + OllamaModelName + "\",\"prompt\":\"" + EscapeForJson(VisitorPromt) + "\",\"num_predict\":" + maxReplyTokens + ",\"stream\":false}";

        UnityWebRequest request = new UnityWebRequest("http://localhost:11434/api/generate", "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");

        yield return request.SendWebRequest();

        if (EnableConsoleLog)
            Debug.Log("Ollama raw response: " + request.downloadHandler.text);

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Ollama Error: " + request.responseCode + " | " + request.error);
            awaitingAnswer = false;
            yield break;
        }

        string response = request.downloadHandler.text;

        // Split each JSON chunk (newline-delimited)
        string[] chunks = response.Split('\n');
        StringBuilder fullResponse = new StringBuilder();

        foreach (string chunk in chunks)
        {
            if (string.IsNullOrWhiteSpace(chunk)) continue;

            // Each chunk is a mini JSON object
            var json = JsonUtility.FromJson<Chunk>(chunk);
            if (json != null && json.response != null)
                fullResponse.Append(json.response);
        }

        // Handle reply is used in order to make sure the settings (bools etc) are handled by both RAG and basic appraoches
        HandleReply(fullResponse.ToString());

    }


    // ======================================
    // MANUAL RAG IMPLEMENTATION (NO external pkg)
    // ======================================

    // Build vectors for Documents at startup
    private IEnumerator BuildKnowledgeBase()
    {
        _ragReady = false;
        _docTexts.Clear();
        _docVectors.Clear();

        if (Documents != null)
        {
            foreach (var doc in Documents)
            {
                if (doc == null || string.IsNullOrEmpty(doc.text)) continue;

                if (UseChunking)
                {
                    // Break large docs into smaller chunks
                    foreach (var chunk in ChunkText(doc.text, ChunkCharLimit))
                    {
                        _docTexts.Add(chunk);
                    }
                }
                else
                {
                    // Treat each document as one chunk
                    _docTexts.Add(doc.text);
                }
            }
        }

        if (_docTexts.Count == 0)
        {
            if (EnableConsoleLog)
                Debug.LogWarning("RAG enabled but no documents were provided or they were empty.");

            _ragReady = true; // allow flow; it will just not add context
            yield break;
        }

        // Get embeddings for each chunk
        for (int i = 0; i < _docTexts.Count; i++)
        {
            yield return StartCoroutine(GetEmbeddingCoroutine(EmbedModel, _docTexts[i], (ok, vec) =>
            {
                if (ok && vec != null) _docVectors.Add(vec);
                else _docVectors.Add(new float[0]); // keep indices aligned
            }));
        }

        if (EnableConsoleLog)
            Debug.Log($"RAG: Indexed {_docTexts.Count} chunks.");
        else if(EnableConsoleLog  && UseChunking)
            Debug.Log($"RAG: Loaded {_docTexts.Count} text entries from {Documents.Length} document(s) (Chunking: {UseChunking})");

        // If all documents / chunks got indexed let the system know everything is ready.
        RAGReady = true;
            
        _ragReady = true;
    }

    // RAG query path
    private IEnumerator SendPromptToOllama_WithRAG(string userPrompt)
    {
        if (!_ragReady || _docVectors.Count == 0)
        {
            if (EnableConsoleLog) Debug.LogWarning("RAG is enabled but the KB is not ready or empty. Falling back to normal path.");
            StartCoroutine(SendPromptToOllama(userPrompt));
            yield break;
        }

        // STEP 1: Extract exhibit/topic keywords
        string searchTerm = ExtractTopicFromPrompt(userPrompt);
        if (EnableConsoleLog)
            Debug.Log($"RAG Focus term: {searchTerm}");

        // STEP 2: Embed the query
        float[] queryVector = null;
        yield return StartCoroutine(GetEmbeddingCoroutine(EmbedModel, searchTerm, (ok, vec) => { queryVector = vec; }));

        if (queryVector == null || queryVector.Length == 0)
        {
            if (EnableConsoleLog) Debug.LogWarning("RAG: Failed to get query embedding; fallback.");
            StartCoroutine(SendPromptToOllama(userPrompt));
            yield break;
        }

        // STEP 3: Similarity search
        List<(int idx, float score)> scored = new List<(int, float)>(_docVectors.Count);
        for (int i = 0; i < _docVectors.Count; i++)
        {
            if (_docVectors[i] == null || _docVectors[i].Length == 0) continue;
            float score = CosineSimilarity(queryVector, _docVectors[i]);
            scored.Add((i, score));
        }
        scored.Sort((a, b) => b.score.CompareTo(a.score));

        // 3) Build context string from top-K chunks
        int take = Mathf.Clamp(TopK, 1, scored.Count);
        StringBuilder ctx = new StringBuilder();
        ctx.Append(RagContextHeader);
        for (int i = 0; i < take; i++)
        {
            int idx = scored[i].idx;
            if (_docVectors[idx] == null || _docVectors[idx].Length == 0) continue;
            ctx.AppendLine(_docTexts[idx].Trim());
            ctx.AppendLine();
        }

        // STEP 4: Combine context + full user prompt + Augment prompt and call same /api/generate
        string augmentedPrompt = userPrompt + "\n\n" + ctx.ToString().Trim();

        // Small enhancement, repeat visitor prompt at the end:
        augmentedPrompt = augmentedPrompt + "Now please answer the following directly to the visitor: " + userPrompt;

        if (EnableConsoleLog)
            Debug.Log("Final augmented prompt (with RAG): " + augmentedPrompt);

        string jsonPayload = "{\"model\":\"" + OllamaModelName + "\",\"prompt\":\"" + EscapeForJson(augmentedPrompt) + "\",\"num_predict\":" + maxReplyTokens + ",\"stream\":false}";

        UnityWebRequest request = new UnityWebRequest("http://localhost:11434/api/generate", "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Ollama Error (RAG path): " + request.responseCode + " | " + request.error);
            awaitingAnswer = false;
            yield break;
        }

        // Split each JSON chunk (newline-delimited)
        string response = request.downloadHandler.text;

        string[] chunks = response.Split('\n');
        StringBuilder fullResponse = new StringBuilder();
        foreach (string chunk in chunks)
        {
            if (string.IsNullOrWhiteSpace(chunk)) continue;
            var json = JsonUtility.FromJson<Chunk>(chunk);
            if (json != null && json.response != null)
                fullResponse.Append(json.response);
        }

        // Handle reply is used in order to make sure the settings (bools etc) are handled by both RAG and basic appraoches
        HandleReply(fullResponse.ToString());

    }

    // --- Embedding request helper (Ollama /api/embeddings) ---
    private IEnumerator GetEmbeddingCoroutine(string embedModel, string text, System.Action<bool, float[]> onDone)
    {
        // Build JSON payload: { "model": "...", "prompt": "..." }
        string payload = "{\"model\":\"" + embedModel + "\",\"prompt\":\"" + EscapeForJson(text) + "\"}";
        UnityWebRequest req = new UnityWebRequest("http://localhost:11434/api/embeddings", "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(payload);
        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
        {
            if(EnableConsoleLog)
                Debug.LogError("Embeddings Error: " + req.responseCode + " | " + req.error);
            onDone?.Invoke(false, null);
            yield break;
        }

        // Response example: { "embedding": [float, float, ...] }
        string resp = req.downloadHandler.text;
        var emb = JsonUtility.FromJson<EmbeddingResponse>(resp);
        if (emb != null && emb.embedding != null && emb.embedding.Length > 0)
        {
            onDone?.Invoke(true, emb.embedding);
        }
        else
        {
            onDone?.Invoke(false, null);
        }
    }

    // --- Simple cosine similarity (inspired by the ollama-unity package) ---
    private float CosineSimilarity(float[] a, float[] b)
    {
        if (a == null || b == null || a.Length == 0 || b.Length == 0 || a.Length != b.Length) return -1f;
        double dot = 0, na = 0, nb = 0;
        for (int i = 0; i < a.Length; i++)
        {
            double va = a[i];
            double vb = b[i];
            dot += va * vb;
            na += va * va;
            nb += vb * vb;
        }
        if (na == 0 || nb == 0) return -1f;
        return (float)(dot / (System.Math.Sqrt(na) * System.Math.Sqrt(nb)));
    }

    // --- Chunk large documents into ~ChunkCharLimit characters per chunk (very rough) ---
    private IEnumerable<string> ChunkText(string text, int approxChars)
    {
        if (string.IsNullOrEmpty(text))
        {
            yield break;
        }

        approxChars = Mathf.Max(256, approxChars);

        int start = 0;
        while (start < text.Length)
        {
            int length = Mathf.Min(approxChars, text.Length - start);
            int end = start + length;

            // try to break at a sentence boundary within the window
            int lastBreak = text.LastIndexOfAny(new char[] { '.', '!', '?', '\n' }, Mathf.Min(end, text.Length - 1));
            if (lastBreak > start && lastBreak - start < approxChars + 400) // small tolerance
            {
                end = lastBreak + 1;
            }

            string chunk = text.Substring(start, end - start).Trim();
            if (!string.IsNullOrEmpty(chunk))
                yield return chunk;

            start = end;
        }
    }

    // --- JSON escaping for prompts ---
    private string EscapeForJson(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";

        StringBuilder sb = new StringBuilder(s.Length + 10);
        foreach (char c in s)
        {
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case '"': sb.Append("\\\""); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                case '\b': sb.Append("\\b"); break;
                case '\f': sb.Append("\\f"); break;
                default:
                    // Escape any other control characters under ASCII 32
                    if (c < 32)
                        sb.Append("\\u" + ((int)c).ToString("x4"));
                    else
                        sb.Append(c);
                    break;
            }
        }
        return sb.ToString();
    }

    // --- Search Term Extractor ---
    // Very basic heuristic to extract exhibit/topic title keywords
    private string ExtractTopicFromPrompt(string prompt)
    {
        if (string.IsNullOrEmpty(prompt))
            return "unknown";

        string lowerPrompt = prompt.ToLower();

        foreach (string keyword in TopicKeywords)
        {
            if (string.IsNullOrEmpty(keyword)) continue;

            string lowerKeyword = keyword.ToLower();
            int idx = lowerPrompt.IndexOf(lowerKeyword);
            if (idx >= 0)
            {
                int start = idx + lowerKeyword.Length;
                string remainder = prompt.Substring(start).Trim();

                // End at sentence, newline, or parenthesis
                int end = remainder.IndexOfAny(new char[] { '.', '\n', ')', '(' });
                if (end > 0)
                    remainder = remainder.Substring(0, end);

                // Cleanup stray punctuation
                remainder = remainder.Replace("\"", "").Replace(")", "").Replace("(", "").Trim();

                if (!string.IsNullOrEmpty(remainder) && remainder.Length < 100)
                    return remainder;
            }
        }

        // Fallback: use first 100 chars if no keyword matched
        return prompt.Length > 100 ? prompt.Substring(0, 100).Trim() : prompt.Trim();
    }


    // ======================================


    // Common reply handler (used by both normal and RAG - This was created later on after splitting normal and RAG approaches)
    void HandleReply(string reply)
    {
        if (EnableConsoleLog)
            Debug.Log("Ollama reply: " + reply);

        // HERE the public variable containing the LLM response as a string is created
        LLMReply = reply;

        // Send over to the parent chat logger script in order to create chat log file
        ChatbotLoggerScript.LogMessage("Museum Guide (AI)", LLMReply);

        // If subtitles are enabled, display and fade the reply
        if (EnableLLMSubtitle && OllamaReplyText != null)
            DisplayReply(LLMReply);

        // If TTS feature is on, say the reply out loud to the visitor
        if(EnableChatTTS && ChatbotTTSScript != null)
            ChatbotTTSScript.Speak(LLMReply);

        awaitingAnswer = false;
    }


    // Display the reply in the UI and start fade-out coroutine based on word count
    void DisplayReply(string reply)
    {
        if (_replyFadeCoroutine != null)
            StopCoroutine(_replyFadeCoroutine);

        OllamaReplyText.text = reply;
        OllamaReplyText.color = new Color(OllamaReplyText.color.r, OllamaReplyText.color.g, OllamaReplyText.color.b, 1f);

        int wordCount = reply.Split(' ').Length;
        float calculatedDelay = wordCount * SecondsPerWord;

        _replyFadeCoroutine = StartCoroutine(FadeReplyAfterDelay(calculatedDelay));
    }

    // Coroutine to fade out the reply text gradually
    IEnumerator FadeReplyAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        float fadeDuration = 1.5f; // Duration of fade effect
        float elapsedTime = 0f;
        Color originalColor = OllamaReplyText.color;

        while (elapsedTime < fadeDuration)
        {
            float alpha = Mathf.Lerp(1f, 0f, elapsedTime / fadeDuration);
            OllamaReplyText.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        // Ensure it's fully transparent at the end
        OllamaReplyText.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0f);
        _replyFadeCoroutine = null;
    }

    // Class to deserialize each streamed JSON chunk from Ollama
    [System.Serializable]
    public class Chunk
    {
        public string response;
        public bool done;
    }

    // /api/embeddings response DTO
    [System.Serializable]
    private class EmbeddingResponse
    {
        public float[] embedding;
    }
}
