using System;
using System.Collections;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public float maxHealth = 100f;
    [Range(0f, 0.9f)]
    public float damageReduction = 0f;

    [Header("Hit & Death Visuals")]
    public Color hitFlashColor = new Color(1f, 0.45f, 0.45f, 1f);
    public float hitFlashDuration = 0.12f;
    public Color deathColor = new Color(0.5f, 0.05f, 0.05f, 1f);
    public float deathDisappearDelay = 0.75f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private float currentHealth;
    private Renderer[] renderers;
    private MaterialPropertyBlock propBlock;
    private Coroutine hitFlashRoutine;

    public bool IsDead { get; private set; }

    public event Action<float, float> OnHealthChanged;
    public event Action OnDamaged;
    public event Action<Vector3> OnHit;
    public event Action<float> OnDamageTaken;
    public event Action OnDeath;

    void Start()
    {
        currentHealth = maxHealth;
        renderers = GetComponentsInChildren<Renderer>(true);
        propBlock = new MaterialPropertyBlock();
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        float finalDamage = amount * (1f - Mathf.Clamp(damageReduction, 0f, 0.9f));
        currentHealth = Mathf.Max(0f, currentHealth - finalDamage);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        OnDamageTaken?.Invoke(finalDamage);
        if (currentHealth > 0f)
        {
            OnDamaged?.Invoke();
            PlayerHealth player = FindFirstObjectByType<PlayerHealth>();
            Vector3 attackerPos = player != null ? player.transform.position : transform.position;
            OnHit?.Invoke(attackerPos);
        }

        if (currentHealth <= 0f)
        {
            IsDead = true;
            if (hitFlashRoutine != null)
            {
                StopCoroutine(hitFlashRoutine);
                hitFlashRoutine = null;
            }
            OnDeath?.Invoke();
            StartCoroutine(DeathVisualRoutine());
        }
        else
        {
            if (hitFlashRoutine != null)
            {
                StopCoroutine(hitFlashRoutine);
            }
            hitFlashRoutine = StartCoroutine(HitFlashRoutine());
        }
    }

    private IEnumerator HitFlashRoutine()
    {
        ApplyTint(hitFlashColor);
        yield return new WaitForSeconds(hitFlashDuration);
        if (!IsDead)
        {
            ClearTint();
        }
        hitFlashRoutine = null;
    }

    private IEnumerator DeathVisualRoutine()
    {
        ApplyTint(deathColor);
        yield return new WaitForSeconds(deathDisappearDelay);
        Destroy(gameObject);
    }

    private void ApplyTint(Color tint)
    {
        if (renderers == null || propBlock == null) return;

        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(propBlock);
            propBlock.SetColor(BaseColorId, tint);
            propBlock.SetColor(ColorId, tint);
            r.SetPropertyBlock(propBlock);
        }
    }

    private void ClearTint()
    {
        if (renderers == null) return;

        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            r.SetPropertyBlock(null);
        }
    }
}
