using UnityEngine;
using System.Collections.Generic;

public class EnemyManager : MonoBehaviour
{
    public List<Enemy> enemyList = new List<Enemy>();

    private void Start()
    {
        foreach (var enemy in enemyList)
            enemy.enemyStateList.Sort((a, b) => a.varName.CompareTo(b.varName));
    }
}
