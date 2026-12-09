using UnityEngine;

namespace FullThrottleSun.Vehicle.Phone
{
    /// <summary>
    /// Startup attention: procedural ring + light screen pulse + tiny buzz until the phone is picked up.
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
            audioSource.spatialBlend = 1f;
            audioSource.rolloffMode = AudioRolloffMode.Linear;
            audioSource.minDistance = 0.2f;
            audioSource.maxDistance = 4f;
            audioSource.loop = false;
            audioSource.volume = 0.85f;

            ringClip = BuildRingClip();
            restLocalPos = transform.localPosition;
        }

        void Start()
        {
            waitingForPickup = true;
            ringingBurst = true;
            phaseTimer = 0f;
            PlayBurst();
        }

        void Update()
        {
            if (!waitingForPickup || os == null)
                return;

            // Must pick up to silence and begin the real tutorial flow.
            if (os.IsHeld)
            {
                StopAttention();
                return;
            }

            phaseTimer += Time.deltaTime;
            float phaseLen = ringingBurst ? ringOnSeconds : ringOffSeconds;
            if (phaseTimer >= phaseLen)
            {
                phaseTimer = 0f;
                ringingBurst = !ringingBurst;
                if (ringingBurst)
                    PlayBurst();
            }

            // Screen stays lit and pulses via alpha kick on the canvas group if present.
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
            waitingForPickup = false;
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
                // Dual-tone "phone-ish" buzz.
                float sample = Mathf.Sin(2f * Mathf.PI * 920f * t) * 0.55f
                               + Mathf.Sin(2f * Mathf.PI * 1400f * t) * 0.35f;
                data[i] = sample * env * 0.4f;
            }
            clip.SetData(data, 0);
            return clip;
        }
    }
}
