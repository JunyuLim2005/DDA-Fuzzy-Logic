using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

public enum EnemyType { NORMAL, ELITE, BOSS }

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
                return enemyStateList[mid];

            if (comparison < 0)
                low = mid + 1;
            else
                high = mid - 1;
        }
        Debug.Log("State not found: " + name);
        return null;
    }

    public void ChangeEnemyState(string name, float value)
    {
        EnemyState state = FindEnemyState(name);
        if (state == null) return;
        state.varValue = value;
    }

    public void InitializePrefab(GameObject instance)
    {
        EnemyHealth health = instance.GetComponent<EnemyHealth>();
        if (health != null)
        {
            EnemyState hpState = FindEnemyState("HP");
            float hp = hpState != null ? hpState.varValue : 100f;
            EnemyState coinState = FindEnemyState("Coin");
            float coin = coinState != null ? coinState.varValue : 100f;
            health.Initialize(hp,coin);
        }
        else Debug.LogWarning("EnemyHealth missing on: " + name);

        EnemyController controller = instance.GetComponent<EnemyController>();
        if (controller != null)
        {
            EnemyState speedState = FindEnemyState("RunSpeed");
            float speed = speedState != null ? speedState.varValue : 3f;
            controller.Initialize(speed);
        }
        else Debug.LogWarning("EnemyController missing on: " + name);

        EnemyAttack attack = instance.GetComponent<EnemyAttack>();
        if (attack != null)
        {
            EnemyState dmgState = FindEnemyState("DamageGiven");
            float dmg = dmgState != null ? dmgState.varValue : 10f;
            attack.Initialize(dmg);
        }
        else Debug.LogWarning("EnemyAttack missing on: " + name);
    }
}