using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JuegoChoques.Visuals
{
    /// <summary>Acabado de una superficie para el shader Prop.</summary>
    public readonly struct Finish
    {
        public readonly Color Color;
        public readonly Vector3 Props; // brillo, metal, emisión

        public Finish(Color color, float gloss = 0.2f, float metal = 0f, float emission = 0f)
        {
            Color = color;
            Props = new Vector3(gloss, metal, emission);
        }
    }

    /// <summary>Arma mallas por código. Cada cara tiene sus propios vértices para separar colores.</summary>
    public class MeshBuilder
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector3> props = new List<Vector3>();
        readonly List<int> triangles = new List<int>();

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, Finish finish)
        {
            Triangle(a, b, c, na, nb, nc, finish);
            Triangle(a, c, d, na, nc, nd, finish);
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, Finish finish)
        {
            Vector3 face = Vector3.Cross(b - a, c - a);
            if (face.sqrMagnitude < 1e-12f) return;
            bool flip = Vector3.Dot(face, na + nb + nc) < 0f;
            int start = vertices.Count;
            Vertex(a, na, finish);
            Vertex(flip ? c : b, flip ? nc : nb, finish);
            Vertex(flip ? b : c, flip ? nb : nc, finish);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }

        void Vertex(Vector3 position, Vector3 normal, Finish finish)
        {
            vertices.Add(position);
            normals.Add(normal.normalized);
            colors.Add(finish.Color);
            props.Add(finish.Props);
        }

        public void Box(Vector3 center, Vector3 size, Finish finish, Quaternion? rotation = null)
        {
            Quaternion q = rotation ?? Quaternion.identity;
            for (int axis = 0; axis < 3; axis++)
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 n = Vector3.zero, u = Vector3.zero, v = Vector3.zero;
                    n[axis] = side;
                    u[(axis + 1) % 3] = size[(axis + 1) % 3] / 2f;
                    v[(axis + 2) % 3] = size[(axis + 2) % 3] / 2f;
                    Vector3 p = Vector3.Scale(n, size) / 2f;
                    Vector3 normal = q * n;
                    Quad(center + q * (p - u - v), center + q * (p + u - v), center + q * (p + u + v), center + q * (p - u + v),
                        normal, normal, normal, normal, finish);
                }
        }

        /// <summary>Cilindro o cono entre dos puntos, con tapas. minY (de -1 a 1) recorta la parte de abajo.</summary>
        public void Cylinder(Vector3 from, Vector3 to, float radiusFrom, float radiusTo, int segments, Finish finish, float minY = float.NegativeInfinity)
        {
            Vector3 axis = (to - from).normalized;
            Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 v = Vector3.Cross(axis, u);
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments, b = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 da = u * Mathf.Cos(a) + v * Mathf.Sin(a), db = u * Mathf.Cos(b) + v * Mathf.Sin(b);
                if (Mathf.Min(da.y, db.y) < minY) continue;
                Quad(from + da * radiusFrom, from + db * radiusFrom, to + db * radiusTo, to + da * radiusTo, da, db, db, da, finish);
                Triangle(from, from + da * radiusFrom, from + db * radiusFrom, -axis, -axis, -axis, finish);
                Triangle(to, to + da * radiusTo, to + db * radiusTo, axis, axis, axis, finish);
            }
        }

        /// <summary>Copia una malla ya armada, con otra posición, giro y escala.</summary>
        public void Append(MeshBuilder other, Matrix4x4 matrix, float shade = 1f)
        {
            int start = vertices.Count;
            Matrix4x4 normalMatrix = matrix.inverse.transpose;
            for (int i = 0; i < other.vertices.Count; i++)
            {
                vertices.Add(matrix.MultiplyPoint3x4(other.vertices[i]));
                normals.Add(normalMatrix.MultiplyVector(other.normals[i]).normalized);
                Color color = other.colors[i] * shade;
                color.a = 1f;
                colors.Add(color);
                props.Add(other.props[i]);
            }
            foreach (int t in other.triangles) triangles.Add(start + t);
        }

        public bool IsEmpty => vertices.Count == 0;

        /// <summary>Centra la malla en su origen y devuelve el centro anterior.</summary>
        public Vector3 Recenter()
        {
            if (IsEmpty) return Vector3.zero;
            var bounds = new Bounds(vertices[0], Vector3.zero);
            foreach (Vector3 v in vertices) bounds.Encapsulate(v);
            for (int i = 0; i < vertices.Count; i++) vertices[i] -= bounds.center;
            return bounds.center;
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(1, props);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public GameObject ToObject(string name, Transform parent, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(OwnedMesh));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = ToMesh(name);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }
    }

    /// <summary>Libera la malla creada por código cuando se destruye su objeto.</summary>
    public class OwnedMesh : MonoBehaviour
    {
        Mesh mesh;

        void Start() => mesh = GetComponent<MeshFilter>().sharedMesh;

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }
}
