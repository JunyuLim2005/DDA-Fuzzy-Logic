using System.Collections;
using System.Collections.Generic;
using Unity.Burst.Intrinsics;
using UnityEngine;
using static UnityEngine.Rendering.DebugUI.Table;

public class WaveManager : MonoBehaviour
{
    [Header("References")]
    public PlayerStateManager playerStateManager;
    public EnemyManager enemyManager;

    [Header("Fuzzy Inputs")]
    public List<FuzzyInput> fuzzyInputs = new List<FuzzyInput>();

    [Header("Fuzzy Rules")]
    public List<FuzzyRule> rules = new List<FuzzyRule>();

    [Header("Wave Settings")]
    public int baseEnemyCount = 10;
    public int increasePerWave = 3;
    public int currentEnemyCount = 0;

    [Header("Spawn Settings")]
    public List<Transform> spawnPoints;
    private List<GameObject> spawnedEnemies = new List<GameObject>();
    private int spawnIndex = 0;

    [Header("Difficulty Output Values")]
    public float easyMultiplier = 0.8f;
    public float normalMultiplier = 1.0f;
    public float hardMultiplier = 1.3f;

    [Header("Debug")]
    public float currentDifficulty;

    // =========================
    // START WAVE
    // =========================

    void Start()
    {
        Debug.Log("Wave Start Called");
        StartWave();
        GenerateWaveEnemies();
    }

    void Update()
    {
        // ===== Wave +1 =====
        if (Input.GetKeyDown(KeyCode.Space))
        {
            ClearAllEnemies();
            var waveState = playerStateManager.FindPlayerState("Wave");

            if (waveState != null)
            {
                waveState.varValue++;
            }
            Debug.Log("Wave : " + waveState);

            StartWave();
            GenerateWaveEnemies();
        }

        // ===== ¼ÓÇ® =====
        if (Input.GetKeyDown(KeyCode.Equals))
        {
            ModifyPlayerState("Coin", 50f);
        }

        // ===== ¼õÇ® =====
        if (Input.GetKeyDown(KeyCode.Minus))
        {
            ModifyPlayerState("Coin", -50f);
        }

        // ===== ¼ÓÑª =====
        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            ModifyPlayerState("HP", 10f);
        }

