using UnityEngine;

public class PotionShopBillboard : MonoBehaviour
{
    private Camera targetCamera;
    private void Start() { targetCamera = Camera.main; }
    private void LateUpdate()
    {
        if (targetCamera == null) return;
        Vector3 flat = targetCamera.transform.position - transform.position;
        flat.y = 0f;
        if (flat.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
    }
}
