using UnityEngine;
using UnityEngine.EventSystems;

public class TowerPlacer : MonoBehaviour
{
    [Header("Sijoittelu ja Layerit")]
    [SerializeField] private LayerMask buildableLayerMask;
    [SerializeField] private LayerMask shipWaterLayerMask;
    [SerializeField] private LayerMask shipRaycastLayerMask;
    [SerializeField] private string placedTowerLayerName = "Tower";
    [SerializeField] private float heightOffset = 0f;

    [Header("Overlap esto")]
    [SerializeField] private LayerMask occupiedTowerLayerMask;
    [SerializeField] private float occupyCheckRadius = 0.4f;

    private GameObject currentPreviewTower;
    private int currentTowerCost;
    private GameObject currentSelectedTowerPrefab;
    private Camera cam;
    private void Start()
    {
        cam = Camera.main;
    }

    private void Update()
    {
        if (currentPreviewTower != null)
        {
            FollowMousePosition();

            if (Input.GetMouseButtonDown(0))
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                    return;
                TryBuildTower();
            }
            if (Input.GetMouseButtonDown(1))
            {
                Destroy(currentPreviewTower);
                currentPreviewTower = null;
                currentSelectedTowerPrefab = null;
            }
        }
    }
    
    public void SelectTowerToBuild(GameObject towerPrefab, int cost)
    {
        currentTowerCost = cost;
        currentSelectedTowerPrefab = towerPrefab;

        if (GameManager.Instance != null && GameManager.Instance.PlayerMoney < currentTowerCost)
        {
            Debug.LogWarning("Ei tarpeeksi rahaa torniin!");
            return;
        }
        if (currentPreviewTower != null)
        {
            Destroy(currentPreviewTower);
        }
        currentPreviewTower = Instantiate(towerPrefab);

        Tower towerScript = currentPreviewTower.GetComponent<Tower>();
        if (towerScript != null) towerScript.enabled = false;

        Collider[] colliders = currentPreviewTower.GetComponentsInChildren<Collider>();
        foreach (Collider col in colliders)
        {
            col.enabled = false;
        }
    }
    private Vector3 GetSnappedPosition(RaycastHit hit)
    {
        Bounds bounds = hit.collider.bounds;
        return new Vector3(bounds.center.x,bounds.max.y + heightOffset, bounds.center.z);
    }

    private int GetRayMaskForCurrentPreview()
    {
        bool isShip = currentPreviewTower != null && currentPreviewTower.GetComponent<ShipDeckBuff>() != null;
        if (isShip)
        {
            return shipWaterLayerMask.value != 0 ? shipWaterLayerMask.value : buildableLayerMask.value;
        }
        return buildableLayerMask.value | shipRaycastLayerMask.value;
    }
    private void FollowMousePosition()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        int rayMask = GetRayMaskForCurrentPreview();
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, rayMask))
        {
            ShipDeckBuff hitShip = currentPreviewTower.GetComponent<ShipDeckBuff>() == null
                ? hit.collider.GetComponentInParent<ShipDeckBuff>()
                : null;

            if (hitShip != null && hitShip.TryGetNearestFreeSnapSpot(hit.point, out Transform freeSpot))
            {
                currentPreviewTower.transform.position = freeSpot.position;
                currentPreviewTower.transform.rotation = freeSpot.rotation;
            }
            else
            {
                currentPreviewTower.transform.position = GetSnappedPosition(hit);
                currentPreviewTower.transform.rotation = Quaternion.identity;
            }
        }
    }
    private bool IsSpotOccupied(Vector3 snapPosition)
    {
        Vector3 checkCenter = snapPosition + Vector3.up * 0.5f;
        return Physics.CheckSphere(checkCenter, occupyCheckRadius, occupiedTowerLayerMask);
    }
    private void TryBuildTower()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        int rayMask = GetRayMaskForCurrentPreview();
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, rayMask))
        {
            ShipDeckBuff previewShipBuff = currentPreviewTower != null
                ? currentPreviewTower.GetComponent<ShipDeckBuff>()
                : null;

            Vector3 finalPos;
            Quaternion finalRot = Quaternion.identity;
            ShipDeckBuff targetShip = null;
            Transform targetSpot = null;

            if (previewShipBuff != null)
            {
                Vector3 candidatePos = GetSnappedPosition(hit);
                if (!previewShipBuff.CanFitInWater(candidatePos, Quaternion.identity))
                {
                    Debug.LogWarning("Laiva ei mahdu viiteen vesiruutuun tästä kohdasta!");
                    return;
                }
                finalPos = candidatePos;
            }
            else
            {
                ShipDeckBuff hitShip = hit.collider.GetComponentInParent<ShipDeckBuff>();
                if (hitShip != null)
                {
                    if (!hitShip.TryGetNearestFreeSnapSpot(hit.point, out Transform freeSpot))
                    {
                        Debug.LogWarning("Laivassa ei ole vapaata SnapSpot-paikkaa tässä kohtaa!");
                        return;
                    }

                    targetShip = hitShip;
                    targetSpot = freeSpot;
                    finalPos = freeSpot.position;
                    finalRot = freeSpot.rotation;
                }
                else
                {
                    if (((1 << hit.collider.gameObject.layer) & buildableLayerMask.value) == 0)
                        return;

                    BuildSite buildSite = hit.collider.GetComponentInParent<BuildSite>();
                    if (buildSite != null && !buildSite.IsAvailable())
                        return;

                    Vector3 snappedPos = GetSnappedPosition(hit);
                    if (IsSpotOccupied(snappedPos))
                    {
                        Debug.LogWarning("Tässä ruudussa on jo torni!");
                        return;
                    }

                    finalPos = snappedPos;
                }
            }

            if (GameManager.Instance != null && GameManager.Instance.SpendMoney(currentTowerCost))
            {
                currentPreviewTower.transform.position = finalPos;
                currentPreviewTower.transform.rotation = finalRot;

                Transform indicator = currentPreviewTower.transform.Find("RangeIndicator");
                if (indicator != null)
                {
                    Destroy(indicator.gameObject);
                }

                Tower towerScript = currentPreviewTower.GetComponent<Tower>();
                if (towerScript != null)
                {
                    towerScript.SetBuildCost(currentTowerCost);
                    towerScript.enabled = true;
                }

                Collider[] colliders = currentPreviewTower.GetComponentsInChildren<Collider>();
                foreach (Collider col in colliders)
                {
                    col.enabled = true;
                }

                if (previewShipBuff == null)
                {
                    int towerLayer = LayerMask.NameToLayer(placedTowerLayerName);
                    if (towerLayer != -1)
                    {
                        currentPreviewTower.layer = towerLayer;
                        foreach (Transform child in currentPreviewTower.GetComponentsInChildren<Transform>())
                        {
                            child.gameObject.layer = towerLayer;
                        }
                    }
                }
                if (targetShip != null && targetSpot != null && towerScript != null)
                {
                    targetShip.PlaceTowerOnSpot(towerScript, targetSpot);
                }

                currentPreviewTower = null;
                currentSelectedTowerPrefab = null;
                Debug.Log(previewShipBuff != null ? "Laiva sijoitettu onnistuneesti!" : "Torni sijoitettu onnistuneesti!");
            }
            else
            {
                Destroy(currentPreviewTower);
                currentPreviewTower = null;
                currentSelectedTowerPrefab = null;
            }
        }
    }
    public void CancelSelection()
    {
        if (currentPreviewTower != null)
        {
            Destroy(currentPreviewTower);
            currentPreviewTower = null;
        }
        currentSelectedTowerPrefab = null;
    }
}
