using UnityEngine;
using UnityEngine.InputSystem;

public class TestPlayerAttack : MonoBehaviour
{
    [SerializeField] private EnemyHealth target;

    public void SetTarget(EnemyHealth enemy)
    {
        target = enemy;
    }

    private void Update()
    {
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
        if (target == null || !target.IsAlive) return;

        if (Vector3.Distance(transform.position, target.transform.position) > 2f)
        {
            Debug.Log("Enemy is out of reach.", this);
            return;
        }

        target.TakeDamage(10, transform.position);
    }
}
