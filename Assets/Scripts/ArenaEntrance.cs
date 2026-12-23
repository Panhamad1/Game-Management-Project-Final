using System.Collections;
using UnityEngine;

public class ArenaEntrance : MonoBehaviour
{
    public ArenaDoor door;
    public RetractableBridge bridge;
    public Transform enemySpawn;

    private bool isBusy = false;

    public bool IsReady => !isBusy && door.IsOpen && bridge.IsExtended;

    public bool IsClosed => !isBusy && door.IsClosed && bridge.IsRetracted;

    private IEnumerator OpenSequence()
    {
        door.OpenDoor();

        yield return new WaitUntil(() => door.IsOpen);

        bridge.ExtendBridge();

        yield return new WaitUntil(() => bridge.IsExtended);

        isBusy = false;

        Debug.Log("Entrance is ready for enemies!");
    }

    [ContextMenu("Open Entrance")]
    public void OpenEntrance()
    {
        if (!Application.isPlaying) return;
        if (isBusy) return;
        if (door.IsOpen && bridge.IsExtended) return;

        isBusy = true;
        StartCoroutine(OpenSequence());
    }

    private IEnumerator CloseSequence()
    {
        bridge.RetractBridge();

        yield return new WaitUntil(() => bridge.IsRetracted);

        door.CloseDoor();

        yield return new WaitUntil(() => door.IsClosed);

        isBusy = false;

        Debug.Log("Entrance is fully closed!");
    }

    [ContextMenu("Close Entrance")]
    public void CloseEntrance()
    {
        if (!Application.isPlaying) return;
        if (isBusy) return;
        if (door.IsClosed && bridge.IsRetracted) return;

        isBusy = true;
        StartCoroutine(CloseSequence());
    }
}