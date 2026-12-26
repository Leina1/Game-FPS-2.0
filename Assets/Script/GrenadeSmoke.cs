using System.Collections;
using UnityEngine;

public class GrenadeSmoke : MonoBehaviour
{
    public float fuseTime = 2.0f;
    public float smokeDuration = 10f;
    public float smokeRadius = 4.5f;

    private bool detonated = false;
    private bool hasTouchedGround = false;
    private float elapsed = 0f;
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        IgnorePlayerCollisions();
    }

    void Update()
    {
        if (detonated) return;

        elapsed += Time.deltaTime;
        if (elapsed >= fuseTime)
        {
            Detonate();
            return;
        }

        if (hasTouchedGround && elapsed >= 0.6f && rb != null && rb.linearVelocity.sqrMagnitude < 0.25f)
        {
            Detonate();
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!hasTouchedGround)
        {
            hasTouchedGround = true;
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

    private void Detonate()
    {
        if (detonated) return;
        detonated = true;

        SpawnSmokeCloud(transform.position);
        Destroy(gameObject);
    }

    private void SpawnSmokeCloud(Vector3 pos)
    {
        GameObject cloudObj = new GameObject("SmokeCloud");
        cloudObj.transform.position = pos;

        int ignoreLayer = LayerMask.NameToLayer("Ignore Raycast");
        if (ignoreLayer >= 0)
        {
            cloudObj.layer = ignoreLayer;
        }

        SphereCollider col = cloudObj.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = smokeRadius;

        SmokeCloud cloud = cloudObj.AddComponent<SmokeCloud>();
        cloud.radius = smokeRadius;

        ParticleSystem ps = cloudObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = smokeDuration;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3.0f, 4.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.65f);
        main.startSize = new ParticleSystem.MinMaxCurve(3.4f, 5.2f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.90f, 0.91f, 0.93f, 0.72f),
            new Color(0.70f, 0.72f, 0.76f, 0.65f)
        );
        main.maxParticles = 140;
        main.gravityModifier = -0.015f;

        var emission = ps.emission;
        emission.rateOverTime = 26f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 28) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = smokeRadius * 0.55f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.55f),
            new Keyframe(0.35f, 1.0f),
            new Keyframe(1f, 1.35f)
        );
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        var rotOverLifetime = ps.rotationOverLifetime;
        rotOverLifetime.enabled = true;
        rotOverLifetime.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.35f;
        noise.frequency = 0.4f;

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.88f, 0.89f, 0.92f), 0f),
                new GradientColorKey(new Color(0.78f, 0.80f, 0.84f), 0.7f),
                new GradientColorKey(new Color(0.68f, 0.70f, 0.74f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.72f, 0.18f),
                new GradientAlphaKey(0.60f, 0.72f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLifetime.color = grad;

        ParticleSystemRenderer renderer = cloudObj.GetComponent<ParticleSystemRenderer>();
        if (renderer != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader != null)
            {
                Material mat = new Material(shader);
                Texture2D cloudTex = CreateSoftCloudTexture(96);
                mat.mainTexture = cloudTex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", cloudTex);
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
        cloudObj.AddComponent<SmokeCloudLifetime>().Initialize(cloud, smokeDuration);
    }

    private static Texture2D CreateSoftCloudTexture(int size)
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
                float n = Mathf.PerlinNoise(x * 0.08f + 3.1f, y * 0.08f + 7.4f);
                float radial = Mathf.Clamp01(1f - dist + (n - 0.5f) * 0.28f);
                float alpha = radial * radial * (3f - 2f * radial);
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }
}

public class SmokeCloudLifetime : MonoBehaviour
{
    private SmokeCloud cloud;
    private float duration;

    public void Initialize(SmokeCloud targetCloud, float activeDuration)
    {
        cloud = targetCloud;
        duration = activeDuration;
        StartCoroutine(LifetimeRoutine());
    }

    private IEnumerator LifetimeRoutine()
    {
        yield return new WaitForSeconds(duration);
        if (cloud != null)
        {
            cloud.DeactivateCloud();
        }
        yield return new WaitForSeconds(3f);
        Destroy(gameObject);
    }
}
