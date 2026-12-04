using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PotionShopFirstPersonController : MonoBehaviour
{
    public Transform cameraPivot;
    public float walkSpeed = 3.2f;
    public float mouseSensitivity = 0.11f;
    public float gravity = -18f;
    public float jumpHeight = 0f;
    private CharacterController motor;
    private float pitch;
    private float verticalSpeed;

    private void Awake()
    {
        motor = GetComponent<CharacterController>();
        if (cameraPivot == null && Camera.main != null) cameraPivot = Camera.main.transform;
        SetCursor(true);
    }

    private void Update()
    {
        if (Keyboard.current == null || Mouse.current == null) return;
        if (Keyboard.current.escapeKey.wasPressedThisFrame || (PotionShopUI.IsOpen && Keyboard.current.eKey.wasPressedThisFrame))
        {
            if (PotionShopUI.IsOpen) PotionShopUI.Instance.Close();
            else SetCursor(Cursor.lockState != CursorLockMode.Locked);
        }
        if (PotionShopUI.IsOpen) return;
        if (Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) SetCursor(true);
        if (Cursor.lockState != CursorLockMode.Locked) return;

        Vector2 look = Mouse.current.delta.ReadValue() * mouseSensitivity;
        transform.Rotate(Vector3.up, look.x, Space.World);
        pitch = Mathf.Clamp(pitch - look.y, -82f, 82f);
        if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        Vector2 move = Vector2.zero;
        if (Keyboard.current.wKey.isPressed) move.y += 1;
        if (Keyboard.current.sKey.isPressed) move.y -= 1;
        if (Keyboard.current.dKey.isPressed) move.x += 1;
        if (Keyboard.current.aKey.isPressed) move.x -= 1;
        Vector3 planar = (transform.right * move.x + transform.forward * move.y).normalized * walkSpeed;
        if (motor.isGrounded && verticalSpeed < 0f) verticalSpeed = -1.5f;
        verticalSpeed += gravity * Time.deltaTime;
        motor.Move((planar + Vector3.up * verticalSpeed) * Time.deltaTime);
    }

    public static void SetCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
