using System;

namespace JuegoChoques.Audio
{
    /// <summary>
    /// Sintetiza los sonidos del juego como muestras mono entre -1 y 1.
    /// No depende de Unity para poder probarse con xUnit.
    /// </summary>
    public static class SoundSynth
    {
        public const int Rate = 44100;
        const float TwoPi = (float)(Math.PI * 2);

        /// <summary>Motor en bucle de 1 s: armónicos de 50 Hz con algo de aspereza.</summary>
        public static float[] Engine()
        {
            var data = new float[Rate];
            var rng = new Random(7);
            // Las frecuencias son múltiplos enteros de 1 Hz, así el bucle empalma sin clic.
            int[] harmonics = { 1, 2, 3, 4, 6, 8 };
            float[] gains = { 1f, 0.7f, 0.45f, 0.3f, 0.15f, 0.08f };
            float rough = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                float s = 0f;
                for (int h = 0; h < harmonics.Length; h++)
                    s += gains[h] * (float)Math.Sin(TwoPi * 50 * harmonics[h] * t + h);
                // Pulso de los cilindros: 25 golpes por segundo.
                float firing = 0.75f + 0.25f * (float)Math.Sin(TwoPi * 25 * t);
                rough += ((float)rng.NextDouble() * 2f - 1f - rough) * 0.08f;
                data[i] = (s * firing * 0.3f + rough * 0.5f);
            }
            return Normalize(data, 0.8f);
        }

        /// <summary>Viento en bucle de 3 s: ruido filtrado que sube y baja.</summary>
        public static float[] Wind()
        {
            int n = Rate * 3;
            var noise = new float[n];
            var rng = new Random(11);
            float low = 0f, lower = 0f;
            for (int i = 0; i < n; i++)
            {
                float white = (float)rng.NextDouble() * 2f - 1f;
                low += (white - low) * 0.05f;
                lower += (low - lower) * 0.05f;
                float t = (float)i / n;
                float gust = 0.6f + 0.4f * (float)Math.Sin(TwoPi * t) * (float)Math.Sin(TwoPi * 2 * t + 1f);
                noise[i] = lower * gust;
            }
            // Mezcla el final con el principio para que el bucle no se note.
            int blend = Rate / 2;
            var data = new float[n - blend];
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = noise[i];
                if (i < blend)
                {
                    float a = (float)i / blend;
                    data[i] = noise[i] * a + noise[n - blend + i] * (1f - a);
                }
            }
            return Normalize(data, 0.7f);
        }

        /// <summary>Choque de 0,9 s: golpe grave, crujido de lámina y chirrido metálico.</summary>
        public static float[] Crash(int seed)
        {
            int n = (int)(Rate * 0.9f);
            var data = new float[n];
            var rng = new Random(seed);
            float[] metal = { 410f, 587f, 863f, 1290f, 1733f };
            float shift = 0.9f + (float)rng.NextDouble() * 0.2f;
            float low = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float thump = (float)Math.Sin(TwoPi * (70f - 30f * t) * t) * (float)Math.Exp(-t * 9f);
                float white = (float)rng.NextDouble() * 2f - 1f;
                low += (white - low) * 0.35f;
                float crunch = low * (float)Math.Exp(-t * 6f) * (0.6f + 0.4f * (float)rng.NextDouble());
                float ring = 0f;
                for (int m = 0; m < metal.Length; m++)
                    ring += (float)Math.Sin(TwoPi * metal[m] * shift * t + m) * (float)Math.Exp(-t * (4f + m * 2f)) / (m + 1);
                data[i] = thump * 1.2f + crunch * 0.9f + ring * 0.35f;
            }
            Fade(data, 0.003f);
            return Normalize(data, 0.95f);
        }

        /// <summary>Aviso de misión cumplida: arpegio ascendente de 1,2 s.</summary>
        public static float[] MissionCue()
        {
            int n = (int)(Rate * 1.2f);
            var data = new float[n];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int k = 0; k < notes.Length; k++)
            {
                int start = (int)(Rate * 0.12f * k);
                for (int i = start; i < n; i++)
                {
                    float t = (float)(i - start) / Rate;
                    float env = Math.Min(1f, t * 200f) * (float)Math.Exp(-t * (k == notes.Length - 1 ? 2.5f : 5f));
                    float f = notes[k];
                    data[i] += env * ((float)Math.Sin(TwoPi * f * t) + 0.3f * (float)Math.Sin(TwoPi * 2 * f * t) + 0.1f * (float)Math.Sin(TwoPi * 3 * f * t));
                }
            }
            Fade(data, 0.01f);
            return Normalize(data, 0.8f);
        }

        // Rampa corta al principio y al final para evitar clics.
        static void Fade(float[] data, float seconds)
        {
            int n = Math.Min(data.Length / 2, (int)(Rate * seconds));
            for (int i = 0; i < n; i++)
            {
                float a = (float)i / n;
                data[i] *= a;
                data[data.Length - 1 - i] *= a;
            }
        }

        static float[] Normalize(float[] data, float peak)
        {
            float max = 0f;
            foreach (float s in data) max = Math.Max(max, Math.Abs(s));
            if (max > 0f)
                for (int i = 0; i < data.Length; i++) data[i] *= peak / max;
            return data;
        }
    }
}
