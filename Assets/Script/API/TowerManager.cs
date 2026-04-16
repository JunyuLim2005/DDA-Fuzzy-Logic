using UnityEngine;
using System.Collections.Generic;

public class TowerManager : MonoBehaviour
{
    public static TowerManager Instance;

    private List<Transform> towers = new List<Transform>();

    void Awake()
    {
        if (Instance != null && Instance != this)
            Destroy(gameObject);

        Instance = this;
    }

    public void RegisterTower(Transform tower)
    {
        Debug.Log("Registering: " + tower.name);

        if (!towers.Contains(tower))
            towers.Add(tower);
    }

    public void UnregisterTower(Transform tower)
    {
        towers.Remove(tower);
    }

    public Transform GetNearestTower(Vector3 position)
    {
        Transform nearest = null;
        float minDist = Mathf.Infinity;

        for (int i = towers.Count - 1; i >= 0; i--)
        {
            Transform tower = towers[i];

            if (tower == null || !tower.gameObject.activeInHierarchy)
            {
                towers.RemoveAt(i);
                continue;
            }

            float dist = Vector3.Distance(position, tower.position);
            if (dist < minDist)
            {
                minDist = dist;
                nearest = tower;
            }
        }

        return nearest;
    }

    public bool HasTowers()
    {
        // Clean up destroyed towers first
        towers.RemoveAll(t => t == null);
        return towers.Count > 0;
    }
}