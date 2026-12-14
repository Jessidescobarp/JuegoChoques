using System;
using System.Collections.Generic;
using UnityEngine;

namespace JuegoChoques.Visuals
{
    /// <summary>Construye los tres carros del juego. Diseños propios, sin marcas.</summary>
    public static class CarModel
    {
        public const float GroundY = -0.5f; // base del collider del carro
        const int CarLayer = 1; // fuera de los reflejos del propio carro

        static readonly Finish Trim = new Finish(new Color(0.035f, 0.035f, 0.04f), 0.35f);
        static readonly Finish Inner = new Finish(new Color(0.07f, 0.065f, 0.06f), 0.15f);
        static readonly Finish Glass = new Finish(new Color(0.03f, 0.04f, 0.05f), 0.95f, 0.2f);
        static readonly Finish Chrome = new Finish(new Color(0.75f, 0.76f, 0.78f), 0.85f, 1f);
        static readonly Finish Rubber = new Finish(new Color(0.045f, 0.045f, 0.045f), 0.12f);
        static readonly Finish TailLight = new Finish(new Color(0.85f, 0.03f, 0.02f), 0.8f, 0f, 1.1f);
        static readonly Finish HeadLight = new Finish(new Color(0.95f, 0.96f, 1f), 0.9f, 0f, 0.9f);
        static readonly Finish Plate = new Finish(new Color(0.85f, 0.85f, 0.8f), 0.4f);

        class Design
        {
            public Color Paint;
            public Loft Body, Cabin;
            public float WheelRadius, WheelWidth, FrontAxle, RearAxle, Pillar, RoofFrom;
            public float MirrorY, LightFrom, LightTo, LightTop;
            public float HoodFrom, HoodTo, DoorFrom, DoorTo, BumperFront, BumperRear;
            public Color Rim;
            public Action<MeshBuilder, MeshBuilder, Finish> Details; // carrocería, pieza trasera
        }

