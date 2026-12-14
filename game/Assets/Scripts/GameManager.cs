using System.Collections;
using System.Text;
using JuegoChoques.Core;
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
        static readonly Color[] CarColors = { Color.blue, new Color(0.25f, 0.45f, 0.2f), Color.red };

        Transform world;
        CarController car;
        Camera cam;
        string result;
        string apiStatus = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => new GameObject("GameManager").AddComponent<GameManager>();

        void Start()
        {
            cam = Camera.main;
            if (cam == null) cam = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.65f, 0.95f);
            if (FindAnyLight() == null)
            {
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }
        }

        static Light FindAnyLight() => Object.FindAnyObjectByType<Light>();

        void StartRun(int index)
        {
            if (world != null) Destroy(world.gameObject);
            world = new GameObject("World").transform;
            result = null;
            apiStatus = "";

            float middle = TrackLength / 2f;
            Box("Road", new Vector3(0, -0.5f, middle), new Vector3(12, 1, TrackLength + 40), Color.gray);
            Decoration("Line", new Vector3(0, 0.01f, middle), new Vector3(0.25f, 0.01f, TrackLength), Color.yellow);
            Box("Mountain", new Vector3(10, 4, middle), new Vector3(8, 10, TrackLength + 40), new Color(0.75f, 0.55f, 0.3f));
            Box("Valley", new Vector3(-30, -25, middle), new Vector3(48, 1, TrackLength + 40), new Color(0.2f, 0.35f, 0.2f));
            Decoration("Finish", new Vector3(0, 0.02f, TrackLength), new Vector3(12, 0.01f, 2), Color.white);

            car = BuildCar(index);
            BuildObstacle("Truck 1", new Vector3(3, 2, 60), new Vector3(3, 3.6f, 12), 10f, Color.blue);
            BuildObstacle("Tank", new Vector3(-2.5f, 1.3f, 220), new Vector3(4, 2.4f, 7), -8f, new Color(0.3f, 0.35f, 0.2f));
            BuildObstacle("Truck 2", new Vector3(2.5f, 2, 460), new Vector3(3, 3.6f, 12), -12f, Color.red);
        }

        GameObject Box(string name, Vector3 position, Vector3 scale, Color color, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent != null ? parent : world, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material.color = color;
            return go;
        }

        // Marcas pintadas en el piso: sin collider para que no cuenten como choque.
        void Decoration(string name, Vector3 position, Vector3 scale, Color color) =>
            Destroy(Box(name, position, scale, color).GetComponent<Collider>());

        CarController BuildCar(int index)
        {
            var root = new GameObject(CarNames[index]);
            root.transform.SetParent(world, false);
            root.transform.position = new Vector3(2.5f, 0.55f, 5f);
            var collider = root.AddComponent<BoxCollider>();
            collider.size = new Vector3(2f, 1f, 4f);
            var body = root.AddComponent<Rigidbody>();
            body.mass = 1200f;
            body.centerOfMass = new Vector3(0, -0.4f, 0);
            body.collisionDetectionMode = CollisionDetectionMode.Continuous;

            var controller = root.AddComponent<CarController>();
            controller.maxSpeed = CarSpeeds[index];
            controller.value = CarValues[index];

            Box("Chassis", Vector3.zero, new Vector3(2, 0.6f, 4), CarColors[index], root.transform)
                .GetComponent<Collider>().enabled = false;

            Part(controller, "Cabin", new Vector3(0, 0.6f, -0.3f), new Vector3(1.8f, 0.6f, 1.8f), CarColors[index]);
            Part(controller, "Hood", new Vector3(0, 0.38f, 1.3f), new Vector3(1.8f, 0.15f, 1.2f), CarColors[index]);
            Part(controller, "Spoiler", new Vector3(0, 0.6f, -1.9f), new Vector3(1.9f, 0.1f, 0.3f), Color.black);
            foreach (float x in new[] { -1.05f, 1.05f })
                foreach (float z in new[] { -1.3f, 1.3f })
                    Part(controller, "Wheel", new Vector3(x, -0.2f, z), new Vector3(0.3f, 0.7f, 0.7f), Color.black);
            return controller;
        }

        void Part(CarController owner, string name, Vector3 position, Vector3 scale, Color color)
        {
            var go = Box(name, position, scale, color, owner.transform);
            DestroyImmediate(go.GetComponent<Collider>()); // recibe collider al desprenderse
            owner.parts.Add(go.transform);
        }

        void BuildObstacle(string name, Vector3 position, Vector3 scale, float speed, Color color)
        {
            var go = Box(name, position, scale, color);
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            go.AddComponent<Obstacle>().speed = speed;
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
            if (car.transform.position.y < -8f) Finish("Caíste al barranco");
            else if (car.Wrecked) Finish("Carro inservible");
            else if (car.transform.position.z >= TrackLength) Finish("¡Llegaste!");
        }

        void LateUpdate()
        {
            if (car == null) return;
            Vector3 target = car.transform.position;
            cam.transform.position = Vector3.Lerp(cam.transform.position, target + new Vector3(0, 5, -11), 8f * Time.deltaTime);
            cam.transform.LookAt(target + Vector3.forward * 4f);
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
            float scale = Screen.height / 720f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale;
            var title = new GUIStyle(GUI.skin.label) { fontSize = 32, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };

            if (car != null)
            {
                float ratio = (float)car.Damage / car.value;
                GUI.Label(new Rect(0, 20, width, 40), "COSTO DE DAÑOS", title);
                title.normal.textColor = ratio < 0.2f ? Color.green : ratio < 0.5f ? Color.yellow : Color.red;
                GUI.Label(new Rect(0, 60, width, 40), $"${car.Damage:N0}", title);
                title.normal.textColor = Color.white;
                if (result == null) return;
                GUI.Label(new Rect(0, 180, width, 40), result, title);
                GUI.Label(new Rect(0, 220, width, 40), apiStatus, title);
            }

            for (int i = 0; i < CarNames.Length; i++)
                if (GUI.Button(new Rect(width / 2 - 140, 290 + i * 70, 280, 55), CarNames[i]))
                    StartRun(i);
        }
    }
}
