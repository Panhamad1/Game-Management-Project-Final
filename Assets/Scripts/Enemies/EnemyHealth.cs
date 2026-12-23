using UnityEngine;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private float health = 30;
    [SerializeField] private bool blocksFrontHits;

    public bool IsAlive => health > 0;
    public void DieInWater()
    {
        if (IsAlive) ApplyDamage(health);
    }
    public float CurrentHealth => health;
    public float MaxHealth { get; private set; }
    public int ShieldStamina => shieldStamina;
    public int ShieldCapacity => MaxShieldStamina;

    private const float HitFlashDuration = 0.2f;
    private const int MaxShieldStamina = 3;
    private const float ShieldRecoveryTime = 3f;
    private int shieldStamina = MaxShieldStamina;
    private Material enemyMaterial;
    private Color originalColor;
    private EnemyAnimator animatedModel;
    private EnemyController enemyController;

    private void Awake()
    {
        MaxHealth = health;
        enemyController = GetComponent<EnemyController>();
        animatedModel = GetComponentInChildren<EnemyAnimator>();

        // The Champion's sword comes before its body in the hierarchy.
        Renderer body = GetComponentInChildren<SkinnedMeshRenderer>();
        if (body == null) body = GetComponentInChildren<Renderer>();
        if (body == null || body.sharedMaterial == null) return;

        Material sharedMaterial = body.sharedMaterial;
        enemyMaterial = body.material;
        originalColor = enemyMaterial.color;
        foreach (Renderer part in GetComponentsInChildren<Renderer>())
        {
            if (part.sharedMaterial == sharedMaterial) part.sharedMaterial = enemyMaterial;
        }
    }

    public void TakeDamage(float damage, System.Action onParried = null)
    {
        if (!blocksFrontHits) ReceiveHit(damage, null);
    }

    public void TakeDamage(float damage, Vector3 attackerPosition)
    {
        ReceiveHit(damage, attackerPosition);
    }

    private void ReceiveHit(float damage, Vector3? attackerPosition)
    {
        if (!IsAlive || float.IsNaN(damage) || float.IsInfinity(damage) || damage <= 0f) return;

        if (attackerPosition.HasValue && blocksFrontHits && shieldStamina > 0 &&
            (enemyController == null || enemyController.CanBlock))
        {
            Vector3 toAttacker = attackerPosition.Value - transform.position;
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
        CombatFeedback.Show(transform, shieldStamina > 0 ? "BLOCK" : "GUARD BROKEN", Color.cyan);
        CombatFeedback.Play(transform, CombatFeedback.Sound.ShieldBlock);
        Debug.Log($"Shield blocked the hit! Stamina: {shieldStamina}/{MaxShieldStamina}", this);
        if (shieldStamina > 0)
        {
            if (animatedModel != null) animatedModel.PlayBlock();
            return;
        }

        if (enemyController != null) enemyController.BreakGuard(ShieldRecoveryTime);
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
        float previousHealth = health;
        health = Mathf.Max(0, health - damage);
        CombatFeedback.Show(transform, (previousHealth - health).ToString("0.#"), Color.yellow);
        CombatFeedback.Play(transform, CombatFeedback.Sound.SwordHit);
        Debug.Log("Enemy HP: " + health, this);
        FlashRed();

        if (health == 0)
        {
            Debug.Log("Enemy died!", this);
            if (enemyController != null) enemyController.enabled = false;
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
