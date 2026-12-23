using UnityEngine;

public class WaterHazard : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("Player fell into the water!");
        }
        else if (other.CompareTag("Enemy"))
        {
            Debug.Log("Enemy fell into the water!");
        }
    }
}
