using System.Collections.Generic;
using UnityEngine;

namespace JuegoChoques.Visuals
{
    /// <summary>Parte visual del carro: ruedas, balanceo y abolladuras. No afecta la física ni el puntaje.</summary>
    public class CarLook : MonoBehaviour
    {
        public class Wheel
        {
            public Transform transform;
            public float radius;
            public bool steers;
            public float spin;
        }

        public readonly List<Wheel> wheels = new List<Wheel>();
        public Transform shell;

        const int MaxDents = 16;
        int dents;

        Rigidbody body;
        CarController car;
        float steer, lastSpeed, pitch, roll;

        void Start()
        {
            body = GetComponent<Rigidbody>();
            car = GetComponent<CarController>();
        }

        void Update()
        {
            if (body == null || car == null) return;
            float speed = Vector3.Dot(body.linearVelocity, transform.forward);
            float smooth = 1f - Mathf.Exp(-8f * Time.deltaTime);
            steer = Mathf.Lerp(steer, car.Steer * 24f, smooth);

            foreach (Wheel wheel in wheels)
            {
                if (wheel.transform == null || wheel.transform.parent != transform) continue;
                wheel.spin = Mathf.Repeat(wheel.spin + Time.deltaTime * speed / wheel.radius * Mathf.Rad2Deg, 360f);
                wheel.transform.localRotation = Quaternion.Euler(0f, wheel.steers ? steer : 0f, 0f) * Quaternion.Euler(wheel.spin, 0f, 0f);
            }

            float acceleration = Time.deltaTime > 0f ? Mathf.Clamp((speed - lastSpeed) / Time.deltaTime, -20f, 20f) : 0f;
            lastSpeed = speed;
            pitch = Mathf.Lerp(pitch, -acceleration * 0.09f, smooth * 0.5f);
            roll = Mathf.Lerp(roll, car.Steer * Mathf.Clamp01(Mathf.Abs(speed) / 15f) * 2.6f, smooth * 0.6f);
            shell.localRotation = Quaternion.Euler(pitch, 0f, roll);
        }

        /// <summary>Hunde la carrocería alrededor del punto de choque.</summary>
        public void Dent(Vector3 point, Vector3 normal, float speed)
        {
            if (dents++ >= MaxDents) return;
            float depth = Mathf.Clamp(speed * 0.018f, 0.04f, 0.5f);
            float radius = Mathf.Lerp(0.7f, 1.7f, Mathf.Clamp01(speed / 30f));
            foreach (MeshFilter filter in shell.GetComponentsInChildren<MeshFilter>())
            {
                Vector3 center = filter.transform.InverseTransformPoint(point);
                Vector3 push = filter.transform.InverseTransformDirection(normal);
                Mesh mesh = filter.sharedMesh;
                Vector3[] vertices = mesh.vertices;
                bool changed = false;
                for (int i = 0; i < vertices.Length; i++)
                {
                    float distance = Vector3.Distance(vertices[i], center);
                    if (distance > radius) continue;
                    float falloff = 1f - distance / radius;
                    // El ruido depende solo de la posición, así las caras vecinas no se separan.
                    Vector3 p = (vertices[i] + filter.transform.localPosition) * 5f;
                    var crumple = new Vector3(Mathf.PerlinNoise(p.y + 9f, p.z + 9f), Mathf.PerlinNoise(p.x + 9f, p.z + 31f), Mathf.PerlinNoise(p.x + 57f, p.y + 9f));
                    crumple -= Vector3.one * 0.5f;
                    vertices[i] += (push * (0.6f + crumple.y) + crumple * 0.7f) * (depth * falloff);
                    changed = true;
                }
                if (!changed) continue;
                mesh.vertices = vertices;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
            }
        }
    }
}