        /// <summary>Crea el carro bajo <paramref name="root"/> y llena la lista de piezas que se pueden desprender.</summary>
        public static CarLook Build(int index, Transform root, List<Transform> parts)
        {
            Design d = index == 0 ? Sport() : index == 1 ? OffRoad() : Hatch();
            var paint = new Finish(d.Paint, 0.86f, 0.25f);
            var look = root.gameObject.AddComponent<CarLook>();
            var shell = new GameObject("Shell").transform;
            shell.SetParent(root, false);
            look.shell = shell;

            Func<Vector3, Vector3, bool> lamp = (p, n) => p.z > d.LightFrom && p.z < d.LightTo && p.y > d.LightTop && Mathf.Abs(p.x) > 0.42f && n.z + n.y > 0.5f;
            Func<Vector3, Vector3, bool> hood = (p, n) => !lamp(p, n) && p.z > d.HoodFrom && p.z < d.HoodTo && n.y > 0.6f && Mathf.Abs(p.x) < 0.74f;
            Func<Vector3, Vector3, bool> door = (p, n) => p.z > d.DoorFrom && p.z < d.DoorTo && Mathf.Abs(n.x) > 0.6f && p.y > -0.24f;
            Func<Vector3, Vector3, bool> front = (p, n) => !lamp(p, n) && p.z > d.BumperFront && p.y < 0.12f;
            Func<Vector3, Vector3, bool> rear = (p, n) => p.z < d.BumperRear && p.y < 0.02f;

            var body = new MeshBuilder();
            d.Body.Build(body, (p, n) =>
            {
                if (lamp(p, n)) return HeadLight;
                if (hood(p, n) || door(p, n) || front(p, n) || rear(p, n)) return Inner;
                return p.y < -0.27f || n.y < -0.5f ? Trim : paint;
            });
            d.Cabin.Build(body, (p, n) =>
            {
                bool roof = n.y > 0.8f && p.z > d.RoofFrom && p.z < d.Pillar + 0.75f;
                bool pillar = Mathf.Abs(n.x) > 0.45f && (Mathf.Abs(p.z - d.Pillar) < 0.05f || p.z < d.RoofFrom);
                return roof || pillar ? paint : Glass;
            }, 0.004f);

            var tail = new MeshBuilder();
            d.Details(body, tail, paint);
            foreach (float z in new[] { d.FrontAxle, d.RearAxle })
                foreach (int side in new[] { -1, 1 })
                {
                    float y = GroundY + d.WheelRadius;
                    float arch = d.WheelRadius + 0.035f;
                    body.Cylinder(new Vector3(side * 0.5f, y + 0.01f, z), new Vector3(side * 0.93f, y + 0.01f, z), arch + 0.02f, arch + 0.06f, 40, paint, -0.55f);
                    body.Cylinder(new Vector3(side * 0.93f, y + 0.01f, z), new Vector3(side * 0.975f, y + 0.01f, z), arch + 0.06f, arch + 0.03f, 40, paint, -0.55f);
                    body.Cylinder(new Vector3(side * 0.6f, y + 0.01f, z), new Vector3(side * 0.982f, y + 0.01f, z), arch, arch, 40, Trim, -0.55f);
                }
            body.ToObject("Body", shell, Materials.Prop);

            AddPanel(d.Body, "Hood", hood, paint, shell, parts);
            AddPanel(d.Body, "Door L", (p, n) => p.x < 0f && door(p, n), paint, shell, parts);
            AddPanel(d.Body, "Door R", (p, n) => p.x > 0f && door(p, n), paint, shell, parts);
            AddPanel(d.Body, "Front bumper", front, paint, shell, parts);
            AddPanel(d.Body, "Rear bumper", rear, paint, shell, parts);
            AddPart(tail, "Tail", shell, parts);
            foreach (int side in new[] { -1, 1 })
            {
                var mirror = new MeshBuilder();
                float z = d.DoorTo - 0.1f;
                mirror.Box(new Vector3(side * 1.02f, d.MirrorY, z), new Vector3(0.2f, 0.11f, 0.1f), paint);
                mirror.Box(new Vector3(side * 1.02f, d.MirrorY, z - 0.052f), new Vector3(0.17f, 0.085f, 0.01f), Chrome);
                mirror.Box(new Vector3(side * 0.86f, d.MirrorY - 0.04f, z), new Vector3(0.22f, 0.03f, 0.05f), Trim);
                AddPart(mirror, "Mirror", shell, parts);
            }

            foreach (float z in new[] { d.FrontAxle, d.RearAxle })
                foreach (int side in new[] { -1, 1 })
                {
                    GameObject wheel = BuildWheel(d.WheelRadius, d.WheelWidth, side, d.Rim, root);
                    wheel.transform.localPosition = new Vector3(side * 0.9f, GroundY + d.WheelRadius, z);
                    look.wheels.Add(new CarLook.Wheel { transform = wheel.transform, radius = d.WheelRadius, steers = z > 0f });
                    parts.Add(wheel.transform);
                }

            foreach (Transform child in root.GetComponentsInChildren<Transform>()) child.gameObject.layer = CarLayer;
            root.gameObject.layer = 0;
            return look;
        }

        static void AddPanel(Loft body, string name, Func<Vector3, Vector3, bool> area, Finish paint, Transform parent, List<Transform> parts)
        {
            var panel = new MeshBuilder();
            body.Build(panel, (p, n) => area(p, n) ? p.y < -0.27f ? Trim : paint : (Finish?)null, 0.014f);
            AddPart(panel, name, parent, parts);
        }

        static void AddPart(MeshBuilder mesh, string name, Transform parent, List<Transform> parts)
        {
            if (mesh.IsEmpty) return;
            Vector3 center = mesh.Recenter();
            GameObject part = mesh.ToObject(name, parent, Materials.Prop);
            part.transform.localPosition = center;
            parts.Add(part.transform);
        }

