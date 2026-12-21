#if UNITY_EDITOR
using System;
using UnityEngine;

public sealed class PlayerPlayModeDriver : MonoBehaviour
{
    public Action CheckFrame { private get; set; }

    private void Update()
    {
        CheckFrame?.Invoke();
    }
}
#endif
