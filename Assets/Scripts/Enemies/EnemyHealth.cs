using UnityEngine;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private float health = 30;
    [SerializeField] private bool blocksFrontHits;

    public bool IsAlive => health > 0;
    public int ShieldStamina => shieldStamina;
    public int ShieldCapacity => MaxShieldStamina;

    private const float HitFlashDuration = 0.2f;
    private const int MaxShieldStamina = 3;
    private const float ShieldRecoveryTime = 3f;
    private int shieldStamina = MaxShieldStamina;
    private Material enemyMaterial;
    private Color originalColor;
    private EnemyAnimator animatedModel;
    private EnemyAI enemyAI;

    private void Awake()
    {
        enemyAI = GetComponent<EnemyAI>();
        animatedModel = GetComponentInChildren<EnemyAnimator>();
        if (animatedModel != null)
        {
            Renderer[] renderers = animatedModel.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;

            Material sharedMaterial = renderers[0].sharedMaterial;
            if (sharedMaterial == null) return;

            enemyMaterial = renderers[0].material;
            originalColor = enemyMaterial.color;
            foreach (Renderer part in renderers)
            {
                if (part.sharedMaterial == sharedMaterial) part.sharedMaterial = enemyMaterial;
            }
            return;
        }

        Renderer enemyRenderer = GetComponentInChildren<Renderer>();
        if (enemyRenderer != null)
        {
            enemyMaterial = enemyRenderer.material;
            originalColor = enemyMaterial.color;
        }
    }

    public void TakeDamage(float damage, System.Action onParried = null)
    {
        if (blocksFrontHits) return;

        ApplyDamage(damage);
    }

    public void TakeDamage(float damage, Vector3 attackerPosition)
    {
        if (!IsAlive || float.IsNaN(damage) || float.IsInfinity(damage) || damage <= 0f) return;

        if (blocksFrontHits && shieldStamina > 0 && (enemyAI == null || enemyAI.CanBlock))
        {
            Vector3 toAttacker = attackerPosition - transform.position;
            toAttacker.y = 0f;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            if (Vector3.Angle(forward, toAttacker) <= 45f)
            {
                UseShieldStamina();
                return;
            }
        }

        ApplyDamage(damage);
    }

    private void UseShieldStamina()
    {
        shieldStamina--;
        Debug.Log($"Shield blocked the hit! Stamina: {shieldStamina}/{MaxShieldStamina}", this);
        if (shieldStamina > 0)
        {
            if (animatedModel != null) animatedModel.PlayBlock();
            return;
        }

        if (enemyAI != null) enemyAI.BreakGuard(ShieldRecoveryTime);
        Debug.Log("Shield guard broken!", this);
        Invoke(nameof(RestoreShield), ShieldRecoveryTime);
    }

    private void RestoreShield()
    {
        if (!IsAlive) return;

        shieldStamina = MaxShieldStamina;
        Debug.Log("Shield stamina restored.", this);
    }

    private void ApplyDamage(float damage)
    {
        if (!IsAlive || float.IsNaN(damage) || float.IsInfinity(damage) || damage <= 0f) return;

        health = Mathf.Max(0, health - damage);
        Debug.Log("Enemy HP: " + health, this);
        FlashRed();

        if (health == 0)
        {
            Debug.Log("Enemy died!", this);
            if (enemyAI != null) enemyAI.enabled = false;
            Destroy(gameObject, HitFlashDuration);
        }
    }

    private void FlashRed()
    {
        if (enemyMaterial == null) return;

        enemyMaterial.color = Color.red;
        CancelInvoke(nameof(RestoreColor));
        Invoke(nameof(RestoreColor), HitFlashDuration);
    }

    private void RestoreColor()
    {
        enemyMaterial.color = originalColor;
    }

    private void OnDestroy()
    {
        if (enemyMaterial != null) Destroy(enemyMaterial);
    }

    [ContextMenu("Test: Take 10 Damage")]
    private void TestDamage()
    {
        TestHit(-transform.forward);
    }

    [ContextMenu("Test Hit: Front")]
    private void TestFrontHit()
    {
        TestHit(transform.forward);
    }

    [ContextMenu("Test Hit: Side")]
    private void TestSideHit()
    {
        TestHit(transform.right);
    }

    [ContextMenu("Test Hit: Back")]
    private void TestBackHit()
    {
        TestHit(-transform.forward);
    }

    private void TestHit(Vector3 direction)
    {
        if (Application.isPlaying) TakeDamage(10, transform.position + direction);
    }
}
