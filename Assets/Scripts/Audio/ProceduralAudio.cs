using UnityEngine;

namespace FoodDelivery.Audio
{
    /// <summary>
    /// Synthesizes small audio clips at runtime (engine loop, horn, UI click, impact
    /// thud) so the game ships with zero binary audio assets and works fully offline.
    /// </summary>
    public static class ProceduralAudio
    {
        const int Rate = 22050;
        static AudioClip engineLoop;
        static AudioClip horn;
        static AudioClip click;
        static AudioClip thud;
        static AudioClip orderChime;
        static AudioClip successChime;
        static AudioClip pickupBlip;
        static AudioClip failBlip;
        static AudioClip rainLoop;
        static AudioClip cityAmbience;
        static AudioClip footstep;
        static AudioClip jumpWhoosh;
        static AudioClip brakeScreech;

        public static AudioClip OrderChime => orderChime != null ? orderChime : orderChime = BuildChime(new[] { 660f, 880f }, 0.09f, 0.5f);
        public static AudioClip SuccessChime => successChime != null ? successChime : successChime = BuildChime(new[] { 523f, 659f, 784f, 1046f }, 0.11f, 0.55f);
        public static AudioClip PickupBlip => pickupBlip != null ? pickupBlip : pickupBlip = BuildChime(new[] { 740f, 988f }, 0.06f, 0.3f);
        public static AudioClip FailBlip => failBlip != null ? failBlip : failBlip = BuildChime(new[] { 320f, 220f }, 0.14f, 0.4f);
        public static AudioClip RainLoop => rainLoop != null ? rainLoop : rainLoop = BuildNoiseLoop("RainLoop", 2f, 0.92f, 0.35f, 301);
        public static AudioClip CityAmbience => cityAmbience != null ? cityAmbience : cityAmbience = BuildNoiseLoop("CityAmbience", 2.5f, 0.985f, 0.45f, 509);
        public static AudioClip Footstep => footstep != null ? footstep : footstep = BuildFootstep();
        public static AudioClip JumpWhoosh => jumpWhoosh != null ? jumpWhoosh : jumpWhoosh = BuildJumpWhoosh();
        public static AudioClip BrakeScreech => brakeScreech != null ? brakeScreech : brakeScreech = BuildBrakeScreech();

        static AudioClip BuildChime(float[] freqs, float noteLength, float volume)
        {
            int total = (int)(Rate * noteLength * freqs.Length);
            var data = new float[total];
            int written = 0;
            foreach (float f in freqs)
            {
                int n = (int)(Rate * noteLength);
                for (int i = 0; i < n && written + i < total; i++)
                {
                    float t = (float)i / Rate;
                    float env = Mathf.Exp(-t * 9f) * Mathf.Min(1f, t / 0.004f);
                    data[written + i] += Mathf.Sin(2f * Mathf.PI * f * t) * volume * env;
                }
                written += (int)(Rate * noteLength * 0.7f);
            }
            var clip = AudioClip.Create("Chime" + freqs[0], total, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip EngineLoop
        {
            get
            {
                if (engineLoop == null) engineLoop = BuildEngineLoop();
                return engineLoop;
            }
        }

        public static AudioClip Horn
        {
            get
            {
                if (horn == null) horn = BuildHorn();
                return horn;
            }
        }

        public static AudioClip Click
        {
            get
            {
                if (click == null) click = BuildClick();
                return click;
            }
        }

        public static AudioClip Thud
        {
            get
            {
                if (thud == null) thud = BuildThud();
                return thud;
            }
        }

        static AudioClip BuildEngineLoop()
        {
            // 2 seconds at 55 Hz fundamental = 110 whole cycles -> seamless loop.
            int samples = Rate * 2;
            var data = new float[samples];
            var rng = new System.Random(1234);
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / Rate;
                float phase = 2f * Mathf.PI * 55f * t;
                float v = 0f;
                for (int h = 1; h <= 6; h++)
                    v += Mathf.Sin(phase * h) / h;
                v *= 0.45f;
                v += ((float)rng.NextDouble() * 2f - 1f) * 0.03f;
                data[i] = Mathf.Clamp(v, -1f, 1f);
            }
            var clip = AudioClip.Create("EngineLoop", samples, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildHorn()
        {
            int samples = (int)(Rate * 0.5f);
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Min(1f, t / 0.01f) * Mathf.Clamp01((0.5f - t) / 0.08f);
                float a = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 420f * t));
                float b = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 523f * t));
                data[i] = (a * 0.22f + b * 0.18f) * env;
            }
            var clip = AudioClip.Create("Horn", samples, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildClick()
        {
            int samples = (int)(Rate * 0.06f);
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Exp(-t * 60f);
                data[i] = Mathf.Sin(2f * Mathf.PI * 900f * t) * 0.35f * env;
            }
            var clip = AudioClip.Create("UIClick", samples, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildThud()
        {
            int samples = (int)(Rate * 0.2f);
            var data = new float[samples];
            var rng = new System.Random(77);
            float brown = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / Rate;
                brown += ((float)rng.NextDouble() * 2f - 1f) * 0.12f;
                brown *= 0.98f;
                data[i] = Mathf.Clamp(brown * 3f, -1f, 1f) * Mathf.Exp(-t * 22f);
            }
            var clip = AudioClip.Create("ImpactThud", samples, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildNoiseLoop(string name, float seconds, float damping, float gain, int seed)
        {
            int samples = Mathf.RoundToInt(Rate * seconds);
            var data = new float[samples];
            var rng = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float n = (float)rng.NextDouble() * 2f - 1f;
                lp = lp * damping + n * (1f - damping);
                data[i] = Mathf.Clamp(lp * gain * 2.5f, -1f, 1f);
            }
            var clip = AudioClip.Create(name, samples, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildFootstep()
        {
            int samples = (int)(Rate * 0.09f);
            var data = new float[samples];
            var rng = new System.Random(91);
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Exp(-t * 48f);
                float thump = Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.35f;
                float grit = ((float)rng.NextDouble() * 2f - 1f) * 0.2f;
                data[i] = Mathf.Clamp((thump + grit) * env, -1f, 1f);
            }
            var clip = AudioClip.Create("Footstep", samples, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildJumpWhoosh()
        {
            int samples = (int)(Rate * 0.16f);
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / Rate;
                float freq = Mathf.Lerp(210f, 440f, t / 0.16f);
                float env = Mathf.Sin(Mathf.PI * (t / 0.16f));
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.22f * env;
            }
            var clip = AudioClip.Create("JumpWhoosh", samples, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildBrakeScreech()
        {
            int samples = (int)(Rate * 0.22f);
            var data = new float[samples];
            var rng = new System.Random(43);
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Sin(Mathf.PI * (t / 0.22f));
                float n = ((float)rng.NextDouble() * 2f - 1f) * 0.15f;
                float squeal = Mathf.Sin(2f * Mathf.PI * 1180f * t) * 0.08f;
                data[i] = Mathf.Clamp((n + squeal) * env, -1f, 1f);
            }
            var clip = AudioClip.Create("BrakeScreech", samples, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