        /// <summary>Rueda con rin de cinco radios; el eje de giro es X.</summary>
        public static GameObject BuildWheel(float radius, float width, int side, Color rimColor, Transform parent)
        {
            var mesh = new MeshBuilder();
            var rim = new Finish(rimColor, 0.7f, 0.8f);
            Vector3 outward = Vector3.right * side, half = outward * width / 2f;
            mesh.Cylinder(-half * 0.8f, half * 0.8f, radius, radius, 28, Rubber);
            mesh.Cylinder(half * 0.8f, half, radius, radius * 0.9f, 28, Rubber);
            mesh.Cylinder(-half * 0.8f, -half, radius, radius * 0.9f, 28, Rubber);
            mesh.Cylinder(half, half + outward * 0.004f, radius * 0.7f, radius * 0.7f, 28, Inner);
            for (int i = 0; i < 5; i++)
            {
                Quaternion turn = Quaternion.Euler(i * 72f, 0f, 0f);
                mesh.Box(half + outward * 0.012f + turn * new Vector3(0f, radius * 0.35f, 0f), new Vector3(0.03f, radius * 0.7f, radius * 0.17f), rim, turn);
            }
            for (int i = 0; i < 20; i++)
            {
                Quaternion turn = Quaternion.Euler(i * 18f, 0f, 0f);
                mesh.Box(half + outward * 0.01f + turn * new Vector3(0f, radius * 0.69f, 0f), new Vector3(0.04f, radius * 0.06f, radius * 0.23f), rim, turn);
            }
            mesh.Cylinder(half, half + outward * 0.035f, radius * 0.16f, radius * 0.13f, 14, rim);
            return mesh.ToObject("Wheel", parent, Materials.Prop);
        }

        static void Lights(MeshBuilder body, float tailX, float tailY, float tailZ, Vector3 tailSize)
        {
            foreach (int side in new[] { -1, 1 })
            {
                body.Box(new Vector3(side * tailX, tailY, tailZ), tailSize, TailLight);
                body.Box(new Vector3(side * tailX, tailY, tailZ + 0.01f), tailSize + new Vector3(0.05f, 0.05f, 0f), Trim);
            }
        }

        static Design Sport() => new Design
        {
            Paint = new Color(0.02f, 0.28f, 0.85f),
            Rim = new Color(0.72f, 0.42f, 0.18f),
            WheelRadius = 0.335f, WheelWidth = 0.28f, FrontAxle = 1.3f, RearAxle = -1.28f,
            Pillar = -0.35f, RoofFrom = -0.75f, MirrorY = 0.33f, LightFrom = 1.68f, LightTo = 1.98f, LightTop = -0.03f,
            HoodFrom = 0.95f, HoodTo = 1.85f, DoorFrom = -0.6f, DoorTo = 0.75f, BumperFront = 1.8f, BumperRear = -1.8f,
            Body = new Loft(4.2f, 0.9f,
                new Section(-2.08f, -0.24f, 0.24f, 0.88f), new Section(-1.85f, -0.33f, 0.33f, 0.96f), new Section(-1.2f, -0.36f, 0.35f, 0.985f),
                new Section(-0.3f, -0.37f, 0.25f, 0.93f), new Section(0.6f, -0.37f, 0.22f, 0.94f), new Section(1.3f, -0.36f, 0.21f, 0.975f),
                new Section(1.85f, -0.34f, 0.06f, 0.92f), new Section(2.12f, -0.3f, -0.08f, 0.76f)),
            Cabin = new Loft(3f, 0.72f,
                new Section(-1.65f, 0.1f, 0.35f, 0.6f), new Section(-0.95f, 0.1f, 0.58f, 0.78f), new Section(-0.3f, 0.1f, 0.68f, 0.84f),
                new Section(0.25f, 0.1f, 0.6f, 0.83f), new Section(1.05f, 0.08f, 0.23f, 0.74f)),
            Details = (body, tail, paint) =>
            {
                Lights(body, 0.52f, 0.14f, -2.09f, new Vector3(0.55f, 0.05f, 0.03f));
                body.Box(new Vector3(0f, 0.14f, -2.085f), new Vector3(0.5f, 0.03f, 0.03f), TailLight);
                body.Box(new Vector3(0f, -0.02f, -2.1f), new Vector3(0.42f, 0.12f, 0.02f), Plate);
                for (int i = -2; i <= 2; i++) body.Box(new Vector3(i * 0.28f, -0.3f, -2.02f), new Vector3(0.03f, 0.16f, 0.3f), Trim);
                foreach (int side in new[] { -1, 1 })
                {
                    body.Cylinder(new Vector3(side * 0.3f, -0.17f, -1.9f), new Vector3(side * 0.3f, -0.17f, -2.14f), 0.06f, 0.065f, 14, Chrome);
                    body.Box(new Vector3(side * 0.955f, 0.08f, -0.85f), new Vector3(0.06f, 0.2f, 0.36f), Trim, Quaternion.Euler(0f, side * -8f, 0f));
                    body.Box(new Vector3(side * 0.95f, -0.36f, 0f), new Vector3(0.1f, 0.06f, 1.7f), Trim);
                    tail.Box(new Vector3(side * 0.6f, 0.43f, -1.86f), new Vector3(0.05f, 0.2f, 0.14f), Trim);
                    tail.Box(new Vector3(side * 0.94f, 0.55f, -1.9f), new Vector3(0.03f, 0.16f, 0.36f), paint);
                }
                tail.Box(new Vector3(0f, 0.54f, -1.9f), new Vector3(1.86f, 0.035f, 0.32f), paint, Quaternion.Euler(-7f, 0f, 0f));
            },
        };

