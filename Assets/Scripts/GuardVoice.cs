using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Collections;
using System.IO;
using System.Text;
using TMPro;

[RequireComponent(typeof(AudioSource))]
public class GuardVoice : MonoBehaviour
{
    public string voiceId = "";
    public string ollamaModel = "llama3.2";
    public string ttsModel = "eleven_flash_v2_5";
    public Transform[] landmarks; // empty game objects to determine the obstacles the thief can hide at
    public TMP_Text subtitle; // text of what the guard is saying
    public float cooldown = 8f;
    public bool useVoice = true;

    private AudioSource audioSource;
    private string apiKey;
    private float nextSpotted;
    private float nextLost;
    private bool busy;

    [Serializable] private class OllamaRequest { public string model; public string prompt; public bool stream; }
    [Serializable] private class OllamaReply { public string response; }
    [Serializable] private class TtsRequest { public string text; public string model_id; }

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (subtitle != null) subtitle.text = "";

        // we look for the api key outside Assets, in a file that Git ignores
        string keyPath = Path.Combine(Application.dataPath, "..", "elevenlabs_key.txt");
        if (File.Exists(keyPath)) apiKey = File.ReadAllText(keyPath).Trim();
        else Debug.LogWarning("elevenlabs_key not found: lines will be text only");
    }

    public void Say(bool spotted, Vector3 thiefPosition)
    {
        float next = spotted ? nextSpotted : nextLost;
        if (busy || audioSource.isPlaying || Time.time < next) return;

        if (spotted) nextSpotted = Time.time + cooldown;
        else nextLost = Time.time + cooldown;

        StartCoroutine(Speak(spotted, NearestLandmark(thiefPosition)));

    }

    private string NearestLandmark(Vector3 position)
    {
        string nearest = "the camp";
        float best = float.MaxValue;
        foreach (Transform mark in landmarks)
        {
            float distance = Vector3.Distance(mark.position, position);
            if (distance < best) { best = distance; nearest = mark.name; }
        }
        return nearest;
    }

    private IEnumerator Speak(bool spotted, string place)
    {
        busy = true;
        string situation = spotted
            ? $"You have just spotted a thief near {place}."
            : $"You were chasing a thief and have just lost sight of them near {place}.";

        string line = spotted ? $"Thief by {place}!" : $"I lost him near {place}!"; // fallback in case of any error

        var ask = new OllamaRequest
        {
            model = ollamaModel,
            stream = false,
            prompt = "You are a camp guard in a video game. " + situation +
                     " Shout one short line of at most 10 words that mentions the place. " +
                     "Reply with the line only, no quotes."
        };

        using (UnityWebRequest request = PostJson("http://localhost:11434/api/generate", JsonUtility.ToJson(ask)))
        {
            request.timeout = 20;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string reply = JsonUtility.FromJson<OllamaReply>(request.downloadHandler.text).response;
                reply = reply.Trim().Split('\n')[0].Trim('"', ' ');
                if (reply.Length > 0 && reply.Length <= 90) line = reply;
            }
            else Debug.LogWarning("Ollama: " + request.error);
        }

        if (useVoice && !string.IsNullOrEmpty(apiKey) && !string.IsNullOrEmpty(voiceId))
        {
            string url = "https://api.elevenlabs.io/v1/text-to-speech/" + voiceId;
            var body = new TtsRequest { text = line, model_id = ttsModel };

            using (UnityWebRequest request = PostJson(url, JsonUtility.ToJson(body)))
            {
                request.SetRequestHeader("xi-api-key", apiKey);
                request.downloadHandler = new DownloadHandlerAudioClip(url, AudioType.MPEG);
                request.timeout = 20;
                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    audioSource.clip = DownloadHandlerAudioClip.GetContent(request);
                    audioSource.Play();
                }
                else Debug.LogWarning($"ElevenLabs {request.responseCode}: {request.error}");
            }
        }

        Debug.Log($"{name}: {line}");
        if (subtitle != null)
        {
            subtitle.text = line;
            yield return new WaitForSeconds(3f);
            subtitle.text = "";
        }
        busy = false;
    }

    private static UnityWebRequest PostJson(string url, string json)
    {
        var request = new UnityWebRequest(url, "POST");
        request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        return request;
    }

    // to keep the subtitle facing the camera
    private void LateUpdate()
    {
        if (subtitle != null && Camera.main != null)
        {
            subtitle.transform.rotation = Camera.main.transform.rotation;
        }
    }
}
