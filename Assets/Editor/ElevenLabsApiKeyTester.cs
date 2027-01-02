using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

public sealed class ElevenLabsApiKeyTester : EditorWindow
{
    private const string ApiBaseUrl = "https://api.elevenlabs.io/v1";
    private const string ModelId = "eleven_multilingual_v2";
    private const string Mp3OutputFormat = "mp3_44100_128";
    private const string WavOutputFormat = "pcm_24000";
    private const int WavSampleRate = 24000;
    private const int RequestTimeoutSeconds = 60;
    private const int MaxResponseCharacters = 4000;

    [SerializeField] private string apiKey = string.Empty;
    [SerializeField] private string voiceId = string.Empty;
    [SerializeField, Range(0.7f, 1.2f)] private float speechSpeed = 0.87f;
    [SerializeField, TextArea(4, 10)]
    private string textToSpeak =
        "Hello! This is a test of ElevenLabs text to speech in Unity.";

    private string statusMessage = "Enter your API key, Voice ID, and text.";
    private string responseDetails = string.Empty;
    private MessageType statusType = MessageType.Info;

    private UnityWebRequest request;
    private UnityWebRequestAsyncOperation operation;
    private bool isRequestRunning;
    private RequestPurpose requestPurpose;

    private byte[] generatedMp3Bytes;
    private byte[] generatedWavBytes;
    private AudioClip previewClip;
    private AudioSource previewAudioSource;
    private GameObject previewAudioObject;
    private UnityWebRequest previewLoadRequest;
    private UnityWebRequestAsyncOperation previewLoadOperation;
    private string temporaryPreviewPath;

    private enum RequestPurpose
    {
        None,
        TestApiKey,
        GenerateMp3,
        GenerateWav
    }

    [MenuItem("Tools/ElevenLabs/API Key Tester")]
    private static void OpenWindow()
    {
        ElevenLabsApiKeyTester window =
            GetWindow<ElevenLabsApiKeyTester>("ElevenLabs Tester");

        window.minSize = new Vector2(480f, 520f);
        window.Show();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField("ElevenLabs API Tester", EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "Generate MP3 or WAV speech independently. Speech generation uses ElevenLabs credits.",
            MessageType.Info);

        EditorGUILayout.Space(8f);

        using (new EditorGUI.DisabledScope(isRequestRunning))
        {
            apiKey = EditorGUILayout.PasswordField("API Key", apiKey);
            voiceId = EditorGUILayout.TextField("Voice ID", voiceId);
            speechSpeed = EditorGUILayout.Slider("Speech Speed", speechSpeed, 0.7f, 1.2f);

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Text to Speak");
            textToSpeak = EditorGUILayout.TextArea(textToSpeak, GUILayout.MinHeight(90f));

            EditorGUILayout.Space(8f);

            if (GUILayout.Button("Test API Key", GUILayout.Height(28f)))
                TestApiKey();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Generate MP3", GUILayout.Height(34f)))
                    GenerateSpeech(RequestPurpose.GenerateMp3);

                if (GUILayout.Button("Generate WAV", GUILayout.Height(34f)))
                    GenerateSpeech(RequestPurpose.GenerateWav);
            }
        }

        EditorGUILayout.Space(4f);
        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUI.DisabledScope(generatedMp3Bytes == null || generatedMp3Bytes.Length == 0))
            {
                if (GUILayout.Button("Save MP3"))
                    SaveAudioFile(generatedMp3Bytes, "mp3", "ElevenLabsSpeech");
            }

            using (new EditorGUI.DisabledScope(generatedWavBytes == null || generatedWavBytes.Length == 0))
            {
                if (GUILayout.Button("Save WAV"))
                    SaveAudioFile(generatedWavBytes, "wav", "ElevenLabsSpeech");
            }
        }

        if (GUILayout.Button("Stop Preview"))
            StopPreview();

        using (new EditorGUI.DisabledScope(isRequestRunning))
        {
            if (GUILayout.Button("Clear API Key"))
            {
                apiKey = string.Empty;
                SetResult("API key cleared.", "The key is not saved by this tool.", MessageType.Info);
            }
        }

        if (isRequestRunning || previewLoadOperation != null)
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField(isRequestRunning
                ? "Waiting for ElevenLabs..."
                : "Preparing audio preview...");
        }

        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField("Result", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(statusMessage, statusType);

        if (!string.IsNullOrEmpty(responseDetails))
        {
            EditorGUILayout.LabelField("Details", EditorStyles.boldLabel);
            EditorGUILayout.SelectableLabel(
                responseDetails,
                EditorStyles.wordWrappedLabel,
                GUILayout.MinHeight(45f));
        }
    }

    private void TestApiKey()
    {
        if (!ValidateApiKey())
            return;

        StartRequest(UnityWebRequest.Get(ApiBaseUrl + "/user"), RequestPurpose.TestApiKey);
    }

    private void GenerateSpeech(RequestPurpose format)
    {
        if (!ValidateApiKey())
            return;

        if (string.IsNullOrWhiteSpace(voiceId))
        {
            SetResult("VOICE ID MISSING", "Enter the Voice ID from your ElevenLabs voice details.",
                MessageType.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(textToSpeak))
        {
            SetResult("TEXT MISSING", "Enter the text you want ElevenLabs to speak.",
                MessageType.Warning);
            return;
        }

        StopPreview();

        if (format == RequestPurpose.GenerateMp3)
            generatedMp3Bytes = null;
        else
            generatedWavBytes = null;

        string outputFormat = format == RequestPurpose.GenerateMp3
            ? Mp3OutputFormat
            : WavOutputFormat;

        string escapedVoiceId = UnityWebRequest.EscapeURL(voiceId.Trim());
        string url = ApiBaseUrl + "/text-to-speech/" + escapedVoiceId +
                     "?output_format=" + outputFormat;

        string json = BuildSpeechRequestJson(textToSpeak, speechSpeed);

        UnityWebRequest speechRequest = new UnityWebRequest(url, "POST");
        speechRequest.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        speechRequest.downloadHandler = new DownloadHandlerBuffer();
        speechRequest.SetRequestHeader("Content-Type", "application/json");
        speechRequest.timeout = RequestTimeoutSeconds;

        StartRequest(speechRequest, format);
    }

    private static string BuildSpeechRequestJson(string text, float speed)
    {
        return "{\"text\":\"" + EscapeJsonString(text) +
               "\",\"model_id\":\"" + ModelId +
               "\",\"voice_settings\":{\"stability\":0.5," +
               "\"similarity_boost\":0.75,\"speed\":" +
               speed.ToString(CultureInfo.InvariantCulture) + "}}";
    }

    private static string EscapeJsonString(string value)
    {
        StringBuilder builder = new StringBuilder(value.Length + 16);

        foreach (char character in value)
        {
            switch (character)
            {
                case '"': builder.Append("\\\""); break;
                case '\\': builder.Append("\\\\"); break;
                case '\b': builder.Append("\\b"); break;
                case '\f': builder.Append("\\f"); break;
                case '\n': builder.Append("\\n"); break;
                case '\r': builder.Append("\\r"); break;
                case '\t': builder.Append("\\t"); break;
                default:
                    if (character < 0x20)
                        builder.Append("\\u").Append(((int)character).ToString("x4"));
                    else
                        builder.Append(character);
                    break;
            }
        }

        return builder.ToString();
    }

    private bool ValidateApiKey()
    {
        if (isRequestRunning)
            return false;

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            SetResult("API KEY MISSING", "Enter your ElevenLabs API key.", MessageType.Warning);
            return false;
        }

        return true;
    }

    private void StartRequest(UnityWebRequest newRequest, RequestPurpose purpose)
    {
        DisposeRequest();

        try
        {
            request = newRequest;
            request.SetRequestHeader("xi-api-key", apiKey.Trim());
            request.timeout = RequestTimeoutSeconds;

            operation = request.SendWebRequest();
            requestPurpose = purpose;
            isRequestRunning = true;

            statusMessage = purpose == RequestPurpose.TestApiKey
                ? "Checking API key..."
                : purpose == RequestPurpose.GenerateMp3
                    ? "Generating MP3..."
                    : "Generating WAV...";

            responseDetails = string.Empty;
            statusType = MessageType.Info;

            EditorApplication.update -= PollRequest;
            EditorApplication.update += PollRequest;
            Repaint();
        }
        catch (Exception exception)
        {
            newRequest.Dispose();
            FinishRequest("UNABLE TO START REQUEST", exception.Message, MessageType.Error);
        }
    }

    private void PollRequest()
    {
        if (this == null)
        {
            EditorApplication.update -= PollRequest;
            return;
        }

        if (request == null || operation == null)
        {
            FinishRequest("REQUEST FAILED", "The request was not initialized correctly.",
                MessageType.Error);
            return;
        }

        if (!operation.isDone)
            return;

        long statusCode = request.responseCode;
        string responseBody = GetResponseBody();

        if (request.result != UnityWebRequest.Result.Success)
        {
            HandleHttpError(statusCode, responseBody);
            return;
        }

        if (requestPurpose == RequestPurpose.TestApiKey)
        {
            FinishRequest(
                "API KEY ACCEPTED",
                "HTTP " + statusCode +
                " - ElevenLabs accepted the API key for the user-information endpoint.\n\n" +
                "Response body:\n" + FormatResponseBody(responseBody),
                MessageType.Info);
            return;
        }

        byte[] audioBytes = request.downloadHandler.data;
        if (audioBytes == null || audioBytes.Length == 0)
        {
            FinishRequest("NO AUDIO RECEIVED",
                "The request succeeded, but the response did not contain audio.",
                MessageType.Error);
            return;
        }

        try
        {
            if (requestPurpose == RequestPurpose.GenerateMp3)
            {
                generatedMp3Bytes = (byte[])audioBytes.Clone();
                BeginMp3Preview(generatedMp3Bytes);

                FinishRequest(
                    "MP3 GENERATED",
                    "ElevenLabs returned MP3 audio successfully (HTTP " + statusCode +
                    "). Use Save MP3 to save it inside the Unity project.",
                    MessageType.Info);
            }
            else if (requestPurpose == RequestPurpose.GenerateWav)
            {
                generatedWavBytes = ConvertPcmToWav(audioBytes, WavSampleRate, 1, 16);
                PlayPcmPreview(audioBytes);

                FinishRequest(
                    "WAV GENERATED",
                    "ElevenLabs returned PCM audio and it was packaged as a WAV file (HTTP " +
                    statusCode + "). Use Save WAV to save it inside the Unity project.",
                    MessageType.Info);
            }
        }
        catch (Exception exception)
        {
            FinishRequest("AUDIO PROCESSING FAILED", exception.Message, MessageType.Error);
        }
    }

    private void BeginMp3Preview(byte[] mp3Bytes)
    {
        StopPreview();

        temporaryPreviewPath = Path.Combine(
            Path.GetTempPath(),
            "ElevenLabsPreview_" + Guid.NewGuid().ToString("N") + ".mp3");

        File.WriteAllBytes(temporaryPreviewPath, mp3Bytes);

        previewLoadRequest = UnityWebRequestMultimedia.GetAudioClip(
            new Uri(temporaryPreviewPath).AbsoluteUri, AudioType.MPEG);
        previewLoadRequest.timeout = RequestTimeoutSeconds;
        previewLoadOperation = previewLoadRequest.SendWebRequest();

        EditorApplication.update -= PollPreviewLoad;
        EditorApplication.update += PollPreviewLoad;
    }

    private void PollPreviewLoad()
    {
        if (this == null)
        {
            EditorApplication.update -= PollPreviewLoad;
            return;
        }

        if (previewLoadRequest == null || previewLoadOperation == null)
        {
            EditorApplication.update -= PollPreviewLoad;
            return;
        }

        if (!previewLoadOperation.isDone)
            return;

        EditorApplication.update -= PollPreviewLoad;

        if (previewLoadRequest.result != UnityWebRequest.Result.Success)
        {
            string error = previewLoadRequest.error;
            DisposePreviewLoadRequest();
            CleanupTemporaryPreviewFile();

            SetResult("AUDIO GENERATED; PREVIEW UNAVAILABLE",
                "The file can still be saved. Unity could not decode the MP3 preview: " + error,
                MessageType.Warning);
            return;
        }

        previewClip = DownloadHandlerAudioClip.GetContent(previewLoadRequest);
        DisposePreviewLoadRequest();

        if (previewClip == null)
        {
            CleanupTemporaryPreviewFile();
            SetResult("AUDIO GENERATED; PREVIEW UNAVAILABLE",
                "The file can still be saved, but Unity returned no AudioClip.",
                MessageType.Warning);
            return;
        }

        CreatePreviewAudioSource();
        previewAudioSource.clip = previewClip;
        previewAudioSource.Play();

        CleanupTemporaryPreviewFile();
        Repaint();
    }

    private void PlayPcmPreview(byte[] pcmBytes)
    {
        StopPreview();

        int sampleCount = pcmBytes.Length / 2;
        if (sampleCount <= 0)
            throw new InvalidOperationException("The returned PCM data is empty.");

        float[] samples = new float[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            short sample = (short)(pcmBytes[i * 2] | (pcmBytes[i * 2 + 1] << 8));
            samples[i] = sample / 32768f;
        }

        previewClip = AudioClip.Create("ElevenLabsWavPreview", sampleCount, 1, WavSampleRate, false);
        if (previewClip == null)
            throw new InvalidOperationException("Unity could not create the preview AudioClip.");

        previewClip.SetData(samples, 0);
        CreatePreviewAudioSource();
        previewAudioSource.clip = previewClip;
        previewAudioSource.Play();
    }

    private void CreatePreviewAudioSource()
    {
        previewAudioObject = new GameObject("ElevenLabs Audio Preview");
        previewAudioObject.hideFlags = HideFlags.HideAndDontSave;
        previewAudioSource = previewAudioObject.AddComponent<AudioSource>();
        previewAudioSource.playOnAwake = false;
        previewAudioSource.loop = false;
    }

    private void HandleHttpError(long statusCode, string responseBody)
    {
        string details =
            "HTTP Status: " + statusCode +
            "\nError: " + (request != null ? request.error : "Unknown error") +
            "\n\nResponse body:\n" + FormatResponseBody(responseBody);

        switch (statusCode)
        {
            case 400:
                FinishRequest("BAD REQUEST", details, MessageType.Error);
                break;
            case 401:
                FinishRequest("AUTHENTICATION OR PERMISSION ERROR",
                    details + "\n\nCheck API key validity and endpoint permissions.", MessageType.Error);
                break;
            case 403:
                FinishRequest("ACCESS DENIED",
                    details + "\n\nCheck API key permissions and plan restrictions.", MessageType.Error);
                break;
            case 404:
                FinishRequest("VOICE OR ENDPOINT NOT FOUND",
                    details + "\n\nCheck the Voice ID and endpoint.", MessageType.Error);
                break;
            case 429:
                FinishRequest("RATE LIMIT OR QUOTA ERROR",
                    details + "\n\nCheck account usage, plan limits, and request rate.", MessageType.Warning);
                break;
            default:
                FinishRequest("API REQUEST FAILED", details, MessageType.Error);
                break;
        }
    }

    private void SaveAudioFile(byte[] bytes, string extension, string defaultName)
    {
        if (bytes == null || bytes.Length == 0)
        {
            SetResult("NO AUDIO TO SAVE", "Generate the selected format first.", MessageType.Warning);
            return;
        }

        string assetPath = EditorUtility.SaveFilePanelInProject(
            "Save Generated Speech",
            defaultName,
            extension,
            "Choose where to save the generated " + extension.ToUpperInvariant() +
            " inside this Unity project.",
            "GeneratedAudio");

        if (string.IsNullOrEmpty(assetPath))
            return;

        try
        {
            string fullPath = Path.GetFullPath(assetPath);
            string directory = Path.GetDirectoryName(fullPath);
            if (string.IsNullOrEmpty(directory))
                throw new IOException("Could not determine the selected output folder.");

            Directory.CreateDirectory(directory);
            File.WriteAllBytes(fullPath, bytes);
            AssetDatabase.Refresh();

            SetResult(extension.ToUpperInvariant() + " SAVED",
                "Saved file:\n" + assetPath, MessageType.Info);

            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath));
        }
        catch (Exception exception)
        {
            SetResult("SAVE FAILED", exception.Message, MessageType.Error);
        }
    }

    private static byte[] ConvertPcmToWav(byte[] pcmData, int sampleRate, short channels, short bitsPerSample)
    {
        int bytesPerSample = bitsPerSample / 8;
        int blockAlign = channels * bytesPerSample;
        int byteRate = sampleRate * blockAlign;
        int dataLength = pcmData.Length - (pcmData.Length % blockAlign);

        using (MemoryStream stream = new MemoryStream(44 + dataLength))
        using (BinaryWriter writer = new BinaryWriter(stream))
        {
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataLength);
            writer.Write(Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write(channels);
            writer.Write(sampleRate);
            writer.Write(byteRate);
            writer.Write((short)blockAlign);
            writer.Write(bitsPerSample);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(dataLength);
            writer.Write(pcmData, 0, dataLength);
            writer.Flush();
            return stream.ToArray();
        }
    }

    private void StopPreview()
    {
        if (previewAudioSource != null)
            previewAudioSource.Stop();

        if (previewAudioObject != null)
        {
            if (Application.isPlaying)
                Destroy(previewAudioObject);
            else
                DestroyImmediate(previewAudioObject);
        }

        if (previewClip != null)
        {
            if (Application.isPlaying)
                Destroy(previewClip);
            else
                DestroyImmediate(previewClip);
        }

        previewAudioSource = null;
        previewAudioObject = null;
        previewClip = null;

        EditorApplication.update -= PollPreviewLoad;
        DisposePreviewLoadRequest();
        CleanupTemporaryPreviewFile();
    }

    private void DisposePreviewLoadRequest()
    {
        if (previewLoadRequest != null)
        {
            previewLoadRequest.Dispose();
            previewLoadRequest = null;
        }

        previewLoadOperation = null;
    }

    private void CleanupTemporaryPreviewFile()
    {
        if (string.IsNullOrEmpty(temporaryPreviewPath))
            return;

        try
        {
            if (File.Exists(temporaryPreviewPath))
                File.Delete(temporaryPreviewPath);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Could not remove temporary ElevenLabs preview file: " + exception.Message);
        }

        temporaryPreviewPath = null;
    }

    private string GetResponseBody()
    {
        if (request == null || request.downloadHandler == null)
            return string.Empty;

        if ((requestPurpose == RequestPurpose.GenerateMp3 ||
             requestPurpose == RequestPurpose.GenerateWav) &&
            request.result == UnityWebRequest.Result.Success)
            return string.Empty;

        return request.downloadHandler.text;
    }

    private static string FormatResponseBody(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return "(No response body returned.)";

        if (body.Length > MaxResponseCharacters)
            return body.Substring(0, MaxResponseCharacters) + "\n...[truncated]";

        return body;
    }

    private void SetResult(string message, string details, MessageType type)
    {
        statusMessage = message;
        responseDetails = details;
        statusType = type;
        Repaint();
    }

    private void FinishRequest(string message, string details, MessageType type)
    {
        EditorApplication.update -= PollRequest;
        isRequestRunning = false;
        requestPurpose = RequestPurpose.None;

        statusMessage = message;
        responseDetails = details;
        statusType = type;

        DisposeRequest();
        Repaint();
    }

    private void DisposeRequest()
    {
        if (request != null)
        {
            request.Dispose();
            request = null;
        }

        operation = null;
    }

    private void OnDisable()
    {
        EditorApplication.update -= PollRequest;
        isRequestRunning = false;
        DisposeRequest();
        StopPreview();
        apiKey = string.Empty;
    }
}
