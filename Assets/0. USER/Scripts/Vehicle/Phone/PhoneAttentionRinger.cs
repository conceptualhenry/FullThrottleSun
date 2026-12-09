using UnityEngine;

namespace FullThrottleSun.Vehicle.Phone
{
    /// <summary>
    /// Rings + buzzes while the phone needs attention:
    /// startup tutorial until first pickup; IncomingCall until Answer / Hang up
    /// (keeps ringing while held — only mode change stops it).
    /// </summary>
    [DefaultExecutionOrder(-15)]
    [RequireComponent(typeof(PhoneOS))]
    public class PhoneAttentionRinger : MonoBehaviour
    {
        [SerializeField] PhoneOS os;
        [SerializeField] AudioSource audioSource;
        [SerializeField] float ringOnSeconds = 0.35f;
        [SerializeField] float ringOffSeconds = 0.45f;
        [SerializeField] float buzzAmount = 0.0018f;
        [SerializeField] float pulseSpeed = 6f;

        bool waitingForPickup = true;
        bool active;
        bool ringingBurst;
        float phaseTimer;
        Vector3 restLocalPos;
        Transform restParent;
        AudioClip ringClip;
        public bool IsWaitingForPickup => waitingForPickup;

        void Awake()
        {
            if (os == null)
                os = GetComponent<PhoneOS>();
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null)
                    audioSource = gameObject.AddComponent<AudioSource>();
            }

            audioSource.playOnAwake = false;
            // 2D so a buried/offset listener still hears the pickup cue.
            audioSource.spatialBlend = 0f;
            audioSource.loop = false;
            audioSource.volume = 1f;
            audioSource.mute = false;
            audioSource.bypassListenerEffects = true;

            ringClip = BuildRingClip();
            restParent = transform.parent;
            restLocalPos = transform.localPosition;
        }

        void Start()
        {
            if (os != null && os.SkipTutorial)
            {
                waitingForPickup = false;
                return;
            }

            waitingForPickup = true;
            BeginRinging();
        }

        void OnEnable()
        {
            if (os != null)
                os.ModeChanged += OnModeChanged;
        }

        void OnDisable()
        {
            if (os != null)
                os.ModeChanged -= OnModeChanged;
        }

        void OnModeChanged(PhoneMode mode)
        {
            if (mode == PhoneMode.IncomingCall)
                BeginRinging();
            else if (mode != PhoneMode.IncomingCall && !waitingForPickup)
                StopAttention();
        }

        void Update()
        {
            if (os == null)
                return;

            // Tutorial: must pick up once to silence and begin lessons.
            if (waitingForPickup)
            {
                if (os.IsHeld)
                {
                    waitingForPickup = false;
                    StopAttention();
                    return;
                }
                TickRing();
                return;
            }

            // Incoming: keep ringing (held or not) until Answer / Hang up changes mode.
            if (os.Mode == PhoneMode.IncomingCall)
            {
                if (!active)
                    BeginRinging();
                TickRing();
                return;
            }

            if (active)
                StopAttention();
        }

        void BeginRinging()
        {
            active = true;
            ringingBurst = true;
            phaseTimer = 0f;
            PlayBurst();
        }

        void TickRing()
        {
            if (!active)
                return;

            phaseTimer += Time.deltaTime;
            float phaseLen = ringingBurst ? ringOnSeconds : ringOffSeconds;
            if (phaseTimer >= phaseLen)
            {
                phaseTimer = 0f;
                ringingBurst = !ringingBurst;
                if (ringingBurst)
                    PlayBurst();
            }

            float pulse = ringingBurst ? 1f : 0.55f + 0.2f * Mathf.Sin(Time.time * pulseSpeed);
            var group = os.ScreenCanvas != null ? os.ScreenCanvas.GetComponent<CanvasGroup>() : null;
            if (group != null)
                group.alpha = pulse;

            // Buzz only while parked on the dash. Grab unparents — writing restLocalPos
            // then would teleport the phone (and pinned hand) into nowhere.
            if (!CanBuzzInPlace())
                return;

            if (ringingBurst)
            {
                float t = Time.time * 55f;
                transform.localPosition = restLocalPos + new Vector3(
                    Mathf.Sin(t) * buzzAmount,
                    Mathf.Cos(t * 1.3f) * buzzAmount,
                    0f);
            }
            else
            {
                transform.localPosition = restLocalPos;
            }
        }

        void StopAttention()
        {
            active = false;
            if (audioSource != null)
                audioSource.Stop();
            if (CanBuzzInPlace())
                transform.localPosition = restLocalPos;
            var group = os != null && os.ScreenCanvas != null ? os.ScreenCanvas.GetComponent<CanvasGroup>() : null;
            if (group != null)
                group.alpha = 1f;
        }

        bool CanBuzzInPlace()
        {
            if (os != null && os.IsHeld)
                return false;
            if (restParent == null)
                return transform.parent != null;
            return transform.parent == restParent;
        }

        void PlayBurst()
        {
            if (audioSource == null || ringClip == null)
                return;
            audioSource.PlayOneShot(ringClip, 1f);
        }

        static AudioClip BuildRingClip()
        {
            const int sampleRate = 44100;
            const float duration = 0.32f;
            int count = Mathf.CeilToInt(sampleRate * duration);
            var clip = AudioClip.Create("PhoneAttentionRing", count, 1, sampleRate, false);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.Sin(Mathf.PI * (t / duration));
                float sample = Mathf.Sin(2f * Mathf.PI * 920f * t) * 0.55f
                               + Mathf.Sin(2f * Mathf.PI * 1400f * t) * 0.35f;
                data[i] = sample * env * 0.4f;
            }
            clip.SetData(data, 0);
            return clip;
        }
    }
}