        // ===== ¿ÛÑª =====
        if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            ModifyPlayerState("HP", -10f);
        }
    }

    void ModifyPlayerState(string stateName, float amount)
    {
        var state = playerStateManager.FindPlayerState(stateName);

        if (state == null)
        {
            Debug.LogWarning("State not found: " + stateName);
            return;
        }

        state.varValue += amount;

        Debug.Log(stateName + " changed to: " + state.varValue);
    }

    public void StartWave()
    {
        spawnIndex = 0;
        currentDifficulty = CalculateDifficulty();
        ApplyDifficultyToEnemies(currentDifficulty);

        Debug.Log("Wave Difficulty Multiplier: " + currentDifficulty);
    }

    float EvaluateCondition(FuzzyCondition condition)
    {
        if (condition.inputIndex < 0 || condition.inputIndex >= fuzzyInputs.Count)
            return 0f;

        FuzzyInput input = fuzzyInputs[condition.inputIndex];

        var state = playerStateManager.FindPlayerState(input.playerStateName);
        if (state == null)
            return 0f;

        float value = state.varValue;

        switch (condition.level)
        {
            case FuzzyLevel.Low:
                return input.low.Evaluate(value);

            case FuzzyLevel.Medium:
                return input.medium.Evaluate(value);

            case FuzzyLevel.High:
                return input.high.Evaluate(value);
        }

        return 0f;
    }

    float EvaluateRule(FuzzyRule rule)
    {
        if (rule.conditions.Count == 0)
            return 0f;

        float result = EvaluateCondition(rule.conditions[0]);

        for (int i = 1; i < rule.conditions.Count; i++)
        {
            float conditionValue = EvaluateCondition(rule.conditions[i]);

            if (rule.operatorType == FuzzyOperator.AND)
                result = Mathf.Min(result, conditionValue);
            else
                result = Mathf.Max(result, conditionValue);
        }

        return result;
    }

    float CalculateDifficulty()
    {
        List<float> outputs = new List<float>();
        List<float> strengths = new List<float>();

        foreach (var rule in rules)
        {
            float strength = EvaluateRule(rule);

            if (strength <= 0f)
                continue;

            float outputValue = 0f;

            switch (rule.output)
            {
                case FuzzyLevel.Low:
                    outputValue = easyMultiplier;
                    break;
                case FuzzyLevel.Medium:
                    outputValue = normalMultiplier;
                    break;
                case FuzzyLevel.High:
                    outputValue = hardMultiplier;
                    break;
            }

            outputs.Add(outputValue);
            strengths.Add(strength);
        }

        if (outputs.Count == 0)
            return normalMultiplier;

        return FuzzyCalculation.DefuzzifyCentroid(outputs, strengths);
    }

    void ApplyDifficultyToEnemies(float multiplier)
    {
        if (enemyManager == null)
            return;

        foreach (Enemy enemy in enemyManager.enemyList)
        {
            foreach (EnemyState state in enemy.enemyStateList)
            {
                state.varValue = state.baseValue * multiplier;
            }
        }
    }

    public void GenerateWaveEnemies()
    {
        int currentwave = GetCurrentWave();
        currentEnemyCount = baseEnemyCount +
                         (currentwave - 1) * increasePerWave;

        currentEnemyCount = Mathf.RoundToInt(currentEnemyCount * currentDifficulty);

        bool isBossWave = currentwave % 5 == 0;

        int normalCount = 0;
        int eliteCount = 0;
        int bossCount = 0;

        if (isBossWave)
        {
            normalCount = Mathf.RoundToInt(currentEnemyCount * Random.Range(0.5f, 0.75f));
            eliteCount =  Mathf.RoundToInt(currentEnemyCount * Random.Range(0.2f, 0.4f));
            bossCount = currentEnemyCount - normalCount - eliteCount;
        }
        else
        {
            normalCount = Mathf.RoundToInt(currentEnemyCount * Random.Range(0.5f, 0.75f));
            eliteCount = currentEnemyCount - normalCount;
            bossCount = 0;
        }

        currentEnemyCount = normalCount + eliteCount + bossCount;

        SpawnByType(EnemyType.normal, normalCount);
        SpawnByType(EnemyType.elite, eliteCount);
        SpawnByType(EnemyType.boss, bossCount);
    }

    public void SpawnByType(EnemyType type, int count)
    {
        StartCoroutine(SpawnRoutine(type, count));
    }

    IEnumerator SpawnRoutine(EnemyType type, int count)
    {
        if (count <= 0)
            yield break;

        List<Enemy> typeEnemies =
            enemyManager.enemyList.FindAll(e => e.type == type);

        if (typeEnemies.Count == 0)
            yield break;

        for (int i = 0; i < count; i++)
        {
            Enemy randomEnemy =
                typeEnemies[Random.Range(0, typeEnemies.Count)];

            Vector3 spawnPos;
            int attempts = 0;

            do
            {
                spawnPos = GetSpawnPoint();

                attempts++;

            } while (Physics.CheckSphere(spawnPos, 0.5f) && attempts < 10);

            GameObject enemyObj = Instantiate(randomEnemy.prefab,spawnPos,Quaternion.identity);
            Collider col = enemyObj.GetComponent<Collider>();
            if (col != null)
            {
                enemyObj.transform.position = new Vector3(spawnPos.x, spawnPos.y , spawnPos.z);
            }
            spawnedEnemies.Add(enemyObj);

            yield return new WaitForSeconds(GetSpawnInterval(type));
        }
    }

    float GetSpawnInterval(EnemyType type)
    {
        float baseInterval = 1f;

        switch (type)
        {
            case EnemyType.normal:
                baseInterval = 0.5f;
                break;
            case EnemyType.elite:
                baseInterval = 1.2f;
                break;
            case EnemyType.boss:
                baseInterval = 3f;
                break;
        }

        return baseInterval / currentDifficulty;
    }

    Vector3 GetSpawnPoint()
    {
        int index = Random.Range(0, spawnPoints.Count);
        Vector3 basePos = spawnPoints[index].position;

        float spacing = 2.5f;
        int cols = 8;  // wider formation

        int row = spawnIndex / cols;
        int col = spawnIndex % cols;

        // Center horizontally
        float offsetX = (col - cols / 2f) * spacing;
        float offsetZ = row * spacing;

        // Alternate rows offset (staggered like real army formation)
        if (row % 2 == 1)
            offsetX += spacing * 0.5f;

        // Small jitter so it looks natural not robotic
        offsetX += Random.Range(-0.3f, 0.3f);
        offsetZ += Random.Range(-0.3f, 0.3f);

        spawnIndex++;

        return new Vector3(
            basePos.x + offsetX,
            basePos.y,
            basePos.z + offsetZ
        );
    }


    void ClearAllEnemies()
    {
        foreach (GameObject enemy in spawnedEnemies)
        {
            if (enemy != null)
                Destroy(enemy);
        }

        spawnedEnemies.Clear();
    }

    int GetCurrentWave()
    {
        return (int)playerStateManager.FindPlayerState("Wave").varValue;
    }

    IEnumerator EnablePhysicsAfterDelay(Rigidbody rb, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (rb != null)
            rb.isKinematic = false;
    }
}