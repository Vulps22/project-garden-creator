using UnityEngine;
using Vulps22.Test.GardenCreator.Islands;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>The round platform's centre, and where each bench's full-size island stands around it.</summary>
    public class BenchRing : MonoBehaviour
    {
        public const int BenchCount = 16;
        public const float SpotGap = 20f;


        [SerializeField] private PieceCatalog _catalog;
        [SerializeField] private ControlsHud _hud;

        /// <summary>The desktop key guide, shared by every bench.</summary>
        public ControlsHud Hud => _hud;

        /// <summary>This scene's platform; set when it wakes.</summary>
        public static BenchRing Current { get; private set; }

        /// <summary>The bench at a place on the platform, as pieces name it.</summary>
        public Bench Bench(int number) => transform.GetChild(number).GetComponent<Bench>();

        /// <summary>The world's one piece catalog, shared by every bench.</summary>
        public PieceCatalog Catalog => _catalog;

        /// <summary>How far from the platform's centre a box of this category stands, so neighbouring boxes facing the platform keep SpotGap apart.</summary>
        public static float SpotDistance(IslandCategory category)
        {
            float half = Mathf.PI / BenchCount;
            float sin = Mathf.Sin(half);
            float width = IslandBoxes.Size(category).x;
            return (width * 0.5f * (Mathf.Cos(half) + sin) + SpotGap * 0.5f) / sin;
        }

        /// <summary>The centre of the box straight out from the bench, at the platform's height.</summary>
        public Vector3 SpotCentre(Transform bench, IslandCategory category)
        {
            Vector3 outward = bench.position - transform.position;
            outward.y = 0f;
            return transform.position + outward.normalized * SpotDistance(category);
        }

        private void Awake()
        {
            Current = this;
            Logger.BeginSession("GardenCreator");
            Logger.Info($"Awake() '{name}' — {transform.childCount} benches, catalog '{(_catalog == null ? "none" : _catalog.name)}', hud {(_hud != null)}");
        }
    }
}
