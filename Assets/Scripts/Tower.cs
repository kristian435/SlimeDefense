using UnityEngine;

public class Tower : MonoBehaviour
{
    [Header("Yleiset tiedot")]
    public string towerName = "Gun Tower";

    [Header("Ampumis Asetukset")]
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform[] firePoints;
    [SerializeField] public float range = 5f;
    [SerializeField] private float fireRate = 1f;
    [SerializeField] public float damage = 50f;

    [Header("P‰ivitys asetukset")]
    public int upgradeCost = 50;

    [Header("K‰‰ntymis asetukset")]
    [SerializeField] private Transform partToRotate;
    [SerializeField] private float turnSpeed = 20f;

    public int buildCost { get; private set; }
    private int totalInvested;

    private float shipDamageMult = 1f;
    private float shipRangeMult = 1f;
    private float shipFireRateMult = 1f;

    private Transform target;
    private float fireCountdown = 0f;
    private TowerShootingAudio shootingAudio;

    private void Awake()
    {
        shootingAudio = GetComponentInChildren<TowerShootingAudio>();
    }

    private void Start()
    {
        InvokeRepeating("UpdateTarget", 0f, 0.5f);
    }

    public void SetBuildCost(int cost)
    {
        buildCost = cost;
        totalInvested = cost;
    }
    public void ApplyShipBuff(float dmgMult, float rngMult, float rateMult)
    {
        shipDamageMult *= dmgMult;
        shipRangeMult *= rngMult;
        shipFireRateMult *= rateMult;

        damage *= dmgMult;
        range *= rngMult;
        fireRate *= rateMult;
    }

    void UpdateTarget()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        float shortestDistance = Mathf.Infinity;
        GameObject nearestEnemy = null;

        foreach (GameObject enemy in enemies)
        {
            float distanceToEnemy = Vector3.Distance(transform.position, enemy.transform.position);
            if (distanceToEnemy < shortestDistance)
            {
                shortestDistance = distanceToEnemy;
                nearestEnemy = enemy;
            }
        }

        if (nearestEnemy != null && shortestDistance <= range)
        {
            target = nearestEnemy.transform;
        }
        else
        {
            target = null;
        }
    }

    private void Update()
    {
        if (target == null) return;

        if (partToRotate != null)
        {
            Vector3 direction = target.position - partToRotate.position;
            direction.y = 0f;

            if (direction != Vector3.zero)
            {
                Quaternion lookRotation = Quaternion.LookRotation(direction);
                partToRotate.rotation = Quaternion.Lerp(partToRotate.rotation, lookRotation, Time.deltaTime * turnSpeed);
            }
        }
        

        // Ampuminen
        if (fireCountdown <= 0f)
        {
            Shoot();
            fireCountdown = 1f / fireRate;
        }

        fireCountdown -= Time.deltaTime;
    }

    private void Shoot()
    {
        if (firePoints == null || firePoints.Length == 0) return;
        bool firedAny = false;
        foreach (Transform firePoint in firePoints)
        {
            if (bulletPrefab != null && firePoint != null)
            {
                GameObject bulletGO = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
                Projectile projectile = bulletGO.GetComponent<Projectile>();

                if (projectile != null)
                {
                    projectile.Seek(target, damage);
                }
                firedAny = true;
            }
        }
        if (firedAny && shootingAudio != null)
        {
            shootingAudio.PlayShootSound();
        }
    }
    public void Upgrade()
    {
        totalInvested += upgradeCost;
        damage += 0.5f * shipDamageMult;
        range += 0.5f * shipRangeMult;
        upgradeCost = Mathf.RoundToInt(upgradeCost * 1.5f);
        Debug.Log("Tornia p‰ivitetty! Uusi damage: " + damage + ", sijoitettu yhteens‰: " + totalInvested);
    }
    public int GetRefundAmount()
    {
        return totalInvested / 2;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}