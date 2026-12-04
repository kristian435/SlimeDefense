using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(ShopButton))]
public class TowerDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Dependencies (optional, search if empty)")]
    [SerializeField] private ShopButton shopButton;
    [SerializeField] private TowerPlacer towerPlacer;
    [SerializeField] private Camera mainCamera;

    [Header("Placement and Layers")]
    [SerializeField] private LayerMask buildableLayerMask;
    [SerializeField] private string placedTowerLayerName = "Tower";
    [SerializeField] private float heightOffset = 0f;

    [Header("Prevent overlap")]
    [SerializeField] private LayerMask occupiedTowerLayerMask;
    [SerializeField] private float occupyCheckRadius = 0.4f;

    private GameObject currentGhost;
    private bool isDragging;

    private void Awake()
    {
        if (shopButton == null) shopButton = GetComponent<ShopButton>();
        if (towerPlacer == null) towerPlacer = Object.FindAnyObjectByType<TowerPlacer>();
        if (mainCamera == null) mainCamera = Camera.main;
    }
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (shopButton == null) return;

        GameObject prefab = shopButton.TowerPrefab;
        int cost = shopButton.TowerCost;

        if (prefab == null) return;
        if (GameManager.Instance != null && GameManager.Instance.PlayerMoney < cost)
        {
            Debug.LogWarning("Ei tarpeeksi rahaa torniin!");
            return;
        }
        if (towerPlacer != null)
        {
            towerPlacer.CancelSelection();
        }
        isDragging = true;
        currentGhost = Instantiate(prefab);

        Tower towerScript = currentGhost.GetComponent<Tower>();
        if (towerScript != null) towerScript.enabled = false;
        foreach (Collider col in currentGhost.GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }
        UpdateGhostPosition(eventData.position);
    }
    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || currentGhost == null) return;
        UpdateGhostPosition(eventData.position);
    }
    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging) return;
        isDragging = false;
        if (currentGhost != null && shopButton != null)
        {
            UpdateGhostPosition(eventData.position);
            int cost = shopButton.TowerCost;

            if (TryGetValidBuildPosition(eventData.position, out Vector3 buildPos))
            {
                if (GameManager.Instance != null && GameManager.Instance.SpendMoney(cost))
                {
                    currentGhost.SetActive(true);
                    currentGhost.transform.position = buildPos;
                    currentGhost.transform.rotation = Quaternion.identity;

                    Transform indicator = currentGhost.transform.Find("RangeIndicator");
                    if (indicator != null)
                    {
                        Destroy(indicator.gameObject);
                    }

                    Tower towerScript = currentGhost.GetComponent<Tower>();
                    if (towerScript != null)
                    {
                        towerScript.SetBuildCost(cost);
                        towerScript.enabled = true;
                    }

                    foreach (Collider col in currentGhost.GetComponentsInChildren<Collider>())
                    {
                        col.enabled = true;
                    }

                    int towerLayer = LayerMask.NameToLayer(placedTowerLayerName);
                    if (towerLayer != -1)
                    {
                        currentGhost.layer = towerLayer;
                        foreach (Transform child in currentGhost.GetComponentsInChildren<Transform>())
                        {
                            child.gameObject.layer = towerLayer;
                        }
                    }

                    currentGhost = null;
                    Debug.Log("Torni sijoitettu raahaamalla!");
                }
                else
                {
                    Destroy(currentGhost);
                    currentGhost = null;
                }
            }
            else
            {
                Destroy(currentGhost);
                currentGhost = null;
            }
        }
    }
    private void UpdateGhostPosition(Vector2 screenPosition)
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null || currentGhost == null) return;
        Ray ray = mainCamera.ScreenPointToRay(screenPosition);
        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, buildableLayerMask))
        {
            currentGhost.SetActive(true);
            currentGhost.transform.position = GetSnappedPosition(hit);
        }
        else
        {
            currentGhost.SetActive(false);
        }
    }
    private bool TryGetValidBuildPosition(Vector2 screenPosition, out Vector3 snappedPos)
    {
        snappedPos = Vector3.zero;
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return false;

        Ray ray = mainCamera.ScreenPointToRay(screenPosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, buildableLayerMask))
            return false;

        BuildSite buildSite = hit.collider.GetComponentInParent<BuildSite>();
        if (buildSite != null && !buildSite.IsAvailable())
            return false;

        Vector3 candidatePos = GetSnappedPosition(hit);
        if (IsSpotOccupied(candidatePos))
            return false;

        snappedPos = candidatePos;
        return true;
    }
    private Vector3 GetSnappedPosition(RaycastHit hit)
    {
        Bounds bounds = hit.collider.bounds;
        return new Vector3(bounds.center.x, bounds.max.y + heightOffset, bounds.center.z);
    }

    private bool IsSpotOccupied(Vector3 snapPosition)
    {
        Vector3 checkCenter = snapPosition + Vector3.up * 0.5f;
        return Physics.CheckSphere(checkCenter, occupyCheckRadius, occupiedTowerLayerMask);
    }
}
