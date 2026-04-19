using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    public float damageGiven;
    private float attackRange = 10f;
    private EnemyController controller;
    PlayerStateManager player;

    public void Initialize(float damage)
    {
        damageGiven = damage;
    }

    void Awake()
    {
        controller = GetComponent<EnemyController>();
        player = FindAnyObjectByType<PlayerStateManager>();
    }

    void Update()
    {
        if (player == null)
        {
            Debug.Log("Empty player");
            return;
        }

        Transform closestPlayer = GetClosestPlayer();
        if (closestPlayer == null)
        {
            Debug.Log("Empty playerPos");
            return;
        }

        float dist = Vector3.Distance(transform.position, closestPlayer.position);
        if (dist <= attackRange)
        {
            PlayerState hp = player.FindPlayerState("HP");
            if (hp != null)
            {
                hp.varValue -= damageGiven;
            }
            else
            {
                Debug.Log("NoHp");
            }

            Destroy(gameObject);

            if(hp != null && hp.varValue <= 0)
            {
                Debug.Log("Player Dead.");
            }
        }
               
    }

    Transform GetClosestPlayer()
    {
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        if (players.Length == 0) return null;

        Transform closest = null;
        float minDist = Mathf.Infinity;

        foreach (GameObject p in players)
        {
            float dist = Vector3.Distance(transform.position, p.transform.position);
            if (dist < minDist)
            {
                minDist = dist;
                closest = p.transform;
            }
        }

        return closest;
    }
}