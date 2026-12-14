using System;

namespace JuegoChoques.Core
{
    /// <summary>Reglas de daño y puntaje. C# puro, sin Unity, para poder probarlas.</summary>
    public static class DamageCalculator
    {
        public const float MinImpactSpeed = 3f;

        /// <summary>Costo de un impacto. Crece con el cuadrado de la velocidad relativa (m/s).</summary>
        public static int ImpactCost(float speed, int carValue)
        {
            if (speed < MinImpactSpeed || carValue <= 0) return 0;
            double ratio = Math.Min(1.0, speed * speed / 1600.0);
            return (int)Math.Round(carValue * ratio);
        }

        public static int Accumulate(int current, int impact, int carValue) =>
            Math.Min(carValue, current + impact);

        public static int Score(float distance, int damage, int carValue)
        {
            if (carValue <= 0) return 0;
            double health = 1.0 - Math.Min(1.0, (double)damage / carValue);
            return (int)Math.Round(Math.Max(0f, distance) * (1.0 + health));
        }
    }
}
