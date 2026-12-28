using UnityEngine;

namespace SyndicateMafia.Presentation
{
    /// <summary>Procedural, lightweight room tone and subtle practical-light movement.</summary>
    [DisallowMultipleComponent]
    public sealed class MafiaSpeakeasyAtmosphere : MonoBehaviour
    {
        [SerializeField, Range(0f, 0.3f)] private float ambienceVolume = 0.075f;
        [SerializeField, Min(2f)] private float clipLengthSeconds = 8f;
        [SerializeField, Min(8000)] private int sampleRate = 22050;
        [SerializeField] private Light[] flickerLights;
        [SerializeField, Range(0f, 0.12f)] private float flickerAmount = 0.025f;

        private AudioSource source;
        private float[] baseIntensities;
        private AudioClip generatedClip;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = ambienceVolume;
            source.clip = CreateRoomTone();
            source.Play();

            if (flickerLights == null || flickerLights.Length == 0)
                flickerLights = GetComponentsInChildren<Light>(true);
            baseIntensities = new float[flickerLights.Length];
            for (int i = 0; i < flickerLights.Length; i++)
                baseIntensities[i] = flickerLights[i] != null ? flickerLights[i].intensity : 0f;
        }

        private AudioClip CreateRoomTone()
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * clipLengthSeconds));
            var samples = new float[count];
            uint state = 0xA341316Cu;
            float filteredNoise = 0f;
            for (int i = 0; i < count; i++)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                float noise = ((state & 0xFFFFu) / 32767.5f) - 1f;
                filteredNoise = Mathf.Lerp(filteredNoise, noise, 0.035f);
                float t = i / (float)sampleRate;
                float lowRoomTone = Mathf.Sin(t * Mathf.PI * 2f * 54f) * 0.16f
                                  + Mathf.Sin(t * Mathf.PI * 2f * 81f) * 0.07f;
                float rainTexture = (noise * 0.018f) + (filteredNoise * 0.12f);
                samples[i] = Mathf.Clamp((lowRoomTone + rainTexture) * 0.22f, -0.8f, 0.8f);
            }

            generatedClip = AudioClip.Create("Syndicate_Speakeasy_RoomTone", count, 1, sampleRate, false);
            generatedClip.SetData(samples, 0);
            return generatedClip;
        }

        private void Update()
        {
            if (flickerLights == null || baseIntensities == null) return;
            float time = Time.time;
            for (int i = 0; i < flickerLights.Length; i++)
            {
                Light lamp = flickerLights[i];
                if (lamp == null || lamp.type == LightType.Directional) continue;
                float slow = Mathf.Sin(time * (1.15f + i * 0.13f) + i * 2.1f) * 0.55f;
                float quick = Mathf.Sin(time * (5.7f + i * 0.31f) + i) * 0.2f;
                lamp.intensity = baseIntensities[i] * (1f + (slow + quick) * flickerAmount);
            }
        }

        private void OnDestroy()
        {
            if (source != null) source.Stop();
            if (generatedClip != null)
            {
                if (Application.isPlaying) Destroy(generatedClip);
                else DestroyImmediate(generatedClip);
            }
        }
    }
}
