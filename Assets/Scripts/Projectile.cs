using UnityEngine;

public class Projectile : MonoBehaviour
{
    private Transform target;
    [SerializeField] private float speed = 15f;
    [SerializeField] private float damage = 25f;

    [Header("Visual Effect")]
    [SerializeField] private GameObject hitEffectPrefab;

    public void Seek(Transform _target, float _damage)
    {
        target = _target;
        damage = _damage;
    }
    private void Update()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }
        Vector3 dir = target.position - transform.position;
        float distanceThisFrame = speed * Time.deltaTime;

        if (dir.magnitude <= distanceThisFrame)
        {
            HitTarget();
            return;
        }
        transform.Translate(dir.normalized * distanceThisFrame, Space.World);
        transform.LookAt(target);
    }
    private void HitTarget()
    {
        EnemyHealth enemyHealth = target.GetComponent<EnemyHealth>();
        if (enemyHealth != null)
        {
            enemyHealth.TakeDamage(damage);
        }
        SpawnHitEffect(transform.position);
        Destroy(gameObject);
    }
    private void SpawnHitEffect(Vector3 position)
    {
        if (hitEffectPrefab == null) return;
        Instantiate(hitEffectPrefab, position, Quaternion.identity);
    }
}
