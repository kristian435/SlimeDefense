using UnityEngine;

public class FreeCamBounds : MonoBehaviour
{
    [Header("Huoneen mitat")]
    [SerializeField] private Vector3 minBounds = new Vector3(-15f, 2f, -15f);
    [SerializeField] private Vector3 maxBounds = new Vector3(15f, 20f, 15f);

    private void LateUpdate()
    {
        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, minBounds.x, maxBounds.x);
        pos.y = Mathf.Clamp(pos.y, minBounds.y, maxBounds.y);
        pos.z = Mathf.Clamp(pos.z, minBounds.z, maxBounds.z);
        transform.position = pos;
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 center = (minBounds + maxBounds) * 0.5f;
        Vector3 size = maxBounds - minBounds;
        Gizmos.DrawWireCube(center, size);
    }
}
