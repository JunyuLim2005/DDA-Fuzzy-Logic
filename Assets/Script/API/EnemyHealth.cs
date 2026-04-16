using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public float maxHP;
    public float currentHP;
    public float coin;

    public void Initialize(float hp,float coin)
    {
        maxHP = hp;
        currentHP = hp;
        this.coin=coin;
    }

    public void TakeDamage(float amount)
    {
        currentHP -= amount;
        if (currentHP <= 0f) Die();
    }

    void Die()
    {
        WaveManager wm = Object.FindObjectOfType<WaveManager>();
        if (wm != null) wm.OnEnemyDied(gameObject);
        Destroy(gameObject);
    }
}
