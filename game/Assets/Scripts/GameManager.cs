using System.Collections;
using System.Collections.Generic;
using System.Text;
using JuegoChoques.Audio;
using JuegoChoques.Core;
using JuegoChoques.Visuals;
using UnityEngine;
using UnityEngine.Networking;

namespace JuegoChoques
{
    /// <summary>Crea el mundo por código, controla la partida y dibuja el HUD.</summary>
    public class GameManager : MonoBehaviour
    {
        const float TrackLength = 600f;
        const string ApiUrl = "http://localhost:5080/scores";

        static readonly string[] CarNames = { "Rayo GT", "Cumbre 4x4", "Colibrí R" };
        static readonly float[] CarSpeeds = { 34f, 26f, 30f };
        static readonly int[] CarValues = { 60000, 45000, 30000 };

        Transform world, showcase;
        CarController car;
        Rigidbody carBody;
        ChaseCamera chase;
        GameAudio sound;
        CrashEffects effects;
        string result;
        string apiStatus = "";
        Transform truck, tank;
        MissionState mission;
        float missionShownAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => new GameObject("GameManager").AddComponent<GameManager>();

        void Start()
        {
            Scenery.Build(TrackLength);
            effects = new GameObject("Effects").AddComponent<CrashEffects>();
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
                cam.tag = "MainCamera";
            }
            chase = cam.gameObject.AddComponent<ChaseCamera>();
            sound = cam.gameObject.AddComponent<GameAudio>();
            ShowCars();
        }

        // Los tres carros en la vía mientras se elige uno.
        void ShowCars()
        {
            showcase = new GameObject("Showcase").transform;
            for (int i = 0; i < CarNames.Length; i++)
            {
                var root = new GameObject(CarNames[i]).transform;
                root.SetParent(showcase, false);
                root.position = new Vector3(-3.1f + i * 3.1f, 0.5f, 10f + Mathf.Abs(i - 1) * 0.8f);
                root.rotation = Quaternion.Euler(0f, 205f, 0f);
                CarModel.Build(i, root, new List<Transform>());
            }
            chase.Showcase();
        }

        void StartRun(int index)
        {
            if (showcase != null) Destroy(showcase.gameObject);
            if (world != null) Destroy(world.gameObject);
            world = new GameObject("World").transform;
            result = null;
            apiStatus = "";
            mission = MissionState.Pending;
            effects.Clear();
            BuildFinishLine();

            car = BuildCar(index);
            chase.Follow(carBody);
            sound.Follow(car, carBody);
            Transform firstTruck = BuildObstacle("Truck 1", new Vector3(3, 2, 60), new Vector3(3, 3.6f, 12), 10f);
            HeavyVehicles.Truck(firstTruck, new Color(0.7f, 0.04f, 0.03f), new Color(0.03f, 0.13f, 0.5f), 10f);
            truck = firstTruck.parent;
            // Sale en el metro 178 para cruzarse con el camión justo cuando llega el carro.
            Transform tankVisual = BuildObstacle("Tank", new Vector3(-3f, 1.3f, 178), new Vector3(4, 2.4f, 7), -8f);
            HeavyVehicles.Tank(tankVisual);
            tank = tankVisual.parent;
            HeavyVehicles.Truck(BuildObstacle("Truck 2", new Vector3(2.5f, 2, 460), new Vector3(3, 3.6f, 12), -12f),
                new Color(0.9f, 0.45f, 0.05f), new Color(0.55f, 0.06f, 0.05f), 12f);
        }

        // Cuadros pintados en el piso: sin collider para que no cuenten como choque.
        void BuildFinishLine()
        {
            var mesh = new MeshBuilder();
            for (int x = 0; x < 10; x++)
                for (int z = 0; z < 3; z++)
                    mesh.Box(new Vector3(-4.5f + x, 0.018f, TrackLength - 1f + z), new Vector3(1f, 0.01f, 1f),
                        new Finish((x + z) % 2 == 0 ? Color.white : new Color(0.03f, 0.03f, 0.03f)));
            mesh.ToObject("Finish", world, Materials.Prop);
        }

