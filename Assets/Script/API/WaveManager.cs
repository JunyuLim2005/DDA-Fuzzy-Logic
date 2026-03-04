using System.Collections;
using System.Collections.Generic;
using UnityEngine;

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

    [Header("Spawn Settings")]
    public List<Transform> spawnPoints;
    private List<GameObject> spawnedEnemies = new List<GameObject>();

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

        // ===== 加钱 =====
        if (Input.GetKeyDown(KeyCode.Equals))
        {
            ModifyPlayerState("Coin", 50f);
        }

        // ===== 减钱 =====
        if (Input.GetKeyDown(KeyCode.Minus))
        {
            ModifyPlayerState("Coin", -50f);
        }

        // ===== 加血 =====
        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            ModifyPlayerState("HP", 10f);
        }

        // ===== 扣血 =====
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
        int totalCount = baseEnemyCount +
                         (currentwave - 1) * increasePerWave;

        // 乘上 fuzzy difficulty
        totalCount = Mathf.RoundToInt(totalCount * currentDifficulty);

        bool isBossWave = currentwave % 5 == 0;

        int normalCount = 0;
        int eliteCount = 0;
        int bossCount = 0;

        if (isBossWave)
        {
            normalCount = Mathf.RoundToInt(totalCount * Random.Range(0.5f, 0.75f));
            eliteCount = Mathf.RoundToInt(totalCount * Random.Range(0.2f, 0.4f));
            bossCount = totalCount - normalCount - eliteCount;
        }
        else
        {
            normalCount = Mathf.RoundToInt(totalCount * Random.Range(0.5f, 0.75f));
            eliteCount = totalCount - normalCount;
            bossCount = 0;
        }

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
                Vector2 offset = Random.insideUnitCircle * 2f;
                spawnPos.x += offset.x;
                spawnPos.z += offset.y;

                attempts++;

            } while (Physics.CheckSphere(spawnPos, 0.5f) && attempts < 10);

            GameObject enemyObj = Instantiate(randomEnemy.prefab,spawnPos,Quaternion.identity);

            spawnedEnemies.Add(enemyObj);

            // 如果你有路径系统可以在这里设定
            // enemyObj.GetComponent<EnemyMovement>().SetPath(path);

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
        return spawnPoints[index].position;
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
}