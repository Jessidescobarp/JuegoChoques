namespace JuegoChoques.Core
{
    public enum MissionState
    {
        Pending,
        Passed,
        Failed,
    }

    /// <summary>
    /// Misión del cruce: pasar entre el tanque y el camión sin un rasguño.
    /// Se decide cuando la parte trasera del carro deja atrás al tanque.
    /// C# puro, sin Unity, para poder probarla.
    /// </summary>
    public static class MissionRules
    {
        public const float CarHalfLength = 2f;
        public const float TruckHalfLength = 6f;
        public const float TankHalfLength = 3.5f;

        /// <summary>Distancia máxima entre el carro y el camión al cruzar el tanque para que cuente como pasar entre ellos.</summary>
        public const float MaxGap = 25f;

        /// <param name="state">Estado actual; Passed y Failed no cambian más.</param>
        /// <param name="carZ">Centro del carro en la vía.</param>
        /// <param name="damage">Costo de daños acumulado.</param>
        /// <param name="truckZ">Centro del camión que va en el mismo sentido.</param>
        /// <param name="tankZ">Centro del tanque que viene de frente.</param>
        public static MissionState Update(MissionState state, float carZ, int damage, float truckZ, float tankZ)
        {
            if (state != MissionState.Pending) return state;
            if (damage > 0) return MissionState.Failed;
            if (carZ - CarHalfLength <= tankZ + TankHalfLength) return MissionState.Pending;

            // El carro acaba de dejar atrás al tanque: el camión tiene que estar a su lado o justo detrás.
            bool besideOrAhead = carZ + CarHalfLength >= truckZ - TruckHalfLength;
            bool close = carZ - truckZ <= MaxGap;
            return besideOrAhead && close ? MissionState.Passed : MissionState.Failed;
        }
    }
}