        static Design OffRoad() => new Design
        {
            Paint = new Color(0.23f, 0.31f, 0.19f),
            Rim = new Color(0.2f, 0.2f, 0.21f),
            WheelRadius = 0.42f, WheelWidth = 0.3f, FrontAxle = 1.28f, RearAxle = -1.25f,
            Pillar = -0.35f, RoofFrom = -1.75f, MirrorY = 0.6f, LightFrom = 9f, LightTo = 9f,
            HoodFrom = 0.95f, HoodTo = 1.8f, DoorFrom = -0.65f, DoorTo = 0.72f, BumperFront = 1.82f, BumperRear = -1.85f,
            Body = new Loft(7f, 0.95f,
                new Section(-2.0f, -0.2f, 0.48f, 0.92f), new Section(-1.8f, -0.24f, 0.52f, 0.96f), new Section(0.75f, -0.24f, 0.5f, 0.96f),
                new Section(1.2f, -0.24f, 0.46f, 0.95f), new Section(1.85f, -0.22f, 0.4f, 0.93f), new Section(2.05f, -0.18f, 0.32f, 0.88f)),
            Cabin = new Loft(6f, 0.84f,
                new Section(-1.96f, 0.4f, 0.98f, 0.9f), new Section(-1.7f, 0.4f, 1.08f, 0.92f), new Section(0.2f, 0.4f, 1.08f, 0.92f),
                new Section(0.45f, 0.4f, 1.0f, 0.92f), new Section(0.95f, 0.4f, 0.52f, 0.9f)),
            Details = (body, tail, paint) =>
            {
                Lights(body, 0.8f, 0.3f, -2.01f, new Vector3(0.16f, 0.26f, 0.03f));
                foreach (int side in new[] { -1, 1 })
                {
                    body.Cylinder(new Vector3(side * 0.64f, 0.19f, 2.0f), new Vector3(side * 0.64f, 0.19f, 2.07f), 0.125f, 0.125f, 24, Trim);
                    body.Cylinder(new Vector3(side * 0.64f, 0.19f, 2.0f), new Vector3(side * 0.64f, 0.19f, 2.085f), 0.1f, 0.1f, 24, HeadLight);
                }
                body.Box(new Vector3(0f, 0.2f, 2.06f), new Vector3(0.85f, 0.16f, 0.03f), Trim);
                body.Box(new Vector3(0f, -0.12f, 2.12f), new Vector3(1.75f, 0.18f, 0.18f), Trim);
                body.Box(new Vector3(0f, -0.12f, -2.08f), new Vector3(1.75f, 0.18f, 0.18f), Trim);
                body.Box(new Vector3(0f, 0.12f, -2.02f), new Vector3(0.42f, 0.14f, 0.02f), Plate);
                foreach (int side in new[] { -1, 1 })
                {
                    body.Box(new Vector3(side * 0.98f, -0.27f, 0f), new Vector3(0.16f, 0.06f, 1.5f), Trim);
                    tail.Box(new Vector3(side * 0.66f, 1.14f, -0.75f), new Vector3(0.05f, 0.05f, 1.9f), Trim);
                }
                for (int i = 0; i < 6; i++) tail.Box(new Vector3(0f, 1.16f, -1.65f + i * 0.36f), new Vector3(1.36f, 0.035f, 0.05f), Trim);
                tail.Box(new Vector3(-0.28f, 1.28f, -0.45f), new Vector3(0.6f, 0.2f, 0.65f), new Finish(new Color(0.32f, 0.26f, 0.16f), 0.1f));
                tail.Cylinder(new Vector3(0.32f, 1.18f, -1.2f), new Vector3(0.32f, 1.36f, -1.2f), 0.36f, 0.36f, 24, Rubber);
                tail.Cylinder(new Vector3(0.32f, 1.36f, -1.2f), new Vector3(0.32f, 1.37f, -1.2f), 0.2f, 0.2f, 18, Chrome);
            },
        };

