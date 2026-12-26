using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GrenadeNade : MonoBehaviour
{
    public float fuseTime = 2.5f;
    public float explosionRadius = 5.5f;
    public float maxEnemyDamage = 150f;
    public float maxPlayerDamage = 50f;
    public float effectLifetime = 1.5f;

    private bool exploded = false;
    private bool hasLanded = false;
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        IgnorePlayerCollisions();
        StartCoroutine(FuseRoutine());
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!hasLanded)
        {
            hasLanded = true;
            if (rb != null)
            {
                rb.linearDamping = 4.0f;
                rb.angularDamping = 6.0f;
                rb.linearVelocity *= 0.45f;
            }
        }
    }

    private void IgnorePlayerCollisions()
    {
        PlayerShooting player = FindFirstObjectByType<PlayerShooting>();
        if (player == null) return;

        Collider[] myColliders = GetComponentsInChildren<Collider>();
        Collider[] playerColliders = player.GetComponentsInChildren<Collider>();
        foreach (Collider mc in myColliders)
        {
            foreach (Collider pc in playerColliders)
            {
                if (mc != null && pc != null)
                {
                    Physics.IgnoreCollision(mc, pc, true);
                }
            }
        }
    }

    private IEnumerator FuseRoutine()
    {
        yield return new WaitForSeconds(fuseTime);
        Explode();
    }

    private void Explode()
    {
        if (exploded) return;
        exploded = true;

        Vector3 center = transform.position;
        Collider[] hits = Physics.OverlapSphere(center, explosionRadius, ~0, QueryTriggerInteraction.Ignore);

        HashSet<EnemyHealth> damagedEnemies = new HashSet<EnemyHealth>();
        bool damagedPlayer = false;

        foreach (Collider hit in hits)
        {
            Vector3 closest = hit.ClosestPoint(center);
            float dist = Vector3.Distance(center, closest);
            float falloff = Mathf.Clamp01(1f - (dist / explosionRadius));
            if (falloff <= 0f) continue;

            EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
            if (enemy != null && !damagedEnemies.Contains(enemy))
            {
                damagedEnemies.Add(enemy);
                enemy.TakeDamage(maxEnemyDamage * falloff);
                continue;
            }

            if (!damagedPlayer)
            {
                PlayerHealth playerHealth = hit.GetComponentInParent<PlayerHealth>();
                if (playerHealth != null)
                {
                    damagedPlayer = true;
                    playerHealth.TakeDamage(maxPlayerDamage * falloff);
                }
            }
        }

        SpawnExplosionVFX(center);
        Destroy(gameObject);
    }

    private void SpawnExplosionVFX(Vector3 pos)
    {
        GameObject vfxObj = new GameObject("NadeExplosionVFX");
        vfxObj.transform.position = pos;

        ParticleSystem ps = vfxObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 0.4f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 1.0f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.55f, 0.1f, 1f),
            new Color(0.25f, 0.25f, 0.25f, 0.9f)
        );
        main.gravityModifier = 0.3f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 45) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.4f;

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(1f, 0.7f, 0.2f), 0f),
                new GradientColorKey(new Color(0.3f, 0.3f, 0.3f), 0.5f),
                new GradientColorKey(new Color(0.15f, 0.15f, 0.15f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.8f, 0.5f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLifetime.color = grad;

        ParticleSystemRenderer renderer = vfxObj.GetComponent<ParticleSystemRenderer>();
        if (renderer != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader != null)
            {
                Material mat = new Material(shader);
                Texture2D puffTex = CreateSoftPuffTexture(64);
                mat.mainTexture = puffTex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", puffTex);
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
                mat.color = Color.white;
                renderer.sharedMaterial = mat;
            }
        }

        ps.Play();
        Destroy(vfxObj, effectLifetime);
    }

    private static Texture2D CreateSoftPuffTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[size * size];
        float half = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(1f - dist);
                alpha = alpha * alpha * (3f - 2f * alpha);
                byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }
}
