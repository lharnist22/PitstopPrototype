using UnityEngine;

public class GameFlowBridge : MonoBehaviour
{
    public void Next() { if (GameFlow.Instance) GameFlow.Instance.Next(); }
    public void GoTo(string scene) { if (GameFlow.Instance) GameFlow.Instance.GoTo(scene); }
}
