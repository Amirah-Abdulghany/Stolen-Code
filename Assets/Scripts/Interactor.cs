using UnityEngine;

// Lives on the player in Levels 2 and 3. Every frame it checks what is in the
// middle of the screen; if it's an Interactable within reach, it shows "[E] ..."
// and runs it when the player presses E.
public class Interactor : MonoBehaviour
{
    public float reach = 3.2f;

    public Interactable LookingAt { get; private set; }

    Camera eyes;

    void Start()
    {
        eyes = GetComponentInChildren<Camera>();
    }

    void Update()
    {
        LookingAt = null;
        if (PlayerLock.IsFrozen || eyes == null) return; // a window is open

        // Clicking puts the mouse back into "look around" mode (after Esc freed it).
        if (Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        Ray ray = new Ray(eyes.transform.position, eyes.transform.forward);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, reach))
        {
            Interactable thing = hit.collider.GetComponentInParent<Interactable>();
            if (thing != null && thing.canUse)
                LookingAt = thing;
        }

        bool justClosedAWindow = Time.frameCount == PlayerLock.ReleasedOnFrame;
        if (LookingAt != null && Input.GetKeyDown(KeyCode.E) && !justClosedAWindow && LookingAt.onUse != null)
            LookingAt.onUse();
    }

    void OnGUI()
    {
        if (PlayerLock.IsFrozen) return;

        GameUI.Crosshair();
        if (LookingAt != null)
            GameUI.Prompt("[E]  " + LookingAt.prompt);
    }
}
