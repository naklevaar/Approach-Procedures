using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TutorialFramework.Core;

namespace TutorialFramework.Actions
{
    [Serializable]
    public class AudioAction : TutorialAction
    {
        // ============================================================
        // AUDIO
        // ============================================================

        [Header("Audio Clips")]

        [Tooltip("Add the audio clips in the order you want them to play.")]
        public List<AudioClip> audioClips = new List<AudioClip>();

        [Header("Audio Settings")]

        [Tooltip("If enabled, the next action / Next button will wait until all audio clips finish.")]
        public bool waitForAudioCompletion = true;

        [Tooltip("Audio volume.")]
        [Range(0f, 1f)]
        public float volume = 1f;

        [Tooltip("Loop each individual clip.")]
        public bool loop = false;


        // ============================================================
        // RUNTIME
        // ============================================================

        [NonSerialized]
        private AudioSource runtimeAudioSource;

        [NonSerialized]
        private Coroutine audioCoroutine;

        [NonSerialized]
        private bool isPlaying = false;


        // ============================================================
        // EXECUTE
        // ============================================================

        public override void Execute(
            TutorialContext context,
            Action onComplete)
        {
            StopAudio();

            // --------------------------------------------------------
            // CHECK AUDIO CLIPS
            // --------------------------------------------------------

            if (audioClips == null || audioClips.Count == 0)
            {
                Debug.LogWarning(
                    "[AudioAction] No audio clips assigned."
                );

                onComplete?.Invoke();
                return;
            }


            // --------------------------------------------------------
            // CREATE AUDIO SOURCE
            // --------------------------------------------------------

            CreateAudioSource();


            // --------------------------------------------------------
            // PLAY AUDIO
            // --------------------------------------------------------

            if (waitForAudioCompletion)
            {
                audioCoroutine = AudioCoroutineRunner.Instance.StartCoroutine(
                    PlayAudioSequence(onComplete)
                );
            }
            else
            {
                audioCoroutine = AudioCoroutineRunner.Instance.StartCoroutine(
                    PlayAudioSequence(null)
                );

                // Immediately allow the tutorial to continue
                onComplete?.Invoke();
            }
        }


        // ============================================================
        // CREATE AUDIO SOURCE
        // ============================================================

        private void CreateAudioSource()
        {
            if (runtimeAudioSource != null)
                return;


            GameObject audioObject = new GameObject(
                "Tutorial Audio Source"
            );

            runtimeAudioSource = audioObject.AddComponent<AudioSource>();

            runtimeAudioSource.playOnAwake = false;
            runtimeAudioSource.loop = false;
            runtimeAudioSource.volume = volume;
            runtimeAudioSource.spatialBlend = 0f;


            UnityEngine.Object.DontDestroyOnLoad(audioObject);
        }


        // ============================================================
        // PLAY AUDIO SEQUENCE
        // ============================================================

        private IEnumerator PlayAudioSequence(Action onComplete)
        {
            isPlaying = true;


            for (int i = 0; i < audioClips.Count; i++)
            {
                AudioClip clip = audioClips[i];

                if (clip == null)
                    continue;


                // ----------------------------------------------------
                // MAKE SURE AUDIO SOURCE EXISTS
                // ----------------------------------------------------

                if (runtimeAudioSource == null)
                    CreateAudioSource();


                runtimeAudioSource.volume = volume;
                runtimeAudioSource.loop = loop;
                runtimeAudioSource.clip = clip;

                runtimeAudioSource.Play();


                // ----------------------------------------------------
                // WAIT FOR CURRENT CLIP
                // ----------------------------------------------------

                if (loop)
                {
                    yield return new WaitUntil(
                        () =>
                            runtimeAudioSource == null ||
                            !isPlaying
                    );
                }
                else
                {
                    yield return new WaitUntil(
                        () =>
                            runtimeAudioSource == null ||
                            !runtimeAudioSource.isPlaying
                    );
                }


                // ----------------------------------------------------
                // STOP IF ACTION WAS RESET
                // ----------------------------------------------------

                if (!isPlaying)
                {
                    yield break;
                }
            }


            // --------------------------------------------------------
            // ALL AUDIO FINISHED
            // --------------------------------------------------------

            isPlaying = false;

            if (runtimeAudioSource != null)
            {
                runtimeAudioSource.Stop();
                runtimeAudioSource.clip = null;
            }


            // --------------------------------------------------------
            // COMPLETE ACTION
            // --------------------------------------------------------

            onComplete?.Invoke();
        }


        // ============================================================
        // RESET ACTION
        // ============================================================

        public override void ResetAction(
            TutorialContext context)
        {
            StopAudio();
        }


        // ============================================================
        // FAST FORWARD
        // ============================================================

        public override void FastForward(
            TutorialContext context)
        {
            StopAudio();
        }


        // ============================================================
        // STOP AUDIO
        // ============================================================

        private void StopAudio()
        {
            isPlaying = false;


            if (runtimeAudioSource != null)
            {
                runtimeAudioSource.Stop();
                runtimeAudioSource.clip = null;
            }


            if (audioCoroutine != null &&
                AudioCoroutineRunner.Instance != null)
            {
                AudioCoroutineRunner.Instance.StopCoroutine(
                    audioCoroutine
                );

                audioCoroutine = null;
            }
        }
    }


    // ================================================================
    // RUNTIME COROUTINE RUNNER
    // ================================================================

    public class AudioCoroutineRunner : MonoBehaviour
    {
        private static AudioCoroutineRunner instance;

        public static AudioCoroutineRunner Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject runnerObject =
                        new GameObject("Audio Action Coroutine Runner");

                    instance =
                        runnerObject.AddComponent<AudioCoroutineRunner>();

                    UnityEngine.Object.DontDestroyOnLoad(
                        runnerObject
                    );
                }

                return instance;
            }
        }
    }
}