        CarController BuildCar(int index)
        {
            var root = new GameObject(CarNames[index]);
            root.transform.SetParent(world, false);
            root.transform.position = new Vector3(2.5f, 0.55f, 5f);
            var collider = root.AddComponent<BoxCollider>();
            collider.size = new Vector3(2f, 1f, 4f);
            carBody = root.AddComponent<Rigidbody>();
            carBody.mass = 1200f;
            carBody.centerOfMass = new Vector3(0, -0.4f, 0);
            carBody.collisionDetectionMode = CollisionDetectionMode.Continuous;
            carBody.interpolation = RigidbodyInterpolation.Interpolate;

            var controller = root.AddComponent<CarController>();
            controller.maxSpeed = CarSpeeds[index];
            controller.value = CarValues[index];

            CarLook look = CarModel.Build(index, root.transform, controller.parts);
            controller.Crashed += (point, normal, speed) =>
            {
                look.Dent(point, normal, speed);
                effects.Impact(point, normal, speed, carBody.linearVelocity);
                chase.Shake(speed);
                sound.Crash(speed);
            };
            return controller;
        }

        // Devuelve el contenedor visual, orientado hacia donde avanza.
        Transform BuildObstacle(string name, Vector3 position, Vector3 size, float speed)
        {
            var go = new GameObject(name);
            go.transform.SetParent(world, false);
            go.transform.localPosition = position;
            go.AddComponent<BoxCollider>().size = size;
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            go.AddComponent<Obstacle>().speed = speed;
            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            visual.localRotation = Quaternion.Euler(0f, speed < 0f ? 180f : 0f, 0f);
            return visual;
        }

        void Update()
        {
            if (car == null) return;

            float throttle = 0f, steer = 0f;
#if ENABLE_LEGACY_INPUT_MANAGER
            throttle = Input.GetAxisRaw("Vertical");
            steer = Input.GetAxisRaw("Horizontal");
            foreach (var touch in Input.touches)
            {
                // Izquierda y derecha giran; tocar acelera.
                throttle = 1f;
                steer = touch.position.x < Screen.width / 2f ? -1f : 1f;
            }
#elif ENABLE_INPUT_SYSTEM
            var keys = UnityEngine.InputSystem.Keyboard.current;
            if (keys != null)
            {
                throttle = keys.upArrowKey.isPressed ? 1f : keys.downArrowKey.isPressed ? -1f : 0f;
                steer = keys.rightArrowKey.isPressed ? 1f : keys.leftArrowKey.isPressed ? -1f : 0f;
            }
#endif
            car.Throttle = result == null ? throttle : 0f;
            car.Steer = result == null ? steer : 0f;

            if (result != null) return;
            UpdateMission();
            if (car.transform.position.y < -8f) Finish("Caíste al barranco");
            else if (car.Wrecked) Finish("Carro inservible");
            else if (car.transform.position.z >= TrackLength) Finish("¡Llegaste!");
        }

        void LateUpdate()
        {
            if (car != null) effects.Trail(car.transform, carBody.linearVelocity, (float)car.Damage / car.value);
        }

        void UpdateMission()
        {
            MissionState before = mission;
            mission = MissionRules.Update(mission, car.transform.position.z, car.Damage, truck.position.z, tank.position.z);
            if (mission == before) return;
            missionShownAt = Time.time;
            if (mission == MissionState.Passed) sound.MissionPassed();
        }

        int CurrentScore =>
            DamageCalculator.Score(car.transform.position.z, car.Damage, car.value);

        void Finish(string reason)
        {
            result = $"{reason}  Puntaje: {CurrentScore}";
            StartCoroutine(SendScore(car.name, CurrentScore, car.Damage));
        }

        [System.Serializable]
        class ScoreDto { public string player; public string car; public int score; public int damage; }

        IEnumerator SendScore(string carName, int score, int damage)
        {
            string json = JsonUtility.ToJson(new ScoreDto { player = "Invitado", car = carName, score = score, damage = damage });
            using (var request = new UnityWebRequest(ApiUrl, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                yield return request.SendWebRequest();
                apiStatus = request.result == UnityWebRequest.Result.Success ? "Puntaje enviado" : "API sin conexión";
            }
        }

        void OnGUI()
        {
            float scale = Mathf.Min(Screen.height / 720f, Screen.width / 420f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale, height = Screen.height / scale;

            if (car != null)
            {
                float ratio = (float)car.Damage / car.value;
                Color cost = ratio < 0.2f ? new Color(0.25f, 1f, 0.3f) : ratio < 0.5f ? new Color(1f, 0.88f, 0.15f) : new Color(1f, 0.16f, 0.2f);
                Outlined(new Rect(0, 24, width, 44), "COSTO DE DAÑOS", 34, Color.white);
                Outlined(new Rect(0, 66, width, 46), $"${car.Damage:N0}", 38, cost);
                MissionBanner(width);
                if (result == null) return;
                Outlined(new Rect(0, 200, width, 44), result, 28, new Color(1f, 0.7f, 0.15f));
                Outlined(new Rect(0, 246, width, 34), apiStatus, 22, Color.white);
            }
            else
            {
                Outlined(new Rect(0, 50, width, 64), "JUEGO DE CHOQUES", 38, Color.white);
                Outlined(new Rect(0, 112, width, 34), "Elige tu carro", 24, new Color(0.7f, 1f, 0.45f));
            }

            // En fila si la pantalla es ancha; en columna si es vertical.
            bool row = width > 820f;
            for (int i = 0; i < CarNames.Length; i++)
            {
                Rect area = row
                    ? new Rect(width / 2 - 400 + i * 270, height - 110, 260, 62)
                    : new Rect(width / 2 - 140, height - 250 + i * 70, 280, 58);
                if (CarButton(area, CarNames[i])) StartRun(i);
            }
        }

        void MissionBanner(float width)
        {
            float age = Time.time - missionShownAt;
            if (mission == MissionState.Pending)
                Outlined(new Rect(0, 116, width, 30), "MISIÓN: pasa entre el tanque y el camión sin chocar", 18, new Color(0.85f, 0.95f, 1f));
            else if (mission == MissionState.Passed && age < 4f)
            {
                float pop = 1f + Mathf.Max(0f, 0.35f - age) * 1.2f; // entra con un pequeño salto
                Outlined(new Rect(0, 116, width, 52), "¡MISIÓN CUMPLIDA!", Mathf.RoundToInt(40 * pop), new Color(1f, 0.78f, 0.1f));
                Outlined(new Rect(0, 164, width, 30), "Sin un rasguño", 22, Color.white);
            }
            else if (mission == MissionState.Failed && age < 2.5f)
                Outlined(new Rect(0, 116, width, 34), "Misión fallida", 24, new Color(1f, 0.45f, 0.4f));
        }

        static bool CarButton(Rect area, string text)
        {
            bool hover = area.Contains(Event.current.mousePosition);
            GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0.04f, 0.05f, 0.07f, hover ? 0.9f : 0.68f), 0f, 12f);
            GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(1f, 0.7f, 0.15f, hover ? 1f : 0.55f), 2f, 12f);
            Outlined(area, text, 25, Color.white);
            return GUI.Button(area, GUIContent.none, GUIStyle.none);
        }

        // Texto grueso con borde negro.
        static void Outlined(Rect area, string text, int size, Color color)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false };
            float border = Mathf.Max(1.5f, size / 15f);
            style.normal.textColor = style.hover.textColor = new Color(0f, 0f, 0f, 0.9f);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                GUI.Label(new Rect(area.x + Mathf.Cos(angle) * border, area.y + Mathf.Sin(angle) * border, area.width, area.height), text, style);
            }
            style.normal.textColor = style.hover.textColor = color;
            GUI.Label(area, text, style);
        }
    }
}
