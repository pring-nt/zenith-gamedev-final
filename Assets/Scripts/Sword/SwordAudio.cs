using UnityEngine;

public class SwordAudio : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource swingSource;
    [SerializeField] private AudioSource impactSource;

    [Header("Swing & Throw")]
    [SerializeField] private AudioClip[] swingClips;
    [SerializeField, Range(0f, 1f)] private float swingVolume = 0.7f;
    [SerializeField] private AudioClip[] throwClips;
    [SerializeField, Range(0f, 1f)] private float throwVolume = 0.8f;
    [SerializeField] private AudioClip[] catchClips;
    [SerializeField, Range(0f, 1f)] private float catchVolume = 0.7f;

    [Header("Impacts & Parry")]
    [SerializeField] private AudioClip[] meleeHitClips;
    [SerializeField, Range(0f, 1f)] private float meleeHitVolume = 0.85f;
    [SerializeField] private AudioClip[] pogoClips;
    [SerializeField, Range(0f, 1f)] private float pogoVolume = 0.9f;
    [SerializeField] private AudioClip[] parryAttemptClips;
    [SerializeField, Range(0f, 1f)] private float parryAttemptVolume = 0.6f;
    [SerializeField] private AudioClip[] parrySuccessClips;
    [SerializeField, Range(0f, 1f)] private float parrySuccessVolume = 1f;

    [Header("Pitch Variation")]
    [SerializeField] private Vector2 pitchRange = new Vector2(0.94f, 1.06f);

    private void Awake()
    {
        if (swingSource == null)
            swingSource = GetComponent<AudioSource>();

        if (impactSource == null)
            impactSource = swingSource;
    }

    public void PlaySwing() => PlayRandom(swingSource, swingClips, swingVolume);
    public void PlayThrow() => PlayRandom(swingSource, throwClips, throwVolume);
    public void PlayCatch() => PlayRandom(swingSource, catchClips, catchVolume);
    public void PlayParryAttempt() => PlayRandom(swingSource, parryAttemptClips, parryAttemptVolume);

    public void PlayMeleeHit() => PlayRandom(impactSource, meleeHitClips, meleeHitVolume);
    public void PlayPogo() => PlayRandom(impactSource, pogoClips, pogoVolume);
    public void PlayParrySuccess() => PlayRandom(impactSource, parrySuccessClips, parrySuccessVolume);

    private void PlayRandom(AudioSource source, AudioClip[] clips, float volume)
    {
        if (source == null || clips == null || clips.Length == 0)
            return;

        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (clip == null) return;

        source.pitch = Random.Range(pitchRange.x, pitchRange.y);
        source.PlayOneShot(clip, volume);
    }
}