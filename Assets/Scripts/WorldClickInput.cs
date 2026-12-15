using UnityEngine;
using UnityEngine.InputSystem;

// Objects in the world (enemies, the boss weak spot) that react to a click or tap.
public interface IWorldClickable
{
    void OnWorldClick();
}

// Replaces the legacy OnMouseDown message, which needs the old Input Manager.
// Each press of the mouse or a touch casts a ray from the main camera and sends
// OnWorldClick to the front-most 2D collider under the pointer, as OnMouseDown did.
public class WorldClickInput : MonoBehaviour
{
    // Screen position of the pointer, for code that needs to know where a click landed.
    public static Vector2 PointerScreenPosition =>
        Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        var go = new GameObject(nameof(WorldClickInput));
        go.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(go);
        go.AddComponent<WorldClickInput>();
    }

    void Update()
    {
        Pointer pointer = Pointer.current;
        if (pointer == null || !pointer.press.wasPressedThisFrame)
            return;

        Camera cam = Camera.main;
        if (cam == null)
            return;

        Ray ray = cam.ScreenPointToRay(pointer.position.ReadValue());
        int mask = cam.cullingMask & cam.eventMask & ~(1 << 2); // skip the Ignore Raycast layer
        RaycastHit2D hit = Physics2D.GetRayIntersection(ray, Mathf.Infinity, mask);
        if (hit.collider != null && hit.collider.TryGetComponent(out IWorldClickable clickable))
            clickable.OnWorldClick();
    }
}
