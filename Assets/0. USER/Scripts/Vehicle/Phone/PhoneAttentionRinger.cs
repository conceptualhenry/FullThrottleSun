using UnityEngine;

namespace FullThrottleSun.Vehicle.Phone
{
    /// <summary>
    /// Rings + buzzes while the phone needs attention:
    /// startup tutorial pickup, and later <see cref="PhoneMode.IncomingCall"/> until grabbed.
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
            if (mode == PhoneMode.IncomingCall && os != null && !os.IsHeld)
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
                TickRingVisual();
                return;
            }

            // Later calls: ring while IncomingCall and not held.
            if (os.Mode == PhoneMode.IncomingCall)
            {
                if (os.IsHeld)
                {
                    StopAttention();
                    return;
                }
                if (!active)
                    BeginRinging();
                TickRingVisual();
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

        void TickRingVisual()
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
            transform.localPosition = restLocalPos;
            var group = os != null && os.ScreenCanvas != null ? os.ScreenCanvas.GetComponent<CanvasGroup>() : null;
            if (group != null)
                group.alpha = 1f;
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
