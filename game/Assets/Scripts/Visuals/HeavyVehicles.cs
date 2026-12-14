using UnityEngine;

namespace JuegoChoques.Visuals
{
    /// <summary>Camión con remolque y tanque. Miran hacia +Z; el origen es el centro del collider.</summary>
    public static class HeavyVehicles
    {
        static readonly Finish Dark = new Finish(new Color(0.04f, 0.04f, 0.045f), 0.3f);
        static readonly Finish Chrome = new Finish(new Color(0.75f, 0.76f, 0.78f), 0.85f, 1f);
        static readonly Finish Glass = new Finish(new Color(0.03f, 0.04f, 0.05f), 0.95f, 0.2f);
        static readonly Finish Red = new Finish(new Color(0.85f, 0.03f, 0.02f), 0.8f, 0f, 1f);
        static readonly Finish White = new Finish(new Color(0.95f, 0.95f, 0.9f), 0.8f, 0f, 0.8f);

        /// <summary>Camión de 3 x 3.6 x 12 m.</summary>
        public static void Truck(Transform parent, Color cabColor, Color trailerColor, float speed)
        {
            var cab = new Finish(cabColor, 0.8f, 0.2f);
            var trailer = new Finish(trailerColor, 0.55f, 0.1f);
            var stripe = new Finish(new Color(0.92f, 0.92f, 0.9f), 0.5f);
            var mesh = new MeshBuilder();

            // Remolque
            mesh.Box(new Vector3(0f, 0.45f, -2f), new Vector3(2.9f, 2.7f, 7.9f), trailer);
            foreach (int side in new[] { -1, 1 })
            {
                mesh.Box(new Vector3(side * 1.452f, 0.15f, -2f), new Vector3(0.012f, 0.28f, 7.88f), stripe);
                mesh.Box(new Vector3(side * 1.452f, -0.2f, -2f), new Vector3(0.012f, 0.12f, 7.88f), stripe);
                for (int i = 0; i < 9; i++)
                    mesh.Box(new Vector3(side * 1.456f, -0.84f, -5.6f + i * 0.9f), new Vector3(0.02f, 0.07f, 0.45f), i % 2 == 0 ? Red : White);
                mesh.Box(new Vector3(side * 0.72f, 0.45f, -5.96f), new Vector3(1.34f, 2.5f, 0.03f), stripe);
                mesh.Box(new Vector3(side * 0.16f, 0.45f, -5.99f), new Vector3(0.04f, 2.4f, 0.04f), Chrome);
                mesh.Box(new Vector3(side * 1.2f, -1.05f, -5.97f), new Vector3(0.35f, 0.14f, 0.05f), Red);
            }
            mesh.Box(new Vector3(0f, -1.0f, -1.6f), new Vector3(1.1f, 0.3f, 8.6f), Dark);
            mesh.Box(new Vector3(0f, -1.45f, -5.9f), new Vector3(2.5f, 0.12f, 0.1f), Dark);

            // Cabina
            mesh.Box(new Vector3(0f, 0.35f, 3.35f), new Vector3(2.5f, 2.5f, 1.9f), cab);
            mesh.Box(new Vector3(0f, 1.55f, 3.1f), new Vector3(2.3f, 0.5f, 1.5f), cab, Quaternion.Euler(14f, 0f, 0f));
            mesh.Box(new Vector3(0f, -0.35f, 5f), new Vector3(1.9f, 1.2f, 1.7f), cab);
            mesh.Box(new Vector3(0f, 0.8f, 4.31f), new Vector3(2.2f, 0.8f, 0.04f), Glass);
            mesh.Box(new Vector3(0f, -0.35f, 5.87f), new Vector3(1.4f, 1f, 0.06f), Chrome);
            for (int i = 0; i < 6; i++) mesh.Box(new Vector3(0f, -0.75f + i * 0.16f, 5.91f), new Vector3(1.25f, 0.05f, 0.03f), Dark);
            mesh.Box(new Vector3(0f, -1.15f, 5.85f), new Vector3(2.6f, 0.4f, 0.25f), Chrome);
            foreach (int side in new[] { -1, 1 })
            {
                mesh.Box(new Vector3(side * 1.26f, 0.75f, 3.7f), new Vector3(0.04f, 0.7f, 0.8f), Glass);
                mesh.Box(new Vector3(side * 1.12f, -0.55f, 5.5f), new Vector3(0.36f, 0.26f, 0.5f), White);
                mesh.Box(new Vector3(side * 1.15f, -0.8f, 4.9f), new Vector3(0.6f, 0.12f, 1.5f), cab);
                mesh.Box(new Vector3(side * 1.42f, 0.9f, 4.25f), new Vector3(0.12f, 0.6f, 0.22f), Chrome);
                mesh.Cylinder(new Vector3(side * 1.18f, -0.6f, 2.25f), new Vector3(side * 1.18f, 1.75f, 2.25f), 0.1f, 0.1f, 14, Chrome);
                mesh.Cylinder(new Vector3(side * 1.12f, -1.05f, 2.4f), new Vector3(side * 1.12f, -1.05f, 3.9f), 0.32f, 0.32f, 18, Chrome);
            }
            var amber = new Finish(new Color(1f, 0.55f, 0.1f), 0.5f, 0f, 1f);
            for (int i = -2; i <= 2; i++) mesh.Box(new Vector3(i * 0.45f, 1.86f, 3.6f), new Vector3(0.14f, 0.07f, 0.1f), amber);
            mesh.ToObject("Truck body", parent, Materials.Prop);

            foreach (float z in new[] { -5f, -3.9f, 1.6f, 2.6f, 4.9f })
                foreach (int side in new[] { -1, 1 })
                {
                    bool front = z > 4f;
                    GameObject wheel = CarModel.BuildWheel(0.52f, front ? 0.32f : 0.55f, side, new Color(0.7f, 0.7f, 0.72f), parent);
                    wheel.transform.localPosition = new Vector3(side * (front ? 1.2f : 1.12f), -1.46f, z);
                    wheel.AddComponent<Roller>().degreesPerSecond = speed / 0.52f * Mathf.Rad2Deg;
                }
        }

