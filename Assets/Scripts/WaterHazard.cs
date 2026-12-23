using UnityEngine;

public class WaterHazard : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other is not CharacterController) return;

        if (other.TryGetComponent(out PlayerHealth player)) player.DieInWater();
        else if (other.TryGetComponent(out EnemyHealth enemy)) enemy.DieInWater();
    }
}
