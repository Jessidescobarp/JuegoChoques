using System;

namespace JuegoChoques.Audio
{
    /// <summary>
    /// Cómo suenan el motor, el viento y los choques según la velocidad.
    /// Puro C# para poder probarlo sin Unity.
    /// </summary>
    public static class AudioMix
    {
        static float Clamp01(float x) => Math.Max(0f, Math.Min(1f, x));

        /// <summary>Tono del motor: ralentí 0,6 y hasta 2,1 a tope; acelerar lo sube un poco.</summary>
        public static float EnginePitch(float speed, float maxSpeed, float throttle)
        {
            float t = maxSpeed > 0f ? Clamp01(speed / maxSpeed) : 0f;
            return 0.6f + 1.4f * t + 0.1f * Clamp01(Math.Abs(throttle));
        }

        /// <summary>Volumen del motor: suena en ralentí y más fuerte al acelerar.</summary>
        public static float EngineVolume(float throttle) => 0.25f + 0.3f * Clamp01(Math.Abs(throttle));

        /// <summary>Viento: casi nada parado, crece con el cuadrado de la velocidad.</summary>
        public static float WindVolume(float speed, float maxSpeed)
        {
            float t = maxSpeed > 0f ? Clamp01(speed / maxSpeed) : 0f;
            return 0.06f + 0.45f * t * t;
        }

        /// <summary>Volumen del choque según la fuerza del impacto en m/s: 0 si es un roce.</summary>
        public static float CrashVolume(float impactSpeed)
        {
            if (impactSpeed < 1f) return 0f;
            return 0.25f + 0.75f * Clamp01((impactSpeed - 1f) / 19f);
        }

        /// <summary>Los golpes fuertes suenan más graves.</summary>
        public static float CrashPitch(float impactSpeed) => 1.15f - 0.35f * Clamp01(impactSpeed / 20f);
    }
}
