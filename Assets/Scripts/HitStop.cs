using System.Collections;
using UnityEngine;

public class HitStop : MonoBehaviour
{
    public static HitStop Instance { get; private set; }

    [Header("Defaults")]
    [SerializeField] private float defaultDuration = 0.05f;
    [SerializeField] private float hitTimeScale = 0.05f;

    private Coroutine routine;
    private float endUnscaledTime;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    public static void Play(float duration)
    {
        if (duration <= 0f) return;

        if (Instance == null)
        {
            GameObject go = new GameObject("HitStop");
            Instance = go.AddComponent<HitStop>();
        }

        Instance.Trigger(duration);
    }

    public void PlayDefault() => Trigger(defaultDuration);

    public void Trigger(float duration)
    {
        if (duration <= 0f) return;

        // Don't override a paused game
        if (Time.timeScale == 0f && routine == null)
            return;

        endUnscaledTime = Mathf.Max(endUnscaledTime, Time.unscaledTime + duration);

        if (routine == null)
            routine = StartCoroutine(HitStopRoutine());
    }

    private IEnumerator HitStopRoutine()
    {
        Time.timeScale = hitTimeScale;

        while (Time.unscaledTime < endUnscaledTime)
        {
            // If the player pauses mid-hitstop, leave Time.timeScale at 0
            if (Time.timeScale == 0f)
            {
                routine = null;
                yield break;
            }

            yield return null;
        }

        if (Time.timeScale > 0f)
            Time.timeScale = 1f;

        routine = null;
    }

    private void OnDisable()
    {
        if (routine != null)
        {
            if (Time.timeScale > 0f)
                Time.timeScale = 1f;

            routine = null;
        }
    }
}