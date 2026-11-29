using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Enemy : MonoBehaviour
{
    [Header("Здоровье")]
    public float health = 30f;
    public float minImpactSpeed = 2f;     // слабее этого удара урона нет
    public float damageMultiplier = 5f;   // урон = скорость удара * множитель

    [Header("Эффекты")]
    public GameObject deathEffectPrefab;

    private bool isDead;

    void Start()
    {
        // Регистрация врага в менеджере
        if (GameManager.Instance != null)
            GameManager.Instance.RegisterEnemy(this);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDead) return;

        float speed = collision.relativeVelocity.magnitude;
        if (speed < minImpactSpeed) return;

        TakeDamage(speed * damageMultiplier);
    }

    public void TakeDamage(float damage)
    {
        if (isDead) return;

        health -= damage;
        if (health <= 0f)
            Die();
    }

    void Die()
    {
        isDead = true;

        if (deathEffectPrefab != null)
            Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);

        if (GameManager.Instance != null)
            GameManager.Instance.UnregisterEnemy(this);

        Destroy(gameObject);
    }

    // Если врага удалили иначе (например, упал за карту)
    void OnDestroy()
    {
        if (!isDead && GameManager.Instance != null)
            GameManager.Instance.UnregisterEnemy(this);
    }
}
