using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private float maxHealth = 100f;

    public float CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0f;

    public event Action<float, float> OnHealthChanged;
    public event Action OnDied;

    private PlayerCombat combat;
    private PlayerMovement movement;
    private Animator animator;
    private static readonly int HitHash = Animator.StringToHash("Hit");
    private static readonly int DieHash = Animator.StringToHash("Die");
    private static readonly int IsDeadHash = Animator.StringToHash("IsDead");

    private void Awake()
    {
        CurrentHealth = maxHealth;
        combat = GetComponent<PlayerCombat>();
        movement = GetComponent<PlayerMovement>();
        animator = GetComponentInChildren<Animator>();
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || float.IsNaN(amount) || float.IsInfinity(amount) || amount <= 0f)
            return;

        bool wasBlocked = false;
        if (combat != null)
        {
            if (combat.TryParry())
                return;

            if (combat.IsBlocking)
            {
                amount *= combat.BlockDamageMultiplier;
                wasBlocked = true;
            }
        }

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (IsDead)
        {
            if (movement != null) movement.enabled = false;
            if (combat != null) combat.enabled = false;
            if (animator != null)
            {
                if (animator.layerCount > 1)
                    animator.SetLayerWeight(1, 0f);
                animator.SetBool(IsDeadHash, true);
                animator.SetTrigger(DieHash);
            }
            Debug.Log("Player died.");
            OnDied?.Invoke();
        }
        else if (wasBlocked)
        {
            combat.TriggerBlockImpact();
        }
        else if (animator != null)
        {
            animator.SetTrigger(HitHash);
        }
    }
}
