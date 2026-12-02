using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [Header("TerveysAsetukset")]
    [SerializeField] private float maxHealth = 5f;
    [SerializeField] private int moneyWorth = 50;
    [SerializeField] private int playerDamageOnLeak = 1;

    [Header("Visual effect")]
    [SerializeField] private GameObject deathEffectPrefab;
    private float currentHealth;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        currentHealth -= amount;

        if (currentHealth < 0)
        {
            Die();
        }
    }
    public void ReachGoal()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoseLife(playerDamageOnLeak);
        }
        Destroy(gameObject);
    }
    private void Die()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddMoney(moneyWorth);
        }
        SpawnDeathEffect();
        Destroy(gameObject);
    }
    private void SpawnDeathEffect()
    {
        if (deathEffectPrefab == null) return;
        Vector3 spawnPos = transform.position + Vector3.up * 0.4f;
        Instantiate(deathEffectPrefab, spawnPos, Quaternion.identity);
    }
}
