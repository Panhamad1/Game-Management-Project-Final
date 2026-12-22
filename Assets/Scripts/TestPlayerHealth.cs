using UnityEngine;

public class TestPlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private float health = 100;

    public bool IsAlive => health > 0f;

    public void TakeDamage(float damage, System.Action onParried = null)
    {
        if (!IsAlive || float.IsNaN(damage) || float.IsInfinity(damage) || damage <= 0f) return;

        health = Mathf.Max(0, health - damage);
        Debug.Log("Player HP: " + health, this);

        if (health == 0)
        {
            Debug.Log("Player died!", this);
            gameObject.SetActive(false);
        }
    }
}
