using UnityEngine;

// Put this on anything the player can use with the E key (a terminal, a person, a board).
// The object needs a collider (on itself or a child) so the player's look-ray can hit it.
//
//   Interactable terminal = consoleObject.AddComponent<Interactable>();
//   terminal.prompt = "Hack terminal";
//   terminal.onUse = OpenPuzzle;
public class Interactable : MonoBehaviour
{
    [Tooltip("Shown under the crosshair as \"[E] <prompt>\".")]
    public string prompt = "Use";

    [Tooltip("Turn off to make it ignore the player (e.g. a terminal that's already hacked).")]
    public bool canUse = true;

    // What happens when the player presses E while looking at it. Set by the level.
    public System.Action onUse;
}
