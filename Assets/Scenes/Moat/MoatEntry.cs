using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(MeshCollider))]
public sealed class MoatEntry : MonoBehaviour
{
    // Gameplay decides which colliders belong to fighters and how to handle a fall.
    [SerializeField] private UnityEvent<Collider> onWaterEntered = new UnityEvent<Collider>();
    public UnityEvent<Collider> OnWaterEntered => onWaterEntered;

    private void OnTriggerEnter(Collider other)
    {
        onWaterEntered.Invoke(other);
    }
}
