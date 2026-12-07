using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(ShopButton))]
public class TowerDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Dependencies (optional, search if empty")]
    [SerializeField] private ShopButton shopButton;
    [SerializeField] private TowerPlacer towerPlacer;
    [SerializeField] private Camera mainCamera;

    [Header("Placement and Layers")]
    [SerializeField] private LayerMask buildableLayerMask;
    [SerializeField] private LayerMask shipRaycastLayerMask;
    [SerializeField] private string placedTowerLayerName = "Tower";
    [SerializeField] private float heightOffset = 0f;

    [Header("Prevent Overlap")]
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

            if (TryResolvePlacement(eventData.position, out Vector3 finalPos, out Quaternion finalRot, out ShipDeckBuff targetShip, out Transform targetSpot))
            {
                if (GameManager.Instance != null && GameManager.Instance.SpendMoney(cost))
                {
                    currentGhost.SetActive(true);
                    currentGhost.transform.position = finalPos;
                    currentGhost.transform.rotation = finalRot;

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

                    bool isShip = currentGhost.GetComponent<ShipDeckBuff>() != null;
                    if (!isShip)
                    {
                        int towerLayer = LayerMask.NameToLayer(placedTowerLayerName);
                        if (towerLayer != -1)
                        {
                            currentGhost.layer = towerLayer;
                            foreach (Transform child in currentGhost.GetComponentsInChildren<Transform>())
                            {
                                child.gameObject.layer = towerLayer;
                            }
                        }
                    }

                    if (targetShip != null && targetSpot != null && towerScript != null)
                    {
                        targetShip.PlaceTowerOnSpot(towerScript, targetSpot);
                    }

                    currentGhost = null;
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
        if (currentGhost == null) return;

        if (TryResolvePlacement(screenPosition, out Vector3 previewPos, out Quaternion previewRot, out _, out _))
        {
            currentGhost.SetActive(true);
            currentGhost.transform.position = previewPos;
            currentGhost.transform.rotation = previewRot;
        }
        else if (TryGetRawRayHit(screenPosition, out RaycastHit rawHit))
        {
            currentGhost.SetActive(true);
            currentGhost.transform.position = GetSnappedPosition(rawHit);
            currentGhost.transform.rotation = Quaternion.identity;
        }
        else
        {
            currentGhost.SetActive(false);
        }
    }

    private bool TryGetRawRayHit(Vector2 screenPosition, out RaycastHit hit)
    {
        hit = default;
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return false;

        Ray ray = mainCamera.ScreenPointToRay(screenPosition);
        int combinedMask = buildableLayerMask | shipRaycastLayerMask;
        return Physics.Raycast(ray, out hit, Mathf.Infinity, combinedMask);
    }

    private bool TryResolvePlacement(
        Vector2 screenPosition,
        out Vector3 finalPos,
        out Quaternion finalRot,
        out ShipDeckBuff targetShip,
        out Transform targetSpot)
    {
        finalPos = Vector3.zero;
        finalRot = Quaternion.identity;
        targetShip = null;
        targetSpot = null;

        if (currentGhost == null) return false;
        if (!TryGetRawRayHit(screenPosition, out RaycastHit hit)) return false;

        ShipDeckBuff ghostShipBuff = currentGhost.GetComponent<ShipDeckBuff>();
        if (ghostShipBuff != null)
        {
            Vector3 candidatePos = GetSnappedPosition(hit);
            Quaternion candidateRot = Quaternion.identity;

            if (!ghostShipBuff.CanFitInWater(candidatePos, candidateRot))
                return false;

            finalPos = candidatePos;
            finalRot = candidateRot;
            return true;
        }
        ShipDeckBuff hitShip = hit.collider.GetComponentInParent<ShipDeckBuff>();
        if (hitShip != null)
        {
            if (!hitShip.TryGetNearestFreeSnapSpot(hit.point, out Transform freeSpot))
                return false;

            targetShip = hitShip;
            targetSpot = freeSpot;
            finalPos = freeSpot.position;
            finalRot = freeSpot.rotation;
            return true;
        }

        // 3. Tavallinen maahan/BuildSiteen sijoitus
        if (((1 << hit.collider.gameObject.layer) & buildableLayerMask.value) == 0)
            return false;

        BuildSite buildSite = hit.collider.GetComponentInParent<BuildSite>();
        if (buildSite != null && !buildSite.IsAvailable())
            return false;

        Vector3 snappedPos = GetSnappedPosition(hit);
        if (IsSpotOccupied(snappedPos))
            return false;

        finalPos = snappedPos;
        finalRot = Quaternion.identity;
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