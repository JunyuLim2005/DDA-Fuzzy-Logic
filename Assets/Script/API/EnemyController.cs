using UnityEngine;

public class EnemyController : MonoBehaviour
{
    private float moveSpeed;
    private Transform playerTransform;

    public void Initialize(float speed)
    {
        moveSpeed = speed;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            playerTransform = player.transform;
    }

    void Update()
    {
        MoveToClosestPlayer();
    }

    void MoveToClosestPlayer()
    {
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        if (players.Length == 0) return;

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

        if (closest == null) return;

        Vector3 dir = closest.position - transform.position;
        dir.y = 0f;
        if (dir.magnitude <= 0.1f) return;

        transform.position += dir.normalized * moveSpeed * Time.deltaTime;
        if (dir != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(dir);
    }

    public Transform GetPlayer()
    {
        return playerTransform;
    }
}