        /// <summary>Tanque de 4 x 2.4 x 7 m.</summary>
        public static void Tank(Transform parent)
        {
            var green = new Finish(new Color(0.2f, 0.24f, 0.12f), 0.22f);
            var moss = new Finish(new Color(0.12f, 0.15f, 0.07f), 0.2f);
            var track = new Finish(new Color(0.08f, 0.075f, 0.065f), 0.25f, 0.4f);
            var mesh = new MeshBuilder();

            mesh.Box(new Vector3(0f, -0.2f, -0.2f), new Vector3(2.5f, 0.8f, 6f), green);
            mesh.Box(new Vector3(0f, 0.05f, 2.75f), new Vector3(3.5f, 0.12f, 1.5f), green, Quaternion.Euler(24f, 0f, 0f));
            mesh.Box(new Vector3(0f, -0.45f, 2.9f), new Vector3(2.5f, 0.9f, 0.5f), moss, Quaternion.Euler(-28f, 0f, 0f));
            mesh.Box(new Vector3(0f, 0.28f, -0.6f), new Vector3(3.7f, 0.2f, 5.4f), green);

            // Torreta
            var turret = new Loft(5f, 0.72f, new Section(-2.2f, 0.4f, 1f, 1.05f), new Section(-1.4f, 0.36f, 1.12f, 1.35f),
                new Section(0.3f, 0.36f, 1.1f, 1.3f), new Section(1.25f, 0.42f, 0.8f, 0.7f));
            turret.Build(mesh, (p, n) => Mathf.PerlinNoise(p.x * 1.4f + 20f, p.z * 1.4f + 20f) > 0.52f ? moss : green);
            mesh.Cylinder(new Vector3(0f, 0.65f, 1f), new Vector3(0f, 0.72f, 3.5f), 0.14f, 0.1f, 16, moss);
            mesh.Cylinder(new Vector3(0f, 0.71f, 3.2f), new Vector3(0f, 0.72f, 3.5f), 0.15f, 0.15f, 16, Dark);
            mesh.Cylinder(new Vector3(-0.5f, 1.05f, -0.6f), new Vector3(-0.5f, 1.2f, -0.6f), 0.32f, 0.3f, 16, moss);
            mesh.Cylinder(new Vector3(0.8f, 1f, -1.6f), new Vector3(0.8f, 2.6f, -1.8f), 0.015f, 0.008f, 6, Dark);

            foreach (int side in new[] { -1, 1 })
            {
                for (int i = 0; i < 5; i++)
                    mesh.Box(new Vector3(side * 1.92f, 0f, -2.6f + i * 1.15f), new Vector3(0.07f, 0.55f, 1.1f), i % 2 == 0 ? green : moss);
                mesh.Box(new Vector3(side * 1.6f, 0.02f, 0f), new Vector3(0.58f, 0.1f, 6.2f), track);
                mesh.Box(new Vector3(side * 1.6f, -1.14f, 0f), new Vector3(0.58f, 0.1f, 5.2f), track);
                foreach (int end in new[] { -1, 1 })
                    mesh.Cylinder(new Vector3(side * 1.31f, -0.56f, end * 2.75f), new Vector3(side * 1.89f, -0.56f, end * 2.75f), 0.6f, 0.6f, 18, track);
                for (int i = 0; i < 24; i++)
                    mesh.Box(new Vector3(side * 1.6f, -1.17f, -2.6f + i * 0.226f), new Vector3(0.6f, 0.07f, 0.08f), track);
                for (int i = 0; i < 6; i++)
                    mesh.Cylinder(new Vector3(side * 1.4f, -0.75f, -2.1f + i * 0.84f), new Vector3(side * 1.86f, -0.75f, -2.1f + i * 0.84f), 0.36f, 0.36f, 18, moss);
                mesh.Box(new Vector3(side * 1.35f, 0.4f, 2.1f), new Vector3(0.2f, 0.14f, 0.1f), White);
            }
            mesh.ToObject("Tank body", parent, Materials.Prop);
        }
    }

    /// <summary>Gira una rueda a velocidad constante.</summary>
    public class Roller : MonoBehaviour
    {
        public float degreesPerSecond;

        void Update() => transform.Rotate(degreesPerSecond * Time.deltaTime, 0f, 0f, Space.Self);
    }
}
