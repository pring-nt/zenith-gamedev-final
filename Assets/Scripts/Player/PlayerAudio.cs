using UnityEngine;

[RequireComponent(typeof(PlayerMovement), typeof(Rigidbody))]
public class PlayerAudio : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource oneShotSource;
    [SerializeField] private AudioSource slideLoopSource;
    [SerializeField] private AudioSource wallrunLoopSource;
    [SerializeField] private AudioSource windLoopSource;

    [Header("Footsteps")]
    [SerializeField] private AudioClip[] footstepClips;
    [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.55f;
    [SerializeField] private float walkStepInterval = 0.48f;
    [SerializeField] private float sprintStepInterval = 0.32f;
    [SerializeField] private float crouchStepInterval = 0.65f;
    [SerializeField] private float minMoveSpeedForSteps = 1.2f;
    [SerializeField] private bool playStepOnStartMoving = true;

    [Header("Jump & Land")]
    [SerializeField] private AudioClip[] jumpClips;
    [SerializeField, Range(0f, 1f)] private float jumpVolume = 0.7f;
    [SerializeField] private AudioClip[] wallJumpClips;
    [SerializeField, Range(0f, 1f)] private float wallJumpVolume = 0.75f;
    [SerializeField] private AudioClip[] landClips;
    [SerializeField, Range(0f, 1f)] private float landVolume = 0.7f;
    [SerializeField] private float minAirTimeForLand = 0.14f;
    [SerializeField] private float minFallSpeedForLand = 3.5f;
    [SerializeField] private float heavyLandSpeed = 16f;

    [Header("Slide")]
    [SerializeField] private AudioClip[] slideStartClips;
    [SerializeField, Range(0f, 1f)] private float slideStartVolume = 0.65f;
    [SerializeField] private AudioClip slideLoopClip;
    [SerializeField, Range(0f, 1f)] private float slideLoopVolume = 0.55f;

    [Header("Wallrun")]
    [SerializeField] private AudioClip[] wallrunStepClips;
    [SerializeField, Range(0f, 1f)] private float wallrunStepVolume = 0.6f;
    [SerializeField] private float wallrunStepInterval = 0.28f;
    [SerializeField] private AudioClip wallrunLoopClip;
    [SerializeField, Range(0f, 1f)] private float wallrunLoopVolume = 0.45f;

    [Header("Speed Wind (Optional)")]
    [SerializeField] private AudioClip windLoopClip;
    [SerializeField, Range(0f, 1f)] private float windMaxVolume = 0.35f;
    [SerializeField] private float windMinSpeed = 10f;
    [SerializeField] private float windMaxSpeed = 24f;
    [SerializeField] private Vector2 windPitchRange = new Vector2(0.85f, 1.25f);

    [Header("Health")]
    [SerializeField] private AudioClip[] hurtClips;
    [SerializeField, Range(0f, 1f)] private float hurtVolume = 0.85f;
    [SerializeField] private AudioClip[] deathClips;
    [SerializeField, Range(0f, 1f)] private float deathVolume = 0.9f;

    [Header("Pitch Variation")]
    [SerializeField] private Vector2 pitchRange = new Vector2(0.92f, 1.08f);

    private PlayerMovement pm;
    private WallRunning wallRunning;
    private PlayerStats stats;
    private Rigidbody rb;

    private bool wasGrounded;
    private bool wasSliding;
    private bool wasWallrunning;
    private bool loopsPaused;

    private float stepTimer;
    private float wallStepTimer;
    private float airTime;
    private float peakDownwardSpeed;

    private void Awake()
    {
        pm = GetComponent<PlayerMovement>();
        wallRunning = GetComponent<WallRunning>();
        stats = GetComponent<PlayerStats>();
        rb = GetComponent<Rigidbody>();

        if (oneShotSource == null)
            oneShotSource = GetComponent<AudioSource>();

        SetupLoopSource(slideLoopSource, slideLoopClip);
        SetupLoopSource(wallrunLoopSource, wallrunLoopClip);
        SetupLoopSource(windLoopSource, windLoopClip);
    }

    private void OnEnable()
    {
        if (pm != null) pm.OnJumped += PlayJump;
        if (wallRunning != null) wallRunning.OnWallJumped += PlayWallJump;

        if (stats != null)
        {
            stats.onDamaged.AddListener(HandleDamaged);
            stats.onDeath.AddListener(PlayDeath);
        }
    }

    private void OnDisable()
    {
        if (pm != null) pm.OnJumped -= PlayJump;
        if (wallRunning != null) wallRunning.OnWallJumped -= PlayWallJump;

        if (stats != null)
        {
            stats.onDamaged.RemoveListener(HandleDamaged);
            stats.onDeath.RemoveListener(PlayDeath);
        }

        StopAllLoops();
    }

    private void Start()
    {
        wasGrounded = pm != null && pm.Grounded;
    }

    private void Update()
    {
        if (pm == null || rb == null) return;

        bool paused = Time.timeScale == 0f;
        if (paused != loopsPaused)
        {
            loopsPaused = paused;
            SetLoopsPaused(paused);
        }

        if (paused || (stats != null && stats.IsDead))
            return;

        UpdateLanding();
        UpdateFootsteps();
        UpdateSlideAudio();
        UpdateWallrunAudio();
        UpdateWindAudio();
    }

    public void PlayJump() => PlayRandom(jumpClips, jumpVolume);

    public void PlayWallJump()
    {
        AudioClip[] clips = (wallJumpClips != null && wallJumpClips.Length > 0) ? wallJumpClips : jumpClips;
        PlayRandom(clips, wallJumpVolume);
    }

    public void PlayDeath()
    {
        StopAllLoops();
        PlayRandom(deathClips, deathVolume);
    }

    public void ResetAudioState()
    {
        airTime = 0f;
        peakDownwardSpeed = 0f;
        stepTimer = 0f;
        wallStepTimer = 0f;
        wasSliding = false;
        wasWallrunning = false;
        StopAllLoops();
    }

    private void HandleDamaged(float _)
    {
        if (stats != null && stats.IsDead) return;
        PlayRandom(hurtClips, hurtVolume);
    }

    private void UpdateLanding()
    {
        bool grounded = pm.Grounded;

        if (!grounded && !pm.wallrunning)
        {
            airTime += Time.deltaTime;
            peakDownwardSpeed = Mathf.Max(peakDownwardSpeed, -rb.linearVelocity.y);
        }

        if (!wasGrounded && grounded && !pm.wallrunning)
        {
            if (airTime >= minAirTimeForLand && peakDownwardSpeed >= minFallSpeedForLand)
            {
                float t = Mathf.InverseLerp(minFallSpeedForLand, heavyLandSpeed, peakDownwardSpeed);
                float vol = landVolume * Mathf.Lerp(0.5f, 1f, t);
                PlayRandom(landClips, vol);
                stepTimer = sprintStepInterval * 0.6f;
            }

            airTime = 0f;
            peakDownwardSpeed = 0f;
        }
        else if (grounded || pm.wallrunning)
        {
            airTime = 0f;
            peakDownwardSpeed = 0f;
        }

        wasGrounded = grounded;
    }

    private void UpdateFootsteps()
    {
        float flatSpeed = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude;
        bool shouldStep = pm.Grounded && !pm.sliding && !pm.wallrunning && flatSpeed >= minMoveSpeedForSteps;

        if (!shouldStep)
        {
            stepTimer = playStepOnStartMoving ? 0.05f : walkStepInterval;
            return;
        }

        float interval = pm.state switch
        {
            PlayerMovement.MovementState.sprinting => sprintStepInterval,
            PlayerMovement.MovementState.crouching => crouchStepInterval,
            _ => walkStepInterval
        };

        stepTimer -= Time.deltaTime;
        if (stepTimer <= 0f)
        {
            PlayRandom(footstepClips, footstepVolume);
            stepTimer = interval;
        }
    }

    private void UpdateSlideAudio()
    {
        bool sliding = pm.sliding;

        if (sliding && !wasSliding)
            PlayRandom(slideStartClips, slideStartVolume);

        bool playGroundSlideLoop = sliding && pm.Grounded;
        UpdateLoopSource(slideLoopSource, slideLoopClip, playGroundSlideLoop, slideLoopVolume);

        wasSliding = sliding;
    }

    private void UpdateWallrunAudio()
    {
        bool wallrunning = pm.wallrunning;

        if (wallrunning)
        {
            wallStepTimer -= Time.deltaTime;
            if (wallStepTimer <= 0f)
            {
                AudioClip[] clips = (wallrunStepClips != null && wallrunStepClips.Length > 0) ? wallrunStepClips : footstepClips;
                PlayRandom(clips, wallrunStepVolume);
                wallStepTimer = wallrunStepInterval;
            }
        }
        else
        {
            wallStepTimer = 0.04f;
        }

        UpdateLoopSource(wallrunLoopSource, wallrunLoopClip, wallrunning, wallrunLoopVolume);
        wasWallrunning = wallrunning;
    }

    private void UpdateWindAudio()
    {
        if (windLoopSource == null || windLoopClip == null) return;

        float speed = rb.linearVelocity.magnitude;
        float t = Mathf.InverseLerp(windMinSpeed, windMaxSpeed, speed);
        float targetVol = t * windMaxVolume;

        if (targetVol > 0.005f)
        {
            if (!windLoopSource.isPlaying)
                windLoopSource.Play();

            windLoopSource.volume = Mathf.MoveTowards(windLoopSource.volume, targetVol, 3f * Time.deltaTime);
            windLoopSource.pitch = Mathf.Lerp(windPitchRange.x, windPitchRange.y, t);
        }
        else
        {
            windLoopSource.volume = Mathf.MoveTowards(windLoopSource.volume, 0f, 4f * Time.deltaTime);
            if (windLoopSource.isPlaying && windLoopSource.volume <= 0.001f)
                windLoopSource.Stop();
        }
    }

    private void PlayRandom(AudioClip[] clips, float volume)
    {
        if (oneShotSource == null || clips == null || clips.Length == 0)
            return;

        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (clip == null) return;

        oneShotSource.pitch = Random.Range(pitchRange.x, pitchRange.y);
        oneShotSource.PlayOneShot(clip, volume);
    }

    private static void SetupLoopSource(AudioSource source, AudioClip clip)
    {
        if (source == null) return;

        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.volume = 0f;
    }

    private static void UpdateLoopSource(AudioSource source, AudioClip clip, bool active, float targetVolume)
    {
        if (source == null || clip == null) return;

        if (active)
        {
            if (!source.isPlaying)
                source.Play();

            source.volume = Mathf.MoveTowards(source.volume, targetVolume, 8f * Time.deltaTime);
        }
        else if (source.isPlaying)
        {
            source.volume = Mathf.MoveTowards(source.volume, 0f, 10f * Time.deltaTime);
            if (source.volume <= 0.001f)
                source.Stop();
        }
    }

    private void SetLoopsPaused(bool paused)
    {
        ToggleLoopPause(slideLoopSource, paused);
        ToggleLoopPause(wallrunLoopSource, paused);
        ToggleLoopPause(windLoopSource, paused);
    }

    private static void ToggleLoopPause(AudioSource source, bool paused)
    {
        if (source == null) return;
        if (paused) source.Pause();
        else source.UnPause();
    }

    private void StopAllLoops()
    {
        if (slideLoopSource != null) slideLoopSource.Stop();
        if (wallrunLoopSource != null) wallrunLoopSource.Stop();
        if (windLoopSource != null) windLoopSource.Stop();
    }
}