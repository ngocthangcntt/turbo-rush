using UnityEngine;

/// <summary>Cổng kiểm tra. Checkpoint 0 chính là vạch xuất phát/về đích.</summary>
public class Checkpoint : MonoBehaviour
{
    public int index;

    void OnTriggerEnter(Collider other)
    {
        var rp = other.GetComponentInParent<RacerProgress>();
        if (rp != null) rp.OnCheckpoint(this);
    }
}
