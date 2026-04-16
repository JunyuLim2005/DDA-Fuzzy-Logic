using UnityEngine;

public class TowerHealth : MonoBehaviour
{
    [Header("Tower Stats")]
    public float maxHP = 200f;
    public float currentHP;

    void Start()
    {
        currentHP = maxHP;
    }

    public void TakeDamage(float amount)
    {
        currentHP -= amount;
        Debug.Log(gameObject.name + " HP: " + currentHP);

        if (currentHP <= 0f) Die();
    }

    void Die()
    {
        TowerManager.Instance.UnregisterTower(transform);
        Destroy(gameObject);
    }
}