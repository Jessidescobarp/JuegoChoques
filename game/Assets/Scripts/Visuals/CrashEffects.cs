using UnityEngine;

namespace JuegoChoques.Visuals
{
    /// <summary>Chispas, polvo y humo.</summary>
    public class CrashEffects : MonoBehaviour
    {
        static readonly Color Dust = new Color(0.72f, 0.58f, 0.4f, 0.5f);

        ParticleSystem sparks, dust, smoke;
        float smokeDebt, dustDebt;

        void Awake()
        {
            sparks = Create("Sparks", 1f, 0f, 2.2f, 0f);
            var look = sparks.GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Stretch;
            look.velocityScale = 0.035f;
            look.lengthScale = 1.5f;
            dust = Create("Dust", 10f, 1f, 0.03f, 2.6f);
            smoke = Create("Smoke", 10f, 1f, -0.12f, 3.2f);
        }

        ParticleSystem Create(string label, float destinationBlend, float noise, float gravity, float growth)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            var main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            main.maxParticles = 900;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;

            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(growth > 0f ? 0f : 1f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            if (growth > 0f)
            {
                var size = system.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(growth, AnimationCurve.EaseInOut(0f, 0.35f, 1f, 1f));
                var drag = system.limitVelocityOverLifetime;
                drag.enabled = true;
                drag.limit = 1000f;
                drag.drag = 1.6f;
            }

            Material material = Materials.Create("Puff");
            material.SetFloat("_Dst", destinationBlend);
            material.SetFloat("_Noise", noise);
            var look = go.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = material;
            look.maxParticleSize = 2f;
            system.Play();
            return system;
        }

        public void Impact(Vector3 point, Vector3 normal, float speed, Vector3 carVelocity)
        {
            float force = Mathf.Clamp01(speed / 25f);
            for (int i = 0; i < 20 + 120 * force; i++)
                Emit(sparks, point, carVelocity * 0.5f + (normal + Random.onUnitSphere) * Random.Range(3f, 7f + 13f * force),
                    Random.Range(0.03f, 0.075f), Random.Range(0.25f, 0.9f), new Color(1f, Random.Range(0.45f, 0.85f), 0.2f));
            for (int i = 0; i < 6 + 34 * force; i++)
                Emit(dust, point + Random.insideUnitSphere, carVelocity * 0.35f + Random.insideUnitSphere * (2f + 7f * force) + Vector3.up * 1.5f,
                    Random.Range(0.6f, 1.5f), Random.Range(0.9f, 2.4f), Dust);
            for (int i = 0; i < 12 * force; i++)
                Emit(smoke, point, carVelocity * 0.4f + Random.insideUnitSphere * 3f, Random.Range(0.4f, 0.9f), Random.Range(1f, 2f),
                    new Color(0.85f, 0.85f, 0.87f, 0.4f));
        }

        /// <summary>Humo del motor según el daño y polvo al pisar la berma.</summary>
        public void Trail(Transform car, Vector3 velocity, float damageRatio)
        {
            if (damageRatio > 0.35f)
            {
                smokeDebt += Time.deltaTime * Mathf.Lerp(10f, 34f, damageRatio);
                float shade = Mathf.Lerp(0.75f, 0.12f, damageRatio);
                for (; smokeDebt > 1f; smokeDebt--)
                    Emit(smoke, car.TransformPoint(Random.Range(-0.5f, 0.5f), 0.3f, 1.4f),
                        velocity * 0.45f + Vector3.up * 1.6f + Random.insideUnitSphere * 0.5f,
                        Random.Range(0.35f, 0.7f), Random.Range(1.2f, 2.6f), new Color(shade, shade, shade, 0.45f));
            }
            bool offRoad = Mathf.Abs(car.position.x) > 4.2f && velocity.sqrMagnitude > 16f;
            if (!offRoad) return;
            dustDebt += Time.deltaTime * 45f;
            for (; dustDebt > 1f; dustDebt--)
                Emit(dust, car.TransformPoint(Random.value < 0.5f ? -0.9f : 0.9f, -0.4f, -1.5f),
                    velocity * 0.2f + Random.insideUnitSphere + Vector3.up, Random.Range(0.4f, 0.9f), Random.Range(0.7f, 1.6f), Dust);
        }

        public void Clear()
        {
            sparks.Clear();
            dust.Clear();
            smoke.Clear();
        }

        static void Emit(ParticleSystem system, Vector3 position, Vector3 velocity, float size, float life, Color color)
        {
            system.Emit(new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size,
                startLifetime = life,
                startColor = color,
                rotation = Random.Range(0f, 360f),
            }, 1);
        }
    }
}
