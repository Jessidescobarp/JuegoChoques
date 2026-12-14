using System;
using UnityEngine;

namespace JuegoChoques.Visuals
{
    /// <summary>Corte transversal de una carrocería en una posición z.</summary>
    public readonly struct Section
    {
        public readonly float Z, Bottom, Top, HalfWidth;

        public Section(float z, float bottom, float top, float halfWidth)
        {
            Z = z;
            Bottom = bottom;
            Top = top;
            HalfWidth = halfWidth;
        }
    }

    /// <summary>Superficie suave que pasa por varios cortes. De ella salen la carrocería y sus paneles.</summary>
    public class Loft
    {
        const int Rows = 72, Columns = 64;

        readonly Vector3[,] points = new Vector3[Rows + 1, Columns];
        readonly Vector3[,] normals = new Vector3[Rows + 1, Columns];
        readonly Vector3 backCenter, frontCenter;

        /// <param name="squareness">2 es una elipse; valores altos se acercan a una caja.</param>
        /// <param name="taper">Ancho de la parte superior respecto a la inferior.</param>
        public Loft(float squareness, float taper, params Section[] sections)
        {
            for (int r = 0; r <= Rows; r++)
            {
                Section s = Sample(sections, r / (float)Rows);
                float middle = (s.Top + s.Bottom) / 2f, half = (s.Top - s.Bottom) / 2f;
                for (int c = 0; c < Columns; c++)
                {
                    float angle = (c + 0.5f) * Mathf.PI * 2f / Columns;
                    float x = Power(Mathf.Cos(angle), 2f / squareness), y = Power(Mathf.Sin(angle), 2f / squareness);
                    points[r, c] = new Vector3(x * s.HalfWidth * Mathf.Lerp(1f, taper, (y + 1f) / 2f), middle + y * half, s.Z);
                }
            }
            for (int r = 0; r <= Rows; r++)
                for (int c = 0; c < Columns; c++)
                {
                    Vector3 along = points[Mathf.Min(r + 1, Rows), c] - points[Mathf.Max(r - 1, 0), c];
                    Vector3 around = points[r, (c + 1) % Columns] - points[r, (c + Columns - 1) % Columns];
                    Vector3 normal = Vector3.Cross(along, around).normalized;
                    Vector3 opposite = points[r, (c + Columns / 2) % Columns];
                    normals[r, c] = Vector3.Dot(normal, points[r, c] - opposite) < 0f ? -normal : normal;
                }
            backCenter = Average(0);
            frontCenter = Average(Rows);
        }

        /// <summary>Agrega las caras que el estilo acepte; devolver null omite la cara.</summary>
        public void Build(MeshBuilder mesh, Func<Vector3, Vector3, Finish?> style, float offset = 0f)
        {
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Columns; c++)
                {
                    int next = (c + 1) % Columns;
                    Vector3 a = points[r, c], b = points[r, next], d = points[r + 1, c], e = points[r + 1, next];
                    Vector3 na = normals[r, c], nb = normals[r, next], nd = normals[r + 1, c], ne = normals[r + 1, next];
                    Finish? finish = style((a + b + d + e) / 4f, (na + nb + nd + ne).normalized);
                    if (finish == null) continue;
                    mesh.Quad(a + na * offset, b + nb * offset, e + ne * offset, d + nd * offset, na, nb, ne, nd, finish.Value);
                }
            Cap(mesh, style, 0, backCenter, Vector3.back, offset);
            Cap(mesh, style, Rows, frontCenter, Vector3.forward, offset);
        }

        void Cap(MeshBuilder mesh, Func<Vector3, Vector3, Finish?> style, int row, Vector3 center, Vector3 normal, float offset)
        {
            const int rings = 4; // subdividida para que también se pueda abollar
            Vector3 push = normal * offset;
            for (int c = 0; c < Columns; c++)
                for (int k = 0; k < rings; k++)
                {
                    Vector3 p = points[row, c], q = points[row, (c + 1) % Columns];
                    float inner = k / (float)rings, outer = (k + 1) / (float)rings;
                    Vector3 a = Vector3.Lerp(center, p, inner), b = Vector3.Lerp(center, q, inner);
                    Vector3 d = Vector3.Lerp(center, q, outer), e = Vector3.Lerp(center, p, outer);
                    Finish? finish = style((a + b + d + e) / 4f, normal);
                    if (finish != null) mesh.Quad(a + push, b + push, d + push, e + push, normal, normal, normal, normal, finish.Value);
                }
        }

        Vector3 Average(int row)
        {
            Vector3 sum = Vector3.zero;
            for (int c = 0; c < Columns; c++) sum += points[row, c];
            return sum / Columns;
        }

        static float Power(float value, float exponent) => Mathf.Sign(value) * Mathf.Pow(Mathf.Abs(value), exponent);

        static Section Sample(Section[] s, float t)
        {
            float z = Mathf.Lerp(s[0].Z, s[s.Length - 1].Z, t);
            int i = 0;
            while (i < s.Length - 2 && z > s[i + 1].Z) i++;
            float f = Mathf.InverseLerp(s[i].Z, s[i + 1].Z, z);
            f = Mathf.Lerp(f, Mathf.SmoothStep(0f, 1f, f), 0.5f);
            return new Section(z, Mathf.Lerp(s[i].Bottom, s[i + 1].Bottom, f), Mathf.Lerp(s[i].Top, s[i + 1].Top, f),
                Mathf.Lerp(s[i].HalfWidth, s[i + 1].HalfWidth, f));
        }
    }
}
