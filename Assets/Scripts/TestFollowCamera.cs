using UnityEngine;

public class TestFollowCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    private Vector3 offset;

    private void Awake()
    {
        if (target != null) offset = transform.position - target.position;
    }

    private void LateUpdate()
    {
        if (target != null) transform.position = target.position + offset;
    }
}
