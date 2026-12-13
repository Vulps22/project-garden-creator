using System.Collections.Generic;
using UnityEngine;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>Tints a piece's renderers red while it crosses its island's box; one red copy per material, shared by every piece.</summary>
    public class OutsideTint
    {
        private const float Strength = 0.65f;
        private static readonly Color Red = new Color(1f, 0.12f, 0.08f, 1f);
        private static readonly int[] ColourIds = { Shader.PropertyToID("_BaseColor"), Shader.PropertyToID("_Color") };
        private static readonly Dictionary<Material, Material> _tinted = new Dictionary<Material, Material>();

        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly List<Material[]> _normal = new List<Material[]>();

        public OutsideTint(params Transform[] roots)
        {
            foreach (Transform root in roots)
            {
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    _renderers.Add(renderer);
                    _normal.Add(renderer.sharedMaterials);
                }
            }
        }

        public void Set(bool tinted)
        {
            for (int i = 0; i < _renderers.Count; i++)
            {
                if (_renderers[i] == null) continue;
                Material[] normal = _normal[i];
                if (!tinted)
                {
                    _renderers[i].sharedMaterials = normal;
                    continue;
                }
                Material[] red = new Material[normal.Length];
                for (int m = 0; m < normal.Length; m++) red[m] = Tinted(normal[m]);
                _renderers[i].sharedMaterials = red;
            }
        }

        private static Material Tinted(Material material)
        {
            if (material == null) return null;
            if (_tinted.TryGetValue(material, out Material red)) return red;
            red = new Material(material) { name = material.name + " (outside)" };
            foreach (int id in ColourIds)
                if (red.HasProperty(id)) red.SetColor(id, Color.Lerp(red.GetColor(id), Red, Strength));
            _tinted[material] = red;
            return red;
        }
    }
}
