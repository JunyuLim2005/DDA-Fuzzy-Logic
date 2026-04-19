using UnityEngine;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class Tower : MonoBehaviour
{
    [Header("Tower Stats")]
    public float attackRange = 0f;
    public float damage = 10f;
    public float fireRate = 1f;

    [Header("Laser")]
    public LineRenderer laserLine;
    public float laserDuration = 0.05f;

    [Header("Range Visualization")]
    public bool showRangeInGame = true;
    public Color rangeColor = new Color(1f, 0.85f, 0.1f, 0.6f);
    public RangeRingStyle ringStyle = RangeRingStyle.Solid;
    [Range(32, 128)]
    public int ringSegments = 64;

    public enum RangeRingStyle { Solid, Dashed, Filled }

    private float fireCooldown = 0f;
    private float laserTimer = 0f;
    private Transform currentTarget;

    // Range ring
    private LineRenderer rangeRing;
    private float pulseTimer = 0f;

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
        if (laserLine == null)
        {
            laserLine = gameObject.AddComponent<LineRenderer>();
            laserLine.startWidth = 0.05f;
            laserLine.endWidth = 0.05f;
            laserLine.material = new Material(Shader.Find("Sprites/Default"));
            laserLine.startColor = Color.red;
            laserLine.endColor = new Color(1f, 0.3f, 0f);
            laserLine.positionCount = 2;
        }
        laserLine.enabled = false;

        BuildRangeRing();
    }

    void BuildRangeRing()
    {
        GameObject ringObj = new GameObject("RangeRing");
        ringObj.transform.SetParent(transform);
        ringObj.transform.localPosition = Vector3.zero;
        ringObj.transform.localRotation = Quaternion.identity;

        rangeRing = ringObj.AddComponent<LineRenderer>();
        rangeRing.useWorldSpace = false;
        rangeRing.loop = true;
        rangeRing.widthMultiplier = 0.06f;
        rangeRing.material = new Material(Shader.Find("Sprites/Default"));
        rangeRing.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rangeRing.receiveShadows = false;

        RefreshRingGeometry();
        rangeRing.enabled = showRangeInGame;
    }

    public void RefreshRingGeometry()
    {
        if (rangeRing == null) return;

        int segs = (ringStyle == RangeRingStyle.Dashed) ? ringSegments * 2 : ringSegments;
        rangeRing.positionCount = segs;

        for (int i = 0; i < segs; i++)
        {
            // For dashed style, alternate visible/hidden by skewing radius
            bool isDash = (ringStyle == RangeRingStyle.Dashed) && (i % 2 == 1);
            float r = isDash ? 0f : attackRange;

            float angle = (i / (float)segs) * Mathf.PI * 2f;
            rangeRing.SetPosition(i, new Vector3(
                Mathf.Sin(angle) * r,
                0.05f,   // slight Y offset to stay above ground
                Mathf.Cos(angle) * r
            ));
        }

        Color c = rangeColor;
        rangeRing.startColor = c;
        rangeRing.endColor = c;
    }

    void Update()
    {
        fireCooldown -= Time.deltaTime;
        laserTimer -= Time.deltaTime;

        if (laserTimer <= 0f)
            laserLine.enabled = false;

        // Re-acquire target every frame ¡ª never trust a stale target
        currentTarget = GetFirstEnemyInRange();

        // If target moved out of range or died, stop shooting
        if (currentTarget == null)
        {
            laserLine.enabled = false;
            return;
        }

        Vector3 dir = (currentTarget.position - transform.position);
        dir.y = 0f;
        if (dir != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(dir);

        if (fireCooldown <= 0f)
        {
            Shoot(currentTarget);
            fireCooldown = 1f / fireRate;
        }
    }
    // Call this at runtime if you change attackRange dynamically
    public void SetRange(float newRange)
    {
        attackRange = newRange;
        RefreshRingGeometry();
    }

    public void SetRingVisible(bool visible)
    {
        showRangeInGame = visible;
        if (rangeRing != null)
            rangeRing.enabled = visible;
    }

    Transform GetFirstEnemyInRange()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, attackRange);

        Transform best = null;
        float closestDist = Mathf.Infinity;

        foreach (Collider hit in hits)
        {
            // Walk up to find EnemyController in case collider is on a child object
            EnemyController ec = hit.GetComponentInParent<EnemyController>();
            if (ec == null) continue;

            // Use the EnemyController's transform, not the collider's
            Transform enemyRoot = ec.transform;

            // STRICT range check using flat XZ distance (ignore Y height differences)
            Vector3 toEnemy = enemyRoot.position - transform.position;
            toEnemy.y = 0f;
            float dist = toEnemy.magnitude;

            if (dist > attackRange) continue; // hard reject anything outside range

            if (dist < closestDist)
            {
                closestDist = dist;
                best = enemyRoot;
            }
        }

        return best;
    }

    void Shoot(Transform target)
    {
        // Final safety check before dealing damage
        float dist = Vector3.Distance(
            new Vector3(transform.position.x, 0, transform.position.z),
            new Vector3(target.position.x, 0, target.position.z)
        );

        if (dist > attackRange) return; // refuse to shoot out-of-range targets

        EnemyHealth health = target.GetComponent<EnemyHealth>();
        if (health == null)
            health = target.GetComponentInParent<EnemyHealth>();

        if (health != null)
            health.TakeDamage(damage);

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

    // Allows live editing the range from the Inspector
    void OnValidate()
    {
        if (rangeRing != null)
            RefreshRingGeometry();
    }
}