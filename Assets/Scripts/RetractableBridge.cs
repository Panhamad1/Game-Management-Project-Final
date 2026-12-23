using System.Collections;
using UnityEngine;

public class RetractableBridge : MonoBehaviour
{
    public Vector3 extendedPosition = Vector3.zero;
    public Vector3 retractedPosition = new Vector3(0, 0, 9.25f);

    public float moveSpeed = 3f;
    public bool IsExtended => transform.localPosition == extendedPosition;
    public bool IsRetracted => transform.localPosition == retractedPosition;

    private void Awake()
    {
        transform.localPosition = retractedPosition;
    }

    private IEnumerator MoveBridge(Vector3 targetPosition)
    {
        while (transform.localPosition != targetPosition)
        {
            transform.localPosition = Vector3.MoveTowards(
                transform.localPosition,
                targetPosition,
                moveSpeed * Time.deltaTime
            );

            yield return null;
        }

        transform.localPosition = targetPosition;
    }

    [ContextMenu("Extend Bridge")]
    public void ExtendBridge()
    {
        if (!Application.isPlaying) return;

        StopAllCoroutines();
        StartCoroutine(MoveBridge(extendedPosition));
    }

    [ContextMenu("Retract Bridge")]
    public void RetractBridge()
    {
        if (!Application.isPlaying) return;

        StopAllCoroutines();
        StartCoroutine(MoveBridge(retractedPosition));
    }


}