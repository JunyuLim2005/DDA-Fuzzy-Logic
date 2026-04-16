using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    public float damageGiven;
    private float attackRange = 10f; // keep it tight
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
        Transform playerPos = GameObject.FindGameObjectWithTag("Player").transform;
        if(playerPos == null)
        {
            Debug.Log("Empty playerPos");
            return;
        }
        float dist = Vector3.Distance(transform.position, playerPos.position);

        if (dist <= attackRange)
        {
            // Deal damage to player
            PlayerState hp = player.FindPlayerState("HP");

            if (hp != null)
            {
                hp.varValue -= damageGiven;
            }
            else
            {
                Debug.Log("NoHp");
            }

                // Destroy enemy after hitting
                Destroy(gameObject);
        }
    }
}