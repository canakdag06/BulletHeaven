using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace BulletHeaven.Statues
{
    /// <summary>
    /// Picks NavMesh points for statues and spawns them under the current map.
    /// Each run uses a new layout that still respects spawn, spacing, and edge rules.
    /// </summary>
    public sealed class StatuePlacer
    {
        private const int CandidateCount = 96;
        private const int MaxPickAttempts = 48;

        private readonly List<Vector3> _candidates = new(CandidateCount);
        private readonly List<Vector3> _chosen = new(3);
        private readonly List<float> _triangleAreas = new();

        public void Place(GameObject statuePrefab, Transform mapRoot, Vector3 playerSpawn, int count)
        {
            if (statuePrefab == null)
            {
                Debug.LogError("[StatuePlacer] Statue prefab is not assigned.");
                return;
            }

            if (mapRoot == null || count <= 0) return;

            if (!TryChoosePoints(playerSpawn, count))
            {
                Debug.LogWarning($"[StatuePlacer] Placed {_chosen.Count}/{count} statues after relaxing the rules.");
            }

            for (int i = 0; i < _chosen.Count; i++)
            {
                Quaternion rotation = Quaternion.Euler(0f, -180f, 0f);
                Object.Instantiate(statuePrefab, _chosen[i], rotation, mapRoot);
            }
        }

        private bool TryChoosePoints(Vector3 playerSpawn, int count)
        {
            // Strict first, then loosen spawn/spacing/edge so a cramped map still gets statues.
            if (TryChoosePoints(playerSpawn, count, 25f, 32f, 4f)) return true;
            if (TryChoosePoints(playerSpawn, count, 20f, 26f, 3f)) return true;
            return TryChoosePoints(playerSpawn, count, 15f, 20f, 2f);
        }

        private bool TryChoosePoints(
            Vector3 playerSpawn,
            int count,
            float minSpawnDistance,
            float minStatueDistance,
            float minEdgeDistance)
        {
            _chosen.Clear();
            CollectCandidates(playerSpawn, minSpawnDistance, minEdgeDistance);
            if (_candidates.Count == 0) return false;

            Shuffle(_candidates);

            for (int i = 0; i < _candidates.Count && _chosen.Count < count; i++)
            {
                Vector3 candidate = _candidates[i];
                if (!IsFarFromChosen(candidate, minStatueDistance)) continue;
                _chosen.Add(candidate);
            }

            // Greedy shuffle can miss a valid trio. Retry with fresh shuffles.
            int attempts = 0;
            while (_chosen.Count < count && attempts < MaxPickAttempts)
            {
                attempts++;
                _chosen.Clear();
                Shuffle(_candidates);

                for (int i = 0; i < _candidates.Count && _chosen.Count < count; i++)
                {
                    Vector3 candidate = _candidates[i];
                    if (!IsFarFromChosen(candidate, minStatueDistance)) continue;
                    _chosen.Add(candidate);
                }
            }

            return _chosen.Count >= count;
        }

        private void CollectCandidates(Vector3 playerSpawn, float minSpawnDistance, float minEdgeDistance)
        {
            _candidates.Clear();

            NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
            if (triangulation.vertices == null || triangulation.indices == null || triangulation.indices.Length < 3)
                return;

            float minSpawnSqr = minSpawnDistance * minSpawnDistance;
            CacheTriangleAreas(triangulation);

            for (int i = 0; i < CandidateCount; i++)
            {
                if (!TrySampleNavMeshPoint(triangulation, out Vector3 point))
                    continue;

                Vector3 flat = point - playerSpawn;
                flat.y = 0f;
                if (flat.sqrMagnitude < minSpawnSqr)
                    continue;

                if (!IsFarFromEdge(point, minEdgeDistance))
                    continue;

                _candidates.Add(point);
            }
        }

        private bool TrySampleNavMeshPoint(NavMeshTriangulation triangulation, out Vector3 point)
        {
            point = Vector3.zero;

            if (!TryPickTriangle(triangulation, out Vector3 a, out Vector3 b, out Vector3 c))
                return false;

            Vector3 sample = RandomPointInTriangle(a, b, c);
            if (!NavMesh.SamplePosition(sample, out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
                return false;

            point = hit.position;
            return true;
        }

        private bool TryPickTriangle(
            NavMeshTriangulation triangulation,
            out Vector3 a,
            out Vector3 b,
            out Vector3 c)
        {
            a = b = c = Vector3.zero;

            int triangleCount = _triangleAreas.Count;
            if (triangleCount <= 0) return false;

            float totalArea = 0f;
            for (int i = 0; i < triangleCount; i++)
                totalArea += _triangleAreas[i];

            if (totalArea <= 0f) return false;

            float roll = Random.Range(0f, totalArea);
            for (int i = 0; i < triangleCount; i++)
            {
                roll -= _triangleAreas[i];
                if (roll > 0f) continue;

                int triangle = i * 3;
                a = triangulation.vertices[triangulation.indices[triangle]];
                b = triangulation.vertices[triangulation.indices[triangle + 1]];
                c = triangulation.vertices[triangulation.indices[triangle + 2]];
                return true;
            }

            int last = (triangleCount - 1) * 3;
            a = triangulation.vertices[triangulation.indices[last]];
            b = triangulation.vertices[triangulation.indices[last + 1]];
            c = triangulation.vertices[triangulation.indices[last + 2]];
            return true;
        }

        private void CacheTriangleAreas(NavMeshTriangulation triangulation)
        {
            _triangleAreas.Clear();

            int triangleCount = triangulation.indices.Length / 3;
            for (int i = 0; i < triangleCount; i++)
                _triangleAreas.Add(TriangleArea(triangulation, i));
        }

        private static float TriangleArea(NavMeshTriangulation triangulation, int triangleIndex)
        {
            int triangle = triangleIndex * 3;
            Vector3 a = triangulation.vertices[triangulation.indices[triangle]];
            Vector3 b = triangulation.vertices[triangulation.indices[triangle + 1]];
            Vector3 c = triangulation.vertices[triangulation.indices[triangle + 2]];
            return Vector3.Cross(b - a, c - a).magnitude * 0.5f;
        }

        private static Vector3 RandomPointInTriangle(Vector3 a, Vector3 b, Vector3 c)
        {
            float r1 = Mathf.Sqrt(Random.value);
            float r2 = Random.value;
            return (1f - r1) * a + r1 * (1f - r2) * b + r1 * r2 * c;
        }

        private static bool IsFarFromEdge(Vector3 point, float minEdgeDistance)
        {
            if (!NavMesh.FindClosestEdge(point, out NavMeshHit hit, NavMesh.AllAreas))
                return false;

            return hit.distance >= minEdgeDistance;
        }

        private bool IsFarFromChosen(Vector3 candidate, float minStatueDistance)
        {
            float minSqr = minStatueDistance * minStatueDistance;

            for (int i = 0; i < _chosen.Count; i++)
            {
                Vector3 delta = candidate - _chosen[i];
                delta.y = 0f;
                if (delta.sqrMagnitude < minSqr)
                    return false;
            }

            return true;
        }

        private static void Shuffle(List<Vector3> points)
        {
            for (int i = points.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (points[i], points[j]) = (points[j], points[i]);
            }
        }
    }
}
