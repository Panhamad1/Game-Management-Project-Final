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

    private void Awake()
    {
        CurrentHealth = maxHealth;
        combat = GetComponent<PlayerCombat>();
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        if (combat != null)
        {
            if (combat.TryParry())
                return;

            if (combat.IsBlocking)
                amount *= combat.BlockDamageMultiplier;
        }

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (IsDead)
        {
            Debug.Log("Player died.");
            OnDied?.Invoke();
        }
    }
}
