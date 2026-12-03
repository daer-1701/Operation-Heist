using UnityEngine;

namespace OperationHeist.Player
{
    /// <summary>Original sample-free Foley and machinery, rendered to PCM on first use.</summary>
    public static class ContractSfx
    {
        public enum Cue { Step, SoftStep, Run, Latch, Slide, Relay, Bundle, Chime, Alarm, Ventilation }

        private const int SampleRate = 24000;
        private static readonly AudioClip[] Clips = new AudioClip[10];

        public static AudioSource CreateSource(GameObject owner, bool spatial)
        {
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatial ? 1f : 0f;
            source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1.4f;
            source.maxDistance = 11;
            return source;
        }

        public static void At(Cue cue, Vector3 position, float volume)
        {
            AudioSource.PlayClipAtPoint(Get(cue), position, volume);
        }

        public static AudioClip Get(Cue cue)
        {
            int index = (int)cue;
            if (Clips[index] != null) return Clips[index];

            float duration = cue switch
            {
                Cue.Step => .16f,
                Cue.SoftStep => .13f,
                Cue.Run => .22f,
                Cue.Latch => .24f,
                Cue.Slide => .76f,
                Cue.Relay => .21f,
                Cue.Bundle => .29f,
                Cue.Chime => .51f,
                Cue.Alarm => 1f,
                _ => 2f
            };
            var samples = new float[Mathf.RoundToInt(duration * SampleRate)];
            uint random = 0x429B61u + (uint)index;
            float smooth = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / SampleRate;
                random ^= random << 13;
                random ^= random >> 17;
                random ^= random << 5;
                float white = (random & 65535) / 32768f - 1f;
                smooth += .18f * (white - smooth);
                float value = cue switch
                {
                    Cue.Step => Footfall(t, smooth, 85, .32f),
                    Cue.SoftStep => Footfall(t, smooth, 66, .16f),
                    Cue.Run => Footfall(t, smooth, 106, .47f),
                    Cue.Latch => Burst(t, .02f, .035f) * (.4f * smooth + .24f * Wave(784, t)) +
                        Burst(t, .11f, .04f) * (.28f * Wave(363, t) + .18f * smooth),
                    Cue.Slide => Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .61f)) * (.2f * smooth + .14f * Wave(92, t)) +
                        Burst(t, .6f, .04f) * (.34f * Wave(81, t) + .22f * smooth),
                    Cue.Relay => Burst(t, .007f, .035f) * (.28f * smooth + .20f * Wave(420, t)) +
                        Burst(t, .08f, .035f) * .20f * Wave(612, t),
                    Cue.Bundle => Burst(t, .01f, .05f) * (.35f * smooth + .42f * Wave(66, t)) +
                        Burst(t, .095f, .05f) * .20f * smooth,
                    Cue.Chime => .24f * (Burst(t, .02f, .15f) * Wave(528, t) + Burst(t, .155f, .18f) * Wave(704, t)),
                    Cue.Alarm => (Burst(t, .03f, .24f) + Burst(t, .5f, .24f)) *
                        (.25f * Wave(457, t) + .14f * Wave(708, t)),
                    _ => (.09f * Wave(55, t) + .046f * Wave(110, t) + .022f * Wave(165, t)) *
                        (.82f + .18f * Wave(.5f, t))
                };
                samples[i] = Mathf.Clamp(value, -1, 1);
            }
            var clip = AudioClip.Create("OH_" + cue, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            Clips[index] = clip;
            return clip;
        }

        private static float Footfall(float t, float noise, float pitch, float weight) =>
            weight * (Burst(t, .004f, .031f) * (Wave(pitch, t) + .60f * noise) +
                Burst(t, .066f, .046f) * (.37f * Wave(pitch * .68f, t) + .62f * noise));

        private static float Burst(float t, float start, float tail)
        {
            float elapsed = t - start;
            return elapsed < 0 ? 0 : Mathf.Min(1, elapsed * 230) * Mathf.Exp(-elapsed / tail);
        }

        private static float Wave(float hz, float t) => Mathf.Sin(2 * Mathf.PI * hz * t);
    }
}
