using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;

/// <summary>
/// Start screen with a voiced intro. The scene waits on the start screen until the first input,
/// then fades out the start screen elements and plays the intro one segment at a time. Each
/// segment has its own text plane that fades in and out. Any button press skips to the next
/// segment, but only after a minimum time since that segment started. When the last segment
/// ends, the scene named in Next Scene Name is loaded and/or On Finished is invoked.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class IntroSequence : MonoBehaviour
{
    [System.Serializable]
    public class Segment
    {
        [Tooltip("The voice-over for this segment.")]
        public AudioClip voiceClip;

        [Tooltip("The plane (Quad) showing the text image for this segment. Its material needs a transparent shader with a color property.")]
        public Renderer textPlane;

        [Tooltip("Seconds after the segment starts before the text begins to fade in.")]
        public float fadeInDelay = 0.3f;

        [Tooltip("How long the fade in takes, in seconds.")]
        public float fadeInDuration = 0.6f;

        [Tooltip("Seconds after the segment starts when the fade out begins. Use -1 to fade out so it finishes right as the voice clip ends.")]
        public float fadeOutStart = -1f;

        [Tooltip("How long the fade out takes, in seconds.")]
        public float fadeOutDuration = 0.6f;
    }

    [Header("Start screen")]
    [Tooltip("Everything shown on the start screen (title, 'press any button' prompt, ...). These fade out when the first input is read. UI elements, planes, sprites and 3D text are supported.")]
    [SerializeField] private GameObject[] startScreenElements;

    [Tooltip("How long the start screen elements take to fade out.")]
    [SerializeField] private float startScreenFadeDuration = 1f;

    [Tooltip("Invoked when the first input is read and the intro begins (e.g. to change music or particles).")]
    public UnityEvent onIntroStarted;

    [Header("Segments")]
    [SerializeField] private Segment[] segments;

    [Header("Timing")]
    [Tooltip("Pause between the first input and the first segment starting.")]
    [SerializeField] private float startDelay = 1f;

    [Tooltip("A segment cannot be skipped until this many seconds after it started.")]
    [SerializeField] private float minSkipTime = 2f;

    [Tooltip("Pause after a voice clip ends before the next segment starts on its own.")]
    [SerializeField] private float pauseAfterClip = 0.5f;

    [Tooltip("How long the text takes to fade out when a segment ends or is skipped.")]
    [SerializeField] private float skipFadeOutDuration = 0.3f;

    [Header("When finished")]
    [Tooltip("Seconds to wait after the last segment before loading the scene / invoking the event.")]
    [SerializeField] private float finishDelay = 0.5f;

    [Tooltip("Scene to load when the intro ends. Leave empty to only invoke On Finished. The scene must be in the Build Settings.")]
    [SerializeField] private string nextSceneName;

    public UnityEvent onFinished;

    // Color properties checked on a renderer's material, in this order
    private static readonly string[] ColorPropertyNames = { "_BaseColor", "_Color", "_TintColor", "_FaceColor" };

    private AudioSource audioSource;
    private System.IDisposable inputListener;

    private readonly List<FadeTarget> startScreenTargets = new List<FadeTarget>();
    private FadeTarget[] textTargets; // one per segment, same order

    private bool started;       // false while waiting on the start screen
    private int index = -1;     // -1 = started, but still in the start delay
    private float startTimer;
    private float segmentTime;
    private bool inputPressed;
    private bool finished;

    /// <summary>Something that can be faded: a UI element (CanvasGroup) or a renderer's material alpha.</summary>
    private class FadeTarget
    {
        private readonly CanvasGroup group;
        private readonly Renderer renderer;
        private readonly Material material;
        private readonly int colorProperty;
        private readonly bool hasColorProperty;

        public FadeTarget(CanvasGroup group)
        {
            this.group = group;
        }

        public FadeTarget(Renderer renderer)
        {
            this.renderer = renderer;
            material = renderer.material; // a private instance, so targets fade independently

            foreach (string propertyName in ColorPropertyNames)
            {
                int id = Shader.PropertyToID(propertyName);
                if (material.HasProperty(id))
                {
                    colorProperty = id;
                    hasColorProperty = true;
                    break;
                }
            }

            if (!hasColorProperty)
            {
                Debug.LogWarning(
                    $"{renderer.name}: its shader has no color property, so it can't fade (it will just appear and disappear). " +
                    "Use a transparent shader with a color, e.g. URP Unlit or Sprites/Default.", renderer);
            }
        }

        public float Alpha
        {
            get
            {
                if (group != null)
                    return group.alpha;
                if (renderer == null)
                    return 0f;
                if (!hasColorProperty)
                    return renderer.enabled ? 1f : 0f;

                return material.GetColor(colorProperty).a;
            }
        }

        public void SetAlpha(float alpha)
        {
            if (group != null)
            {
                group.alpha = alpha;
                return;
            }

            if (renderer == null)
                return;

            // Fully faded renderers are switched off so they aren't drawn (or sorted) for nothing
            renderer.enabled = alpha > 0.001f;

            if (!hasColorProperty)
                return;

            Color color = material.GetColor(colorProperty);
            color.a = alpha;
            material.SetColor(colorProperty, color);
        }

        public void Release()
        {
            if (material != null)
                Object.Destroy(material);
        }
    }

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;

        // Start screen elements stay visible as authored, until the first input
        if (startScreenElements != null)
        {
            foreach (GameObject element in startScreenElements)
            {
                if (element == null)
                    continue;

                if (element.TryGetComponent(out CanvasGroup group))
                {
                    startScreenTargets.Add(new FadeTarget(group));
                }
                else if (element.TryGetComponent<RectTransform>(out _))
                {
                    startScreenTargets.Add(new FadeTarget(element.AddComponent<CanvasGroup>()));
                }
                else
                {
                    foreach (Renderer renderer in element.GetComponentsInChildren<Renderer>())
                        startScreenTargets.Add(new FadeTarget(renderer));
                }
            }
        }

        // Segment text planes start hidden
        int count = segments != null ? segments.Length : 0;
        textTargets = new FadeTarget[count];

        for (int i = 0; i < count; i++)
        {
            if (segments[i].textPlane == null)
                continue;

            textTargets[i] = new FadeTarget(segments[i].textPlane);
            textTargets[i].SetAlpha(0f);
        }
    }

    private void OnDestroy()
    {
        foreach (FadeTarget target in startScreenTargets)
            target.Release();

        foreach (FadeTarget target in textTargets)
            target?.Release();
    }

    private void OnEnable()
    {
        inputListener = InputSystem.onAnyButtonPress.Call(OnAnyButtonPress);
    }

    private void OnDisable()
    {
        inputListener?.Dispose();
    }

    private void OnAnyButtonPress(InputControl control)
    {
        inputPressed = true;
    }

    private void Update()
    {
        if (finished)
            return;

        float dt = Time.unscaledDeltaTime;

        // Presses are only acted on in the frame they happen, they are not saved for later
        bool pressed = inputPressed;
        inputPressed = false;

        // Waiting on the start screen
        if (!started)
        {
            if (pressed)
                BeginIntro();
            return;
        }

        // Start delay between the first input and the first segment
        if (index < 0)
        {
            startTimer -= dt;
            if (startTimer <= 0f)
                StartSegment(0);
            return;
        }

        segmentTime += dt;

        Segment segment = segments[index];
        UpdateTextAlpha(index, segmentTime);

        bool clipFinished = segmentTime >= ClipLength(segment) + pauseAfterClip;
        bool skipped = pressed && segmentTime >= minSkipTime;

        if (clipFinished || skipped)
            EndSegment();
    }

    private void BeginIntro()
    {
        started = true;
        startTimer = startDelay;

        foreach (FadeTarget target in startScreenTargets)
            StartCoroutine(FadeOut(target, startScreenFadeDuration));

        onIntroStarted?.Invoke();
    }

    private void StartSegment(int newIndex)
    {
        if (segments == null || newIndex >= segments.Length)
        {
            Finish();
            return;
        }

        index = newIndex;
        segmentTime = 0f;

        Segment segment = segments[index];

        Debug.Log($"Segment {index}: text plane = {(segment.textPlane != null ? segment.textPlane.name : "NOT ASSIGNED")}");

        audioSource.Stop();
        audioSource.clip = segment.voiceClip;

        if (segment.voiceClip != null)
            audioSource.Play();
    }

    private void EndSegment()
    {
        audioSource.Stop();

        // Fade the text out from wherever it currently is
        if (textTargets[index] != null)
            StartCoroutine(FadeOut(textTargets[index], skipFadeOutDuration));

        if (index + 1 < segments.Length)
            StartSegment(index + 1);
        else
            Finish();
    }

    private void Finish()
    {
        finished = true;
        StartCoroutine(FinishRoutine());
    }

    private IEnumerator FinishRoutine()
    {
        yield return new WaitForSecondsRealtime(finishDelay);

        onFinished?.Invoke();

        if (!string.IsNullOrEmpty(nextSceneName))
            SceneManager.LoadScene(nextSceneName);
    }

    // Segments without a clip still last a few seconds, so their text can be read
    private float ClipLength(Segment segment)
    {
        return segment.voiceClip != null ? segment.voiceClip.length : 3f;
    }

    private void UpdateTextAlpha(int segmentIndex, float time)
    {
        FadeTarget target = textTargets[segmentIndex];
        if (target == null)
            return;

        Segment segment = segments[segmentIndex];

        // Fade in
        float fadeInEnd = segment.fadeInDelay + Mathf.Max(segment.fadeInDuration, 0.0001f);
        float alpha = Mathf.InverseLerp(segment.fadeInDelay, fadeInEnd, time);

        // Fade out
        float fadeOutDuration = Mathf.Max(segment.fadeOutDuration, 0.0001f);
        float fadeOutStart = segment.fadeOutStart >= 0f
            ? segment.fadeOutStart
            : ClipLength(segment) - fadeOutDuration;

        if (time >= fadeOutStart)
            alpha = Mathf.Min(alpha, 1f - Mathf.InverseLerp(fadeOutStart, fadeOutStart + fadeOutDuration, time));

        target.SetAlpha(alpha);
    }

    private IEnumerator FadeOut(FadeTarget target, float duration)
    {
        float startAlpha = target.Alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            target.SetAlpha(Mathf.Lerp(startAlpha, 0f, elapsed / duration));
            yield return null;
        }

        target.SetAlpha(0f);
    }
}
