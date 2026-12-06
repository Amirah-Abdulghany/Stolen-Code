using UnityEngine;

public class Interactable : MonoBehaviour
{
    [Tooltip("Shown as [E] prompt")]
    public string prompt = "Use";

    public bool canUse = true;

    public System.Action onUse;
}
