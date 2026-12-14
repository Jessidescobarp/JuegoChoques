using UnityEngine;

namespace JuegoChoques
{
    /// <summary>Vehículo pesado que avanza a velocidad constante por la vía.</summary>
    public class Obstacle : MonoBehaviour
    {
        public float speed;
        Rigidbody body;

        void Awake() => body = GetComponent<Rigidbody>();

        void FixedUpdate() =>
            body.MovePosition(body.position + Vector3.forward * speed * Time.fixedDeltaTime);
    }
}
