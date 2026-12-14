using UnityEngine;

namespace JuegoChoques.Visuals
{
    /// <summary>Materiales creados desde los shaders de Resources/Shaders.</summary>
    public static class Materials
    {
        static Material prop;

        public static Material Prop => prop != null ? prop : prop = Create("Prop");

        public static Material Create(string shader) =>
            new Material(Resources.Load<Shader>("Shaders/" + shader)) { name = shader };

        public static Material Ground(Color dark, Color light, float scale, float bump, float grass, float strata, float gloss)
        {
            Material material = Create("Ground");
            material.SetColor("_Color", dark);
            material.SetColor("_Light", light);
            material.SetFloat("_Scale", scale);
            material.SetFloat("_Bump", bump);
            material.SetFloat("_GrassAmount", grass);
            material.SetFloat("_Strata", strata);
            material.SetFloat("_Gloss", gloss);
            return material;
        }
    }
}
