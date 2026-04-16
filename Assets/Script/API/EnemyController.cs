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
        MoveToPlayer();
    }

    void MoveToPlayer()
    {
        if (playerTransform == null) return;

        Vector3 dir = playerTransform.position - transform.position;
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