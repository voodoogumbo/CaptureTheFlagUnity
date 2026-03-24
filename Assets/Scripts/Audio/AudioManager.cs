using UnityEngine;

namespace CTF
{
    public class AudioManager : MonoBehaviour
    {
        AudioSource sfxSource;

        void Awake()
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
        }

        // Generate a simple tone as AudioClip
        AudioClip GenerateTone(float frequency, float duration, float volume = 0.15f,
                                WaveType type = WaveType.Sine)
        {
            int sampleRate = 44100;
            int samples = (int)(sampleRate * duration);
            var clip = AudioClip.Create("tone", samples, 1, sampleRate, false);
            var data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float envelope = Mathf.Clamp01(1f - t / duration); // Fade out
                float wave = type switch
                {
                    WaveType.Sine => Mathf.Sin(2f * Mathf.PI * frequency * t),
                    WaveType.Square => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * frequency * t)),
                    WaveType.Sawtooth => 2f * (t * frequency - Mathf.Floor(t * frequency + 0.5f)),
                    WaveType.Triangle => Mathf.Abs(2f * (t * frequency - Mathf.Floor(t * frequency + 0.5f))) * 2f - 1f,
                    _ => Mathf.Sin(2f * Mathf.PI * frequency * t)
                };
                data[i] = wave * volume * envelope;
            }

            clip.SetData(data, 0);
            return clip;
        }

        AudioClip GenerateNoise(float duration, float volume = 0.08f)
        {
            int sampleRate = 44100;
            int samples = (int)(sampleRate * duration);
            var clip = AudioClip.Create("noise", samples, 1, sampleRate, false);
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float envelope = Mathf.Clamp01(1f - (float)i / samples);
                data[i] = Random.Range(-1f, 1f) * volume * envelope;
            }
            clip.SetData(data, 0);
            return clip;
        }

        // Combine multiple clips sequentially
        AudioClip CombineClips(params (AudioClip clip, float delay)[] parts)
        {
            int sampleRate = 44100;
            float totalDuration = 0;
            foreach (var (clip, delay) in parts)
                totalDuration = Mathf.Max(totalDuration, delay + clip.length);

            int totalSamples = (int)(sampleRate * totalDuration);
            var combined = AudioClip.Create("combined", totalSamples, 1, sampleRate, false);
            var data = new float[totalSamples];

            foreach (var (clip, delay) in parts)
            {
                var clipData = new float[clip.samples];
                clip.GetData(clipData, 0);
                int offset = (int)(delay * sampleRate);
                for (int i = 0; i < clipData.Length && offset + i < totalSamples; i++)
                    data[offset + i] += clipData[i];
            }

            combined.SetData(data, 0);
            return combined;
        }

        void PlayClip(AudioClip clip)
        {
            sfxSource.PlayOneShot(clip);
        }

        // --- Sound Effects ---

        public void PlayMove()
        {
            PlayClip(GenerateTone(300, 0.04f, 0.04f, WaveType.Square));
        }

        public void PlayCapture()
        {
            var c = CombineClips(
                (GenerateTone(600, 0.12f, 0.15f, WaveType.Sawtooth), 0f),
                (GenerateTone(350, 0.15f, 0.12f, WaveType.Sawtooth), 0.12f)
            );
            PlayClip(c);
        }

        public void PlayFlagPickup()
        {
            var c = CombineClips(
                (GenerateTone(400, 0.1f, 0.15f, WaveType.Triangle), 0f),
                (GenerateTone(600, 0.1f, 0.15f, WaveType.Triangle), 0.1f),
                (GenerateTone(800, 0.15f, 0.18f, WaveType.Triangle), 0.2f)
            );
            PlayClip(c);
        }

        public void PlayFlagScore()
        {
            var c = CombineClips(
                (GenerateTone(523, 0.15f, 0.12f, WaveType.Square), 0f),
                (GenerateTone(659, 0.15f, 0.12f, WaveType.Square), 0.15f),
                (GenerateTone(784, 0.15f, 0.14f, WaveType.Square), 0.30f),
                (GenerateTone(1047, 0.3f, 0.16f, WaveType.Square), 0.45f)
            );
            PlayClip(c);
        }

        public void PlayEvasion()
        {
            PlayClip(GenerateNoise(0.12f, 0.1f));
        }

        public void PlayTurnChange()
        {
            var c = CombineClips(
                (GenerateTone(440, 0.06f, 0.08f), 0f),
                (GenerateTone(440, 0.06f, 0.08f), 0.1f)
            );
            PlayClip(c);
        }

        public void PlayJailbreak()
        {
            var c = CombineClips(
                (GenerateTone(200, 0.1f, 0.12f, WaveType.Square), 0f),
                (GenerateTone(600, 0.08f, 0.15f, WaveType.Square), 0.1f)
            );
            PlayClip(c);
        }

        enum WaveType { Sine, Square, Sawtooth, Triangle }
    }
}
