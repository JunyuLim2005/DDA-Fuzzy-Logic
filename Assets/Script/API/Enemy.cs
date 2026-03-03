
using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;


public enum EnemyType { normal, elite, boss }
[System.Serializable]
public class Enemy
{
    public string name;
    public GameObject prefab;
    
    public EnemyType type;
    public List<EnemyState> enemyStateList = new List<EnemyState>();

    public EnemyState FindEnemyState(string name)
    {
        int low = 0;
        int high = enemyStateList.Count - 1;

        while (low <= high)
        {
            int mid = low + (high - low) / 2;
            int comparison = string.Compare(enemyStateList[mid].varName, name);

            if (comparison == 0)
            {
                Debug.Log("Found: " + enemyStateList[mid].varValue);
                return enemyStateList[mid];
            }

            if (comparison < 0)
                low = mid + 1;
            else
                high = mid - 1;
        }
        Debug.Log("State not found.");
        return null;
    }

    public void ChangeEnemyState(string name, float value)
    {
        EnemyState state = FindEnemyState(name);
        if (state == null) return;
        state.varValue = value;
    }
}
