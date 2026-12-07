using System.Collections.Generic;
using UnityEngine;

public class ShipDeckBuff : MonoBehaviour
{
    public enum LengthAxis
    {
        ForwardZ,
        RightX
    }
    [Header("Snap Spots")]
    [SerializeField] private Transform[] snapSpots;
    [SerializeField] private float snapSearchRadius = 1.2f;
    [SerializeField] private float spotOccupiedCheckRadius = 0.35f;

    [Header("Ship tower Buffs")]
    [SerializeField] private float damageMultiplier = 2f;
    [SerializeField] private float rangeMultiplier = 1.5f;
    [SerializeField] private float fireRateMultiplier = 1.5f;

    [Header("Water Fit Check")]
    [SerializeField] private LengthAxis lengthAxis = LengthAxis.ForwardZ;
    [SerializeField] private float tileSpacing = 1f;
    [SerializeField] private int requiredWaterTiles = 5;
    [SerializeField] private LayerMask waterLayerMask;
    [SerializeField] private LayerMask landOrObstacleMask;
    [SerializeField] private Vector3 hullCheckHalfExtents = new Vector3(0.5f, 0.3f, 1.8f);
    [SerializeField] private float waterCheckDepth = 2f;

    private readonly HashSet<Tower> buffedTowers = new HashSet<Tower>();

    private Vector3 GetAxisDirection(Quaternion rotation)
    {
        return lengthAxis == LengthAxis.ForwardZ
            ? rotation * Vector3.forward : rotation * Vector3.right;
    }
    public bool CanFitInWater(Vector3 position, Quaternion rotation)
    {
        Vector3 bodyCheckCenter = position + rotation * Vector3.up * 0.4f;
        if (Physics.CheckBox(bodyCheckCenter, hullCheckHalfExtents, rotation, landOrObstacleMask))
        {
            return false;
        }

        int halfCount = requiredWaterTiles / 2;
        Vector3 axis = GetAxisDirection(rotation);

        for (int i = -halfCount; i <= halfCount; i++)
        {
            Vector3 samplePos = position + axis * (i * tileSpacing);
            Vector3 rayOrigin = samplePos + Vector3.up * 0.75f;

            if (!Physics.Raycast(rayOrigin, Vector3.down, waterCheckDepth, waterLayerMask))
            {
                return false;
            }
        }

        return true;
    }

    public bool TryGetNearestFreeSnapSpot(Vector3 worldPoint, out Transform freeSpot)
    {
        freeSpot = null;
        if (snapSpots == null || snapSpots.Length == 0) return false;

        float bestDistance = snapSearchRadius;

        foreach (Transform spot in snapSpots)
        {
            if (spot == null) continue;
            if (IsSpotOccupied(spot.position)) continue;

            float dist = Vector3.Distance(worldPoint, spot.position);
            if (dist <= bestDistance)
            {
                bestDistance = dist;
                freeSpot = spot;
            }
        }

        return freeSpot != null;
    }

    public bool IsSpotOccupied(Vector3 spotPosition)
    {
        Collider[] hits = Physics.OverlapSphere(spotPosition + Vector3.up * 0.25f, spotOccupiedCheckRadius);
        foreach (Collider hit in hits)
        {
            if (hit.GetComponentInParent<Tower>() != null)
            {
                return true;
            }
        }
        return false;
    }

    public void PlaceTowerOnSpot(Tower tower, Transform spot)
    {
        if (tower == null || spot == null) return;

        tower.transform.SetParent(spot);
        tower.transform.position = spot.position;
        tower.transform.rotation = spot.rotation;

        if (!buffedTowers.Contains(tower))
        {
            tower.ApplyShipBuff(damageMultiplier, rangeMultiplier, fireRateMultiplier);
            buffedTowers.Add(tower);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (snapSpots != null)
        {
            Gizmos.color = Color.cyan;
            foreach (Transform spot in snapSpots)
            {
                if (spot != null)
                {
                    Gizmos.DrawWireSphere(spot.position, 0.3f);
                }
            }
        }

        Gizmos.color = Color.yellow;
        int halfCount = requiredWaterTiles / 2;
        Vector3 axis = GetAxisDirection(transform.rotation);
        for (int i = -halfCount; i <= halfCount; i++)
        {
            Vector3 p = transform.position + axis * (i * tileSpacing) + Vector3.up * 0.1f;
            Gizmos.DrawWireSphere(p, 0.22f);
        }
    }
}
