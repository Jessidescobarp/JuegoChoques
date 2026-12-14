using UnityEngine;
using UnityEngine.Rendering;

namespace JuegoChoques.Visuals
{
    /// <summary>Sigue al carro, abre el ángulo con la velocidad y tiembla en los choques.</summary>
    [RequireComponent(typeof(Camera))]
    public class ChaseCamera : MonoBehaviour
    {
        Camera cam;
        Material grade;
        ReflectionProbe reflections;
        Rigidbody target;
        Vector3 heading = Vector3.forward, position, look;
        float shake, lift, nextReflection;

        void Awake()
        {
            cam = GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = true;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 1800f;
            grade = Materials.Create("Grade");

            reflections = new GameObject("Reflections").AddComponent<ReflectionProbe>();
            reflections.mode = ReflectionProbeMode.Realtime;
            reflections.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            reflections.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            reflections.resolution = 128;
            reflections.size = new Vector3(400f, 200f, 400f);
            reflections.farClipPlane = 500f;
            reflections.cullingMask = 1; // solo el entorno, no el propio carro
            reflections.shadowDistance = 0f;
        }

        /// <summary>Plano del menú, frente a los carros en exhibición.</summary>
        public void Showcase()
        {
            target = null;
            reflections.transform.position = new Vector3(0f, 1.5f, 9f);
        }

        public void Follow(Rigidbody body)
        {
            target = body;
            heading = Vector3.forward;
            position = body.position + new Vector3(0f, 2.9f, -7.6f);
            look = body.position;
            shake = lift = 0f;
        }

        public void Shake(float speed) => shake = Mathf.Clamp01(shake + speed / 28f);

        void LateUpdate()
        {
            if (Time.time >= nextReflection)
            {
                nextReflection = Time.time + 0.35f;
                if (target != null) reflections.transform.position = target.position + Vector3.up * 1.2f;
                reflections.RenderProbe();
            }

            if (target == null)
            {
                float sway = Mathf.Sin(Time.time * 0.25f);
                transform.position = new Vector3(-1.2f + sway * 1.6f, 1.5f, 1.2f);
                transform.LookAt(new Vector3(0.2f, 0.75f, 10f));
                cam.fieldOfView = Screen.width > Screen.height ? 48f : 75f;
                return;
            }

            Vector3 velocity = target.linearVelocity;
            var flat = new Vector3(velocity.x, 0f, velocity.z);
            Vector3 wanted = flat.magnitude > 4f ? flat.normalized : heading;
            if (Vector3.Dot(wanted, heading) < -0.2f) wanted = heading; // en un trompo no da la vuelta
            heading = Vector3.Slerp(heading, wanted, 1f - Mathf.Exp(-3f * Time.deltaTime)).normalized;

            Vector3 car = target.transform.position;
            Vector3 goal = car - heading * 6.1f + Vector3.up * 2.3f;
            position = Vector3.Lerp(position, goal, 1f - Mathf.Exp(-11f * Time.deltaTime));
            if (car.y > -3f) position.x = Mathf.Clamp(position.x, -11f, 5.2f); // no entra en la roca
            position.y = Mathf.Max(position.y, Scenery.Height(position.x, position.z) + 1.4f);
            lift = Mathf.Lerp(lift, HeightAboveTraffic(), 1f - Mathf.Exp(-9f * Time.deltaTime));
            look = Vector3.Lerp(look, car + heading * 3.5f + Vector3.up * 0.9f, 1f - Mathf.Exp(-14f * Time.deltaTime));

            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 1.3f);
            float power = shake * shake, t = Time.time * 24f;
            var jitter = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, Mathf.PerlinNoise(t, t) - 0.5f);
            transform.position = position + Vector3.up * lift + jitter * (power * 1.1f);
            transform.rotation = Quaternion.LookRotation(look - transform.position) * Quaternion.Euler(jitter * (power * 14f));
            float wide = Mathf.Lerp(50f, 64f, flat.magnitude / 36f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, wide, 1f - Mathf.Exp(-4f * Time.deltaTime));
        }

        // Si un camión ocupa el lugar de la cámara, sube por encima de él.
        float HeightAboveTraffic()
        {
            float needed = 0f;
            foreach (Collider other in Physics.OverlapSphere(position, 1.6f))
                if (other.GetComponent<Obstacle>() != null) needed = Mathf.Max(needed, other.bounds.max.y + 1.2f - position.y);
            return needed;
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination) => Graphics.Blit(source, destination, grade);
    }
}