        static Design Hatch() => new Design
        {
            Paint = new Color(0.8f, 0.03f, 0.025f),
            Rim = new Color(0.1f, 0.1f, 0.11f),
            WheelRadius = 0.36f, WheelWidth = 0.26f, FrontAxle = 1.28f, RearAxle = -1.25f,
            Pillar = -0.4f, RoofFrom = -1.45f, MirrorY = 0.45f, LightFrom = 1.74f, LightTo = 2.06f, LightTop = 0.06f,
            HoodFrom = 0.95f, HoodTo = 1.85f, DoorFrom = -0.65f, DoorTo = 0.72f, BumperFront = 1.8f, BumperRear = -1.8f,
            Body = new Loft(4.8f, 0.92f,
                new Section(-2.05f, -0.24f, 0.36f, 0.88f), new Section(-1.8f, -0.32f, 0.42f, 0.95f), new Section(-1.0f, -0.35f, 0.4f, 0.965f),
                new Section(0.4f, -0.35f, 0.35f, 0.95f), new Section(1.2f, -0.34f, 0.31f, 0.96f), new Section(1.85f, -0.32f, 0.17f, 0.92f),
                new Section(2.1f, -0.28f, 0.04f, 0.8f)),
            Cabin = new Loft(3.8f, 0.76f,
                new Section(-1.95f, 0.25f, 0.44f, 0.82f), new Section(-1.5f, 0.25f, 0.78f, 0.86f), new Section(-0.5f, 0.25f, 0.86f, 0.88f),
                new Section(0.15f, 0.25f, 0.8f, 0.88f), new Section(1.05f, 0.22f, 0.36f, 0.8f)),
            Details = (body, tail, paint) =>
            {
                Lights(body, 0.64f, 0.22f, -2.06f, new Vector3(0.36f, 0.09f, 0.03f));
                body.Box(new Vector3(0f, 0.08f, -2.07f), new Vector3(0.42f, 0.12f, 0.02f), Plate);
                body.Box(new Vector3(0f, -0.2f, 2.09f), new Vector3(1.1f, 0.12f, 0.04f), Trim);
                for (int i = -1; i <= 1; i++)
                    body.Cylinder(new Vector3(i * 0.14f, -0.22f, -1.9f), new Vector3(i * 0.14f, -0.22f, -2.12f), 0.05f, 0.055f, 14, Chrome);
                foreach (int side in new[] { -1, 1 })
                {
                    body.Box(new Vector3(side * 0.94f, -0.34f, 0f), new Vector3(0.08f, 0.06f, 1.7f), Trim);
                }
                tail.Box(new Vector3(0f, 0.79f, -1.6f), new Vector3(1.3f, 0.04f, 0.42f), paint, Quaternion.Euler(-4f, 0f, 0f));
                body.Box(new Vector3(0f, 0.74f, -1.79f), new Vector3(0.4f, 0.03f, 0.02f), TailLight);
            },
        };
    }
}
