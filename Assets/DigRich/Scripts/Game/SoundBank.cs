using UnityEngine;

namespace DigRich
{
    /// <summary>
    /// 효과음을 파일 없이 코드로 합성합니다. (사인파 + 잡음 + 감쇠)
    /// 같은 소리도 음높이를 살짝 바꿔 재생해서 반복감이 덜하게 합니다.
    /// </summary>
    public sealed class SoundBank : MonoBehaviour
    {
        private const int Rate = 44100;

        public AudioClip Hit, Crit, Break, Coin, Ore, Gem, Explosion, LevelUp, Buy, Error, Alarm, Chest, Fever;

        private AudioSource[] sources;
        private int next;
        private System.Random random = new System.Random(7);

        private void Awake()
        {
            sources = new AudioSource[10];
            for (int i = 0; i < sources.Length; i++)
            {
                sources[i] = gameObject.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
                sources[i].spatialBlend = 0f;
            }

            Hit = Make("hit", 0.07f, (t, n) => Noise() * Env(t, 0.07f, 60f) * 0.5f + Sine(140f - 600f * t, t) * Env(t, 0.07f, 40f) * 0.6f);
            Crit = Make("crit", 0.25f, (t, n) => (Sine(1800f, t) * 0.4f + Sine(2700f, t) * 0.25f + Noise() * 0.3f * Env(t, 0.05f, 80f)) * Env(t, 0.25f, 14f));
            Break = Make("break", 0.16f, (t, n) => (Sine(420f - 1800f * t, t) * 0.7f + Noise() * 0.35f) * Env(t, 0.16f, 22f));
            Coin = Make("coin", 0.22f, (t, n) => Sine(t < 0.06f ? 1320f : 1760f, t) * Env(t, 0.22f, 16f) * 0.45f);
            Ore = Make("ore", 0.3f, (t, n) => (Sine(990f, t) * 0.4f + Sine(1485f, t) * 0.25f) * Env(t, 0.3f, 10f));
            Gem = Make("gem", 0.5f, (t, n) => (Sine(t < 0.1f ? 1568f : (t < 0.2f ? 2093f : 2637f), t) * 0.4f) * Env(t, 0.5f, 7f));
            Explosion = Make("boom", 0.7f, (t, n) => (Noise() * 0.8f + Sine(60f, t) * 0.6f) * Env(t, 0.7f, 6f));
            LevelUp = Make("levelup", 0.7f, (t, n) => Sine(Arp(t, 523f, 659f, 784f, 1047f), t) * 0.45f * Env(t, 0.7f, 3f));
            Buy = Make("buy", 0.15f, (t, n) => Sine(660f + 900f * t, t) * 0.4f * Env(t, 0.15f, 18f));
            Error = Make("error", 0.2f, (t, n) => Square(110f, t) * 0.25f * Env(t, 0.2f, 10f));
            Alarm = Make("alarm", 0.45f, (t, n) => Square(t % 0.15f < 0.075f ? 880f : 660f, t) * 0.18f * Env(t, 0.45f, 4f));
            Chest = Make("chest", 0.6f, (t, n) => Sine(Arp(t, 784f, 988f, 1175f, 1568f), t) * 0.4f * Env(t, 0.6f, 4f));
            Fever = Make("fever", 0.9f, (t, n) => (Sine(Arp(t, 523f, 784f, 1047f, 1568f), t) * 0.35f + Sine(Arp(t, 659f, 988f, 1319f, 1976f), t) * 0.2f) * Env(t, 0.9f, 2.5f));
        }

        public void Play(AudioClip clip, float volume = 1f, float pitchJitter = 0.08f)
        {
            if (clip == null || sources == null) return;
            AudioSource source = sources[next];
            next = (next + 1) % sources.Length;
            source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            source.volume = volume;
            source.clip = clip;
            source.Play();
        }

        // ───────── 합성 도우미 ─────────

        private delegate float SampleFunc(float t, int index);

        private AudioClip Make(string name, float seconds, SampleFunc func)
        {
            int count = Mathf.CeilToInt(seconds * Rate);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                data[i] = Mathf.Clamp(func(t, i), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Sine(float freq, float t) => Mathf.Sin(2f * Mathf.PI * freq * t);

        private static float Square(float freq, float t) => Mathf.Sin(2f * Mathf.PI * freq * t) >= 0f ? 1f : -1f;

        private float Noise() => (float)(random.NextDouble() * 2.0 - 1.0);

        /// <summary>앞 5ms 페이드인 + 지수 감쇠</summary>
        private static float Env(float t, float length, float decay)
        {
            float attack = Mathf.Clamp01(t / 0.005f);
            float tail = Mathf.Clamp01((length - t) / 0.02f);
            return attack * tail * Mathf.Exp(-decay * t);
        }

        private static float Arp(float t, float a, float b, float c, float d)
        {
            if (t < 0.08f) return a;
            if (t < 0.16f) return b;
            if (t < 0.24f) return c;
            return d;
        }
    }
}
