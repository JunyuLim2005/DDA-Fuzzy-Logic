using UnityEngine;
using System.Collections.Generic;

public class Tower : MonoBehaviour
{
    [Header("Tower Stats")]
    public float attackRange = 8f;
    public float damage = 10f;
    public float fireRate = 1f;        // shots per second

    [Header("Laser")]
    public LineRenderer laserLine;
    public float laserDuration = 0.05f; // how long laser visually shows

    private float fireCooldown = 0f;
    private float laserTimer = 0f;
    private Transform currentTarget;

    void OnEnable()
    {
        if (TowerManager.Instance != null)
            TowerManager.Instance.RegisterTower(transform);
    }

    void OnDisable()
    {
        if (TowerManager.Instance != null)
            TowerManager.Instance.UnregisterTower(transform);
    }

    void OnDestroy()
    {
        if (TowerManager.Instance != null)
            TowerManager.Instance.UnregisterTower(transform);
    }

    void Start()
    {
        // Auto-create LineRenderer if not assigned
        if (laserLine == null)
        {
            laserLine = gameObject.AddComponent<LineRenderer>();
            laserLine.startWidth = 0.05f;
            laserLine.endWidth = 0.05f;
            laserLine.material = new Material(Shader.Find("Sprites/Default"));
            laserLine.startColor = Color.red;
            laserLine.endColor = new Color(1f, 0.3f, 0f); // orange tip
            laserLine.positionCount = 2;
        }

        laserLine.enabled = false;
    }

    void Update()
    {
        fireCooldown -= Time.deltaTime;
        laserTimer -= Time.deltaTime;

        // Hide laser after duration
        if (laserTimer <= 0f)
            laserLine.enabled = false;

        // Find first enemy in range
        currentTarget = GetFirstEnemyInRange();

        if (currentTarget == null) return;

        // Face target
        Vector3 dir = (currentTarget.position - transform.position);
        dir.y = 0f;
        if (dir != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(dir);

        // Shoot
        if (fireCooldown <= 0f)
        {
            Shoot(currentTarget);
            fireCooldown = 1f / fireRate;
        }
    }

    Transform GetFirstEnemyInRange()
    {
        // Find all colliders in range
        Collider[] hits = Physics.OverlapSphere(transform.position, attackRange);

        Transform first = null;
        float closestAngle = Mathf.Infinity;

        foreach (Collider hit in hits)
        {
            EnemyController ec = hit.GetComponent<EnemyController>();
            if (ec == null) continue;

            // "First" = closest to the target (tower or player)
            // Use distance from tower as priority
            float dist = Vector3.Distance(transform.position, hit.transform.position);
            if (dist < closestAngle)
            {
                closestAngle = dist;
                first = hit.transform;
            }
        }

        return first;
    }

    void Shoot(Transform target)
    {
        // Deal damage
        EnemyHealth health = target.GetComponent<EnemyHealth>();
        if (health != null)
            health.TakeDamage(damage);

        // Draw laser
        laserLine.enabled = true;
        laserLine.SetPosition(0, transform.position + Vector3.up * 0.5f);
        laserLine.SetPosition(1, target.position + Vector3.up * 0.5f);
        laserTimer = laserDuration;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}