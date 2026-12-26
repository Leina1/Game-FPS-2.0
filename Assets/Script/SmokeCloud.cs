using System.Collections.Generic;
using UnityEngine;

public class SmokeCloud : MonoBehaviour
{
    public static readonly List<SmokeCloud> ActiveClouds = new List<SmokeCloud>();

    public float radius = 4.5f;
    private bool isActiveCloud = true;

    void OnEnable()
    {
        if (!ActiveClouds.Contains(this))
        {
            ActiveClouds.Add(this);
        }
    }

    void OnDisable()
    {
        ActiveClouds.Remove(this);
    }

    public void DeactivateCloud()
    {
        isActiveCloud = false;
        ActiveClouds.Remove(this);
        if (TryGetComponent(out SphereCollider col))
        {
            col.enabled = false;
        }
    }

    public bool BlocksSegment(Vector3 a, Vector3 b)
    {
        if (!isActiveCloud) return false;

        Vector3 center = transform.position;
        Vector3 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 0.0001f)
        {
            return (center - a).sqrMagnitude <= radius * radius;
        }

        float t = Mathf.Clamp01(Vector3.Dot(center - a, ab) / lenSq);
        Vector3 closest = a + ab * t;
        return (center - closest).sqrMagnitude <= radius * radius;
    }

    public static bool IsLineBlocked(Vector3 a, Vector3 b)
    {
        for (int i = ActiveClouds.Count - 1; i >= 0; i--)
        {
            SmokeCloud cloud = ActiveClouds[i];
            if (cloud == null)
            {
                ActiveClouds.RemoveAt(i);
                continue;
            }

            if (cloud.BlocksSegment(a, b))
            {
                return true;
            }
        }
        return false;
    }
}
