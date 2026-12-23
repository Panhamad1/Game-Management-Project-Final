using System.Collections;
using UnityEngine;

public class ArenaDoor : MonoBehaviour
{
    public Vector3 closedPosition = Vector3.zero;
    public Vector3 openPosition = new Vector3(0, 4.25f, 0);

    public float moveSpeed = 2f;
    public bool IsOpen => transform.localPosition == openPosition;
    public bool IsClosed => transform.localPosition == closedPosition;

    private Vector3 closedScale;
    private Transform gate;

    private void Awake()
    {
        closedScale = transform.localScale;
        gate = transform.Find("gate");
        SetDoorPosition(closedPosition);
    }

    private void SetDoorPosition(Vector3 position)
    {
        transform.localPosition = position;

        // The pivot is at the bottom. Shorten the gate as it rises under the arch.
        float progress = Mathf.InverseLerp(closedPosition.y, openPosition.y, position.y);
        Vector3 scale = closedScale;
        scale.y *= Mathf.Max(0.001f, 1f - progress);
        transform.localScale = scale;

        // Hide the last sliver and its collider, keeping this controller active.
        bool visible = progress < 1f;
        if (gate != null && gate.gameObject.activeSelf != visible)
        {
            gate.gameObject.SetActive(visible);
        }
    }

    private IEnumerator MoveDoor(Vector3 targetPosition)
    {
        while (transform.localPosition != targetPosition)
        {
            Vector3 nextPosition = Vector3.MoveTowards(
                transform.localPosition,
                targetPosition,
                moveSpeed * Time.deltaTime
            );
            SetDoorPosition(nextPosition);

            yield return null;
        }

        SetDoorPosition(targetPosition);
    }

    [ContextMenu("Open Door")]
    public void OpenDoor()
    {
        if (!Application.isPlaying) return;

        StopAllCoroutines();
        StartCoroutine(MoveDoor(openPosition));
    }

    [ContextMenu("Close Door")]
    public void CloseDoor()
    {
        if (!Application.isPlaying) return;

        StopAllCoroutines();
        StartCoroutine(MoveDoor(closedPosition));
    }
}
