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
    public int currentEnemySpawn = 0;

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

    [Header("UI")]
    public UIManager uiManager;

    private void Awake()
    {
        
    }
    public void StartWave()
    {
        spawnIndex = 0;
        currentEnemySpawn = 0;
        currentDifficulty = CalculateDifficulty();
        ApplyDifficultyToEnemies(currentDifficulty);

        if (uiManager != null)
            uiManager.OnWaveStart(); // rebuilds rows with new stat values

        Debug.Log("Wave Difficulty Multiplier: " + currentDifficulty);
    }

    void Start()
    {
        Debug.Log("Wave Start Called");
        StartWave();
        GenerateWaveEnemies();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            StopAllCoroutines(); 
            ClearAllEnemies();

            var waveState = playerStateManager.FindPlayerState("Wave");
            if (waveState != null)
                waveState.varValue++;

            StartWave();
            GenerateWaveEnemies();
        }

        if (Input.GetKeyDown(KeyCode.Equals))
        {
            ModifyPlayerState("Coin", 50f);
        }

        if (Input.GetKeyDown(KeyCode.Minus))
        {
            ModifyPlayerState("Coin", -50f);
        }

        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            ModifyPlayerState("HP", 10f);
        }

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
        if (rule.groups.Count == 0) return 0f;

        float ruleResult = 0f; // Groups are OR-ed, so start at 0

        foreach (var group in rule.groups)
        {
            if (group.conditions.Count == 0) continue;

            // AND all conditions inside this group
            float groupResult = EvaluateCondition(group.conditions[0]);

            for (int i = 1; i < group.conditions.Count; i++)
            {
                groupResult = Mathf.Min(groupResult, EvaluateCondition(group.conditions[i]));
            }

            // OR the group result into the rule result
            ruleResult = Mathf.Max(ruleResult, groupResult);
        }

        return ruleResult;
    }

    float CalculateDifficulty()
    {
        // Debug ?print all input values
        foreach (var input in fuzzyInputs)
        {
            var state = playerStateManager.FindPlayerState(input.playerStateName);
            Debug.Log($"FuzzyInput '{input.playerStateName}' = {(state != null ? state.varValue : -999)}");
        }

        List<float> outputs = new List<float>();
        List<float> strengths = new List<float>();

        foreach (var rule in rules)
        {
            float strength = EvaluateRule(rule);
            Debug.Log($"Rule '{rule.ruleName}' strength = {strength}  output = {rule.output}");

            if (strength <= 0f) continue;

            float outputValue = 0f;
            switch (rule.output)
            {
                case FuzzyLevel.Low: outputValue = easyMultiplier; break;
                case FuzzyLevel.Medium: outputValue = normalMultiplier; break;
                case FuzzyLevel.High: outputValue = hardMultiplier; break;
            }

            outputs.Add(outputValue);
            strengths.Add(strength);
        }

        if (outputs.Count == 0)
        {
            Debug.LogWarning("No rules fired! Returning normalMultiplier.");
            return normalMultiplier;
        }

        return FuzzyCalculation.DefuzzifyCentroid(outputs, strengths);
    }
    void ApplyDifficultyToEnemies(float multiplier)
    {
        if (enemyManager == null) return;

        foreach (Enemy enemy in enemyManager.enemyList)
        {
            EnemyState hp = enemy.FindEnemyState("HP");
            EnemyState speed = enemy.FindEnemyState("RunSpeed");
            EnemyState dmg = enemy.FindEnemyState("DamageGiven");

            if (hp != null) hp.varValue = hp.baseValue * multiplier;
            if (speed != null) speed.varValue = speed.baseValue * multiplier;
            if (dmg != null) dmg.varValue = dmg.baseValue * multiplier;
        }
    }

    public void GenerateWaveEnemies()
    {
        int currentwave = GetCurrentWave();
        int total = baseEnemyCount + (currentwave - 1) * increasePerWave;
        total = Mathf.RoundToInt(total * currentDifficulty);

        bool isBossWave = currentwave % 5 == 0;

        int normalCount = 0;
        int eliteCount = 0;
        int bossCount = 0;

        if (isBossWave)
        {
            normalCount = Mathf.RoundToInt(total * Random.Range(0.5f, 0.75f));
            eliteCount = Mathf.RoundToInt(total * Random.Range(0.2f, 0.4f));
            bossCount = total - normalCount - eliteCount;
        }
        else
        {
            normalCount = Mathf.RoundToInt(total * Random.Range(0.5f, 0.75f));
            eliteCount = total - normalCount;
            bossCount = 0;
        }

        // Redistribute missing types
        bool hasNormal = enemyManager.enemyList.Exists(e => e.type == EnemyType.NORMAL);
        bool hasElite = enemyManager.enemyList.Exists(e => e.type == EnemyType.ELITE);
        bool hasBoss = enemyManager.enemyList.Exists(e => e.type == EnemyType.BOSS);

        int leftover = 0;
        if (!hasNormal) { leftover += normalCount; normalCount = 0; }
        if (!hasElite) { leftover += eliteCount; eliteCount = 0; }
        if (!hasBoss) { leftover += bossCount; bossCount = 0; }

        if (leftover > 0)
        {
            if (hasNormal) normalCount += leftover;
            else if (hasElite) eliteCount += leftover;
            else if (hasBoss) bossCount += leftover;
            else Debug.LogWarning("No enemy types to redistribute " + leftover + " enemies!");
        }

        currentEnemyCount = normalCount + eliteCount + bossCount;
        currentEnemySpawn = 0;

        SpawnByType(EnemyType.NORMAL, normalCount);
        SpawnByType(EnemyType.ELITE, eliteCount);
        SpawnByType(EnemyType.BOSS, bossCount);
    }

    public void SpawnByType(EnemyType type, int count)
    {
        StartCoroutine(SpawnRoutine(type, count));
    }

    IEnumerator SpawnRoutine(EnemyType type, int count)
    {
        if (count <= 0) yield break;

        List<Enemy> typeEnemies = enemyManager.enemyList.FindAll(e => e.type == type);
        if (typeEnemies.Count == 0) yield break;

        for (int i = 0; i < count; i++)
        {
            Enemy randomEnemy = typeEnemies[Random.Range(0, typeEnemies.Count)];

            Vector3 spawnPos;
            int attempts = 0;
            do
            {
                spawnPos = GetSpawnPoint();
                attempts++;
            } while (Physics.CheckSphere(spawnPos, 0.5f) && attempts < 10);

            GameObject enemyObj = Instantiate(randomEnemy.prefab, spawnPos, Quaternion.identity);

            randomEnemy.InitializePrefab(enemyObj);

            spawnedEnemies.Add(enemyObj);
            currentEnemySpawn++;

            yield return new WaitForSeconds(GetSpawnInterval(type));
        }
    }
    float GetSpawnInterval(EnemyType type)
    {
        float baseInterval = 1f;

        switch (type)
        {
            case EnemyType.NORMAL:
                baseInterval = 0.5f;
                break;
            case EnemyType.ELITE:
                baseInterval = 1.2f;
                break;
            case EnemyType.BOSS:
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
    public void OnEnemyDied(GameObject enemy)
    {
        PlayerState coin = playerStateManager.FindPlayerState("Coin");
        if (coin != null)
        {
            coin.varValue += enemy.GetComponentInChildren<EnemyHealth>().coin;
        }
        spawnedEnemies.Remove(enemy);
    }
}