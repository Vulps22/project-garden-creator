using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Vulps22.Test.GardenCreator.Islands;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>
    /// How much rock an island holds, in m³: the union of its pieces inside the box, each as its convex hull, counted on a
    /// 1 m grid in the island's space, so overlapping rocks count once. Sockets do not count. Runs on Publish only,
    /// spread over frames so the measuring never stalls the player.
    /// </summary>
    public static class RockVolume
    {
        /// <summary>The share of the category's box an island must fill with rock to be published.</summary>
        public const float RequiredShare = 0.15f;

        private const int ChecksPerFrame = 20000;
        private const float Touching = 1e-4f;

        /// <summary>The rock an island of this category needs, in m³.</summary>
        public static long Required(IslandCategory category)
        {
            Vector3 box = IslandBoxes.Size(category);
            return (long)(box.x * box.y * box.z * RequiredShare);
        }

        /// <summary>Measures the bench's island; done receives the volume in m³.</summary>
        public static IEnumerator Measure(Bench bench, Action<long> done)
        {
            Transform island = bench.FullSize.transform;
            HashSet<Vector3Int> rock = new HashSet<Vector3Int>();
            List<MeshCollider> hulls = new List<MeshCollider>();
            int checks = 0;
            try
            {
                foreach (BenchPiece piece in new List<BenchPiece>(bench.Pieces))
                {
                    if (piece == null || !piece.InBox || piece.Index == PieceCatalog.SocketIndex || piece.FullSizeCopy == null) continue;
                    foreach (MeshFilter filter in piece.FullSizeCopy.GetComponentsInChildren<MeshFilter>())
                    {
                        if (filter.sharedMesh == null) continue;
                        MeshCollider hull = filter.gameObject.AddComponent<MeshCollider>();
                        hull.sharedMesh = filter.sharedMesh;
                        hull.convex = true;
                        hulls.Add(hull);
                        Bounds bounds = IslandBounds(island, hull.bounds);
                        Vector3Int min = Vector3Int.FloorToInt(bounds.min);
                        Vector3Int max = Vector3Int.CeilToInt(bounds.max);
                        Transform at = hull.transform;
                        for (int x = min.x; x < max.x; x++)
                        for (int y = min.y; y < max.y; y++)
                        for (int z = min.z; z < max.z; z++)
                        {
                            Vector3Int cell = new Vector3Int(x, y, z);
                            if (rock.Contains(cell)) continue;
                            Vector3 point = island.TransformPoint(new Vector3(x + 0.5f, y + 0.5f, z + 0.5f));
                            if ((Physics.ClosestPoint(point, hull, at.position, at.rotation) - point).sqrMagnitude < Touching) rock.Add(cell);
                            if (++checks % ChecksPerFrame == 0) yield return null;
                        }
                    }
                }
            }
            finally
            {
                foreach (MeshCollider hull in hulls) if (hull != null) UnityEngine.Object.Destroy(hull);
            }
            done(rock.Count);
        }

        private static Bounds IslandBounds(Transform island, Bounds world)
        {
            Bounds local = new Bounds(island.InverseTransformPoint(world.center), Vector3.zero);
            for (int c = 0; c < 8; c++)
            {
                Vector3 corner = world.center + Vector3.Scale(world.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                local.Encapsulate(island.InverseTransformPoint(corner));
            }
            return local;
        }
    }
}
