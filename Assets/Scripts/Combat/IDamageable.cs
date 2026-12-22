using System;

public interface IDamageable
{
    bool IsAlive { get; }
    void TakeDamage(float amount, Action onParried = null);
}
