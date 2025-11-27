using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using System.Diagnostics;
using System.Collections;
using Whisper.Utils;
using UnityEngine;
using System;
using TMPro;


namespace Whisper.Samples
{
    public class WhisperControl : MonoBehaviour
    {
        [Header("Settings")]
        public WhisperManager whisper;
        public MicrophoneRecord microphoneRecord;

        [Header("Controller Mapping")]
        [Tooltip("Button name for tarting/stopping the recording (for letters use only lowercase).")]
        public string KeyboardRecordKey = "m";
        [Tooltip("Input Action for starting/stopping recording (e.g. Oculus A button).")]
        public InputActionProperty VRControllerRecordAction;

        [Header("Text Notification")]
        [Tooltip("Object for notifying the user that recording is in progress.")]
        public TextMeshProUGUI RecordingNotif;

        [Tooltip("Delay in seconds before clearing the recording notification.")]
        public float ClearNotifDelay = 2f;

        [Header("Debug Console Logs")]
        [Tooltip("Enable or disable console logging.")]
        public bool EnableConsoleLog = true;

        [Tooltip("Check if you want to print the individual detected text segments in console log.")]
        public bool streamSegments = false;

        [Tooltip("Check if you want to print the detected language code in the console log.")]
        public bool printLanguage = false;

        [Header("AI Integration")]
        [Tooltip("Point to the Ollama integration script in order to call the model at the end of speech detection.")]
        public OllamaIntegration ollamaIntegrationScript;

        [Tooltip("If this is enabled the chatbot will get informed about the users current gaze.")]
        public bool EnableRichContext = true;

        [Header("Current Visitor Speech")]
        [Tooltip("Stores the final transcribed speech from the visitor.")]
        public string VisitorSpeechBubble;

        [Header("Chatbot Logger")]
        [Tooltip("Point to the chatbot logger script in order to save interaction to the txt log.")]
        public ChatbotLogger ChatbotLoggerScript;
        

        private string _buffer;
        private Coroutine _fadeCoroutine;

        private void Start()
        {
            
        }

        private void Awake()
        {
            whisper.OnNewSegment += OnNewSegment;
            microphoneRecord.OnRecordStop += OnRecordStop;
        }

        private void OnEnable()
        {
            if (VRControllerRecordAction != null)
                VRControllerRecordAction.action.Enable();
        }

        private void OnDisable()
        {
            if (VRControllerRecordAction != null)
                VRControllerRecordAction.action.Disable();
        }


        private void Update()
        {
            // Old VR controller input mechanic
            // // Get VR Device (Oculus Quest) right hand controller
            // var rightHand = XRController.rightHand;
            // // VR Device (Oculus Quest) button map
            // var aButton = rightHand["primaryButton"] as ButtonControl;

            // If there is a predefined keypress and the LLM is not busy let the visitor ask. If not Notify.
            if ((Input.GetKeyDown(KeyboardRecordKey) || VRControllerRecordAction.action.WasPressedThisFrame()) && ollamaIntegrationScript.AwaitingAnswer == false)
            {
                if (!microphoneRecord.IsRecording)
                {
                    if (EnableConsoleLog)
                        UnityEngine.Debug.Log("Recording started...");

                    ResetRecordingText("Recording started...");
                    microphoneRecord.StartRecord();
                }
                else
                {
                    if (EnableConsoleLog)
                        UnityEngine.Debug.Log("Recording stopped...");

                    ResetRecordingText("Recording stopped... Please await AI Guide response.");
                    microphoneRecord.StopRecord();
                    _fadeCoroutine = StartCoroutine(ClearRecordingTextAfterDelay(ClearNotifDelay));
                }
            }
            else if ((Input.GetKeyDown(KeyboardRecordKey) || VRControllerRecordAction.action.WasPressedThisFrame()) && ollamaIntegrationScript.AwaitingAnswer)
            {
                if (EnableConsoleLog)
                        UnityEngine.Debug.Log("LLM is busy try again later!");

                ResetRecordingText("AI chatbot is busy generating a reply. Please wait.");
                _fadeCoroutine = StartCoroutine(ClearRecordingTextAfterDelay(ClearNotifDelay));
            }
        }

        private async void OnRecordStop(AudioChunk recordedAudio)
        {
            _buffer = "";

            var sw = new Stopwatch();
            sw.Start();

            var res = await whisper.GetTextAsync(recordedAudio.Data, recordedAudio.Frequency, recordedAudio.Channels);
            if (res == null)
                return;

            var time = sw.ElapsedMilliseconds;
            var rate = recordedAudio.Length / (time * 0.001f);
            if (EnableConsoleLog)
                UnityEngine.Debug.Log($"Processing time: {time} ms, Speed: {rate:F1}x");

            var text = res.Result;
            if (printLanguage)
                text += $"\nLanguage: {res.Language}";

            if(!EnableRichContext)
            {
                // HERE the final recognized text extracted from speech is being saved in the public variable
                VisitorSpeechBubble = text;
            }
            else
            {
                // CREATE rich data visitor message for the chatbot to have awareness of the visitor current gaze and location
                VisitorSpeechBubble = text + GetRoomContext() + GetGazeContext();
            }

            if (EnableConsoleLog)
                UnityEngine.Debug.Log("Visitor Final Transcription: " + VisitorSpeechBubble);

            // Send over to the parent chat logger script in order to create chat log file
            ChatbotLoggerScript.LogMessage("Visitor", VisitorSpeechBubble);

            // If ollama integration is enabled the recorded promt will be sent to Ollama through this function
            if (ollamaIntegrationScript != null)
                ollamaIntegrationScript.SendToOllama(VisitorSpeechBubble);
        }

        private void OnNewSegment(WhisperSegment segment)
        {
            if (!streamSegments)
                return;

            _buffer += segment.Text;
            UnityEngine.Debug.Log("Partial: " + _buffer);
        }

        private void ResetRecordingText(string newText)
        {
            if (_fadeCoroutine != null)
            {
                StopCoroutine(_fadeCoroutine);
                _fadeCoroutine = null;
            }

            RecordingNotif.color = new Color(RecordingNotif.color.r, RecordingNotif.color.g, RecordingNotif.color.b, 1f);
            RecordingNotif.text = newText;
        }

        IEnumerator ClearRecordingTextAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);

            float fadeDuration = 1.5f;
            float elapsedTime = 0f;
            Color originalColor = RecordingNotif.color;

            while (elapsedTime < fadeDuration)
            {
                float alpha = Mathf.Lerp(1f, 0f, elapsedTime / fadeDuration);
                RecordingNotif.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
                elapsedTime += Time.deltaTime;
                yield return null;
            }

            RecordingNotif.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0f);
            _fadeCoroutine = null;
        }

        private string GetRoomContext()
        {
            {
                if (RoomSense.Instance == null || string.IsNullOrEmpty(RoomSense.Instance.currentRoomName))
                    return "(The visitor is not in a room with exhibitions right now. ";
                else
                    return $"(The visitor is currently at the {RoomSense.Instance.currentRoomName}. ";
            }
        }

        private string GetGazeContext()
        {
            if (GazeSense.Instance == null || string.IsNullOrEmpty(GazeSense.Instance.currentGazedObject))
                return "The visitor is not looking at a certain exhibit or artwork right now.)";
            else
                return $"The visitor is currently looking at the artwork / exhibit title: {GazeSense.Instance.currentGazedObject}.)";
        }
    }
}