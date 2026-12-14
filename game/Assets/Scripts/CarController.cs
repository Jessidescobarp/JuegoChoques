using System;
using System.Collections.Generic;
using JuegoChoques.Core;
using UnityEngine;

namespace JuegoChoques
{
    /// <summary>Conducción arcade y daño del carro del jugador.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CarController : MonoBehaviour
    {
        public float maxSpeed = 30f;
        public int value = 30000;
        public readonly List<Transform> parts = new List<Transform>();
        public int Damage { get; private set; }
        public bool Wrecked => Damage >= value;

        /// <summary>Punto, normal y velocidad de cada choque que cuesta dinero.</summary>
        public event Action<Vector3, Vector3, float> Crashed;

        public float Throttle;
        public float Steer;

        Rigidbody body;

        void Awake() => body = GetComponent<Rigidbody>();

        void FixedUpdate()
        {
            bool grounded = Physics.Raycast(transform.position, -transform.up, 1.2f);
            bool upright = transform.up.y > 0.6f;
            if (!grounded || !upright || Wrecked) return; // en el aire o volcado manda la física

            Vector3 local = transform.InverseTransformDirection(body.linearVelocity);
            local.z = Mathf.MoveTowards(local.z, Throttle * maxSpeed, 18f * Time.fixedDeltaTime);
            local.x = Mathf.MoveTowards(local.x, 0f, 25f * Time.fixedDeltaTime);
            body.linearVelocity = transform.TransformDirection(local);

            float turn = Steer * 70f * Mathf.Clamp(local.z / 10f, -1f, 1f);
            body.MoveRotation(body.rotation * Quaternion.Euler(0f, turn * Time.fixedDeltaTime, 0f));
        }

        void OnCollisionEnter(Collision collision)
        {
            // Pon aquí un punto de interrupción para depurar los choques.
            // Solo cuenta la velocidad contra la superficie, no el rodar sobre ella.
            Vector3 normal = collision.GetContact(0).normal;
            float speed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, normal));
            int cost = DamageCalculator.ImpactCost(speed, value);
            if (cost == 0) return;
            Damage = DamageCalculator.Accumulate(Damage, cost, value);
            Crashed?.Invoke(collision.GetContact(0).point, normal, speed);
            DetachParts(1 + cost * 4 / value);
        }

        void DetachParts(int count)
        {
            while (count-- > 0 && parts.Count > 0)
            {
                int i = UnityEngine.Random.Range(0, parts.Count);
                Transform part = parts[i];
                parts.RemoveAt(i);
                part.SetParent(transform.parent, true);
                // Las piezas sueltas no vuelven a chocar contra su propio carro.
                Physics.IgnoreCollision(part.gameObject.AddComponent<BoxCollider>(), GetComponent<Collider>());
                var rb = part.gameObject.AddComponent<Rigidbody>();
                rb.mass = 20f;
                rb.linearVelocity = body.linearVelocity + UnityEngine.Random.insideUnitSphere * 6f + Vector3.up * 4f;
                rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 8f;
            }
        }
    }
}
