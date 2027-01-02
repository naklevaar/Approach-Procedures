
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class TypewriterEffect : MonoBehaviour
{
    [Header("Text")]
    public TMP_Text text;

    [TextArea]
    public string message = "WELCOME TO DEPARTURE PROCEDURES — VIRTUAL LAB";

    [Header("Settings")]
    public float typingSpeed = 0.1f;

    [Header("Control")]
    public bool playOnEnable = false;

    [Header("Events")]
    public UnityEvent onTextFinished;

    private Coroutine typingCoroutine;

    private void OnEnable()
    {
        if (playOnEnable)
        {
            Play();
        }
    }

    // Call this from anywhere
    public void Play()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
        }

        typingCoroutine = StartCoroutine(TypeText());
    }

    // Call this if you want to stop the effect
    public void Stop()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }
    }

    // Show the complete text immediately
    public void ShowFullText()
    {
        Stop();
        text.text = message;
    }

    // Clear the text
    public void ClearText()
    {
        Stop();
        text.text = "";
    }

    private IEnumerator TypeText()
    {
        text.text = "";

        foreach (char letter in message)
        {
            text.text += letter;
            yield return new WaitForSeconds(typingSpeed);
        }

        typingCoroutine = null;

        // Event called after typing is completely finished
        onTextFinished?.Invoke();
    }
}
