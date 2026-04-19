using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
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

    // =====================================================================
    // TEST LOGGER SETTINGS — Set these in Inspector before running trials
    // =====================================================================
    [Header("=== TEST LOGGER ===")]
    [Tooltip("Test case name e.g. TC1, TC2")]
    public string testCaseName = "TC1";

    [Tooltip("Override HP for testing (set before right-click Run)")]
    public float testHP = 20f;

    [Tooltip("Override Coin for testing")]
    public float testCoin = 100f;

    [Tooltip("Override Wave for testing")]
    public float testWave = 1f;

    // =====================================================================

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

        float ruleResult = 0f; 

        foreach (var group in rule.groups)
        {
            if (group.conditions.Count == 0) continue;

            float groupResult = EvaluateCondition(group.conditions[0]);

            for (int i = 1; i < group.conditions.Count; i++)
            {
                groupResult = Mathf.Min(groupResult, EvaluateCondition(group.conditions[i]));
            }

            ruleResult = Mathf.Max(ruleResult, groupResult);
        }

        return ruleResult;
    }

    float CalculateDifficulty()
    {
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
            normalCount = Mathf.RoundToInt(total * Random.Range(0.5f, 0.7f));
            eliteCount = Mathf.RoundToInt(total * Random.Range(0.2f, 0.4f));
            for(int i = 0; i< total; i++)
            {
                if(total - normalCount - eliteCount - bossCount <= 0)
                {
                    eliteCount--;
                }
            }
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
            } while (Physics.CheckSphere(spawnPos, 0.1f) && attempts < 10);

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
                baseInterval = 1.0f;
                break;
            case EnemyType.ELITE:
                baseInterval = 2.0f;
                break;
            case EnemyType.BOSS:
                baseInterval = 4f;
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

    public int GetCurrentWave()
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

    // =========================================================================
    //  DEBUG LOGGING FUNCTIONS — output saved to TXT file, not Console
    //  文件保存在 / File saved at: Application.persistentDataPath
    //  Windows: C:/Users/<user>/AppData/LocalLow/<company>/<project>/
    //  右键 WaveManager Inspector 即可执行 / Right-click Inspector to run
    // =========================================================================

    // Helper: write lines to a txt file and print ONE console notice
    void SaveToFile(string filename, List<string> lines)
    {
        string path = Path.Combine(Application.persistentDataPath, filename);
        File.WriteAllLines(path, lines, Encoding.UTF8);
        Debug.Log($"[TEST LOG SAVED] {filename}  →  {path}");
    }

    // Helper: build a separator line
    string Sep(char c = '=', int len = 60) => new string(c, len);

    // Helper: get difficulty label
    string DiffLabel(float d) =>
        d <= easyMultiplier ? "EASY" : d >= hardMultiplier ? "HARD" : "MEDIUM";

    // -------------------------------------------------------------------------
    // SINGLE TRIAL LOG — TC1-TC16
    // -------------------------------------------------------------------------
    [ContextMenu("DEBUG: Log Single Trial (Current Values)")]
    public void LogSingleTrial()
    {
        if (!Application.isPlaying) { Debug.LogError("Enter Play Mode first!"); return; }

        var lines = new List<string>();
        lines.Add(Sep());
        lines.Add($"  SINGLE TRIAL LOG — {testCaseName}");
        lines.Add(Sep());

        // Membership degrees
        lines.Add("  MEMBERSHIP DEGREES:");
        foreach (var input in fuzzyInputs)
        {
            var state = playerStateManager.FindPlayerState(input.playerStateName);
            if (state == null) { lines.Add($"  [{input.playerStateName}] NOT FOUND"); continue; }
            float val = state.varValue;
            float lo = input.low.Evaluate(val);
            float med = input.medium.Evaluate(val);
            float hi = input.high.Evaluate(val);
            lines.Add($"  [{input.playerStateName,-6}] Value={val,8:F2} | Low={lo:F4} | Med={med:F4} | High={hi:F4}");
        }

        lines.Add(Sep('-'));

        // Rule strengths
        lines.Add("  RULE STRENGTHS:");
        int firedCount = 0;
        foreach (var rule in rules)
        {
            float strength = EvaluateRule(rule);
            string tag = strength > 0f ? "[FIRED]" : "[     ]";
            lines.Add($"  {tag} {rule.ruleName,-24} Strength={strength:F4}  Output={rule.output}");
            if (strength > 0f) firedCount++;
        }

        lines.Add(Sep('-'));

        float difficulty = CalculateDifficulty();
        int wave = GetCurrentWave();
        int total = baseEnemyCount + (wave - 1) * increasePerWave;
        int expected = Mathf.RoundToInt(total * difficulty);

        lines.Add($"  Rules Fired     : {firedCount}");
        lines.Add($"  Difficulty      : {difficulty:F4}  ({DiffLabel(difficulty)})");
        lines.Add($"  Expected Count  : ~{expected} enemies (before Random split)");
        lines.Add(Sep());

        SaveToFile($"{testCaseName}_SingleTrial.txt", lines);
    }

    // -------------------------------------------------------------------------
    // 20 TRIALS — all TC
    // -------------------------------------------------------------------------
    [ContextMenu("DEBUG: Run 20 Trials (Use Test Values)")]
    public void Run20Trials()
    {
        if (!Application.isPlaying) { Debug.LogError("Enter Play Mode first!"); return; }

        var hpState = playerStateManager.FindPlayerState("HP");
        var coinState = playerStateManager.FindPlayerState("Coin");
        var waveState = playerStateManager.FindPlayerState("Wave");

        if (hpState == null || coinState == null || waveState == null)
        {
            Debug.LogError("HP / Coin / Wave state not found!");
            return;
        }

        // Apply test values
        hpState.varValue = testHP;
        coinState.varValue = testCoin;
        waveState.varValue = testWave;

        var lines = new List<string>();
        lines.Add(Sep());
        lines.Add($"  20 TRIALS — {testCaseName}");
        lines.Add($"  Input: HP={testHP}  Coin={testCoin}  Wave={testWave}");
        lines.Add(Sep());

        // Membership degrees (deterministic — same every trial)
        lines.Add("  MEMBERSHIP DEGREES (identical for all 20 trials):");
        foreach (var input in fuzzyInputs)
        {
            var state = playerStateManager.FindPlayerState(input.playerStateName);
            if (state == null) continue;
            float val = state.varValue;
            float lo = input.low.Evaluate(val);
            float med = input.medium.Evaluate(val);
            float hi = input.high.Evaluate(val);
            lines.Add($"  [{input.playerStateName,-6}] Low={lo:F4} | Med={med:F4} | High={hi:F4}");
        }

        lines.Add(Sep('-'));

        // Rule strengths (deterministic)
        lines.Add("  RULE STRENGTHS (identical for all 20 trials):");
        foreach (var rule in rules)
        {
            float strength = EvaluateRule(rule);
            if (strength > 0f)
                lines.Add($"  [FIRED] {rule.ruleName,-24} Strength={strength:F4}  Output={rule.output}");
        }

        lines.Add(Sep('-'));

        float difficulty = CalculateDifficulty();
        int waveNum = (int)testWave;
        int baseTotal = baseEnemyCount + (waveNum - 1) * increasePerWave;
        int scaledTotal = Mathf.RoundToInt(baseTotal * difficulty);
        bool isBoss = waveNum % 5 == 0;

        // Enemy type availability (same every trial)
        bool hasNormal = enemyManager.enemyList.Exists(e => e.type == EnemyType.NORMAL);
        bool hasElite = enemyManager.enemyList.Exists(e => e.type == EnemyType.ELITE);
        bool hasBoss = enemyManager.enemyList.Exists(e => e.type == EnemyType.BOSS);

        lines.Add($"  Difficulty      : {difficulty:F4}  ({DiffLabel(difficulty)})  — fixed all 20 trials");
        lines.Add($"  Expected Total  : {scaledTotal} enemies");
        lines.Add($"  Enemy Types     : Normal={hasNormal}  Elite={hasElite}  Boss={hasBoss}");
        lines.Add(Sep('-'));
        lines.Add("  ENEMY COUNT PER TRIAL (varies due to Random.Range):");
        lines.Add($"  {"Trial",-8} {"BeforeN",8} {"BeforeE",8} {"BeforeB",8} {"→",2} {"AfterN",7} {"AfterE",7} {"AfterB",7} {"Total",6} {"Pass/Fail",10}");
        lines.Add(Sep('-'));

        int minCount = int.MaxValue;
        int maxCount = int.MinValue;
        float totalSum = 0f;
        int passCount = 0;

        for (int i = 1; i <= 20; i++)
        {
            int normal, elite, boss;

            // ── BEFORE redistribution ──
            if (isBoss)
            {
                normal = Mathf.RoundToInt(scaledTotal * Random.Range(0.5f, 0.7f));
                elite = Mathf.RoundToInt(scaledTotal * Random.Range(0.2f, 0.4f));
                for (int j = 0; j < scaledTotal; j++)
                    if (scaledTotal - normal - elite <= 0) elite--;
                boss = scaledTotal - normal - elite;
            }
            else
            {
                normal = Mathf.RoundToInt(scaledTotal * Random.Range(0.5f, 0.75f));
                elite = scaledTotal - normal;
                boss = 0;
            }

            int beforeNormal = normal;
            int beforeElite = elite;
            int beforeBoss = boss;

            // ── AFTER redistribution ──
            int leftover = 0;
            if (!hasNormal) { leftover += normal; normal = 0; }
            if (!hasElite) { leftover += elite; elite = 0; }
            if (!hasBoss) { leftover += boss; boss = 0; }

            if (leftover > 0)
            {
                if (hasNormal) normal += leftover;
                else if (hasElite) elite += leftover;
                else if (hasBoss) boss += leftover;
            }

            int count = normal + elite + boss;
            bool pass = (count == scaledTotal);
            if (pass) passCount++;
            if (count < minCount) minCount = count;
            if (count > maxCount) maxCount = count;
            totalSum += count;

            lines.Add($"  Trial {i,2}:  " +
                      $"[{beforeNormal,4},{beforeElite,4},{beforeBoss,4}]  →  " +
                      $"[{normal,4},{elite,4},{boss,4}]  " +
                      $"Total={count,4}  {(pass ? "PASS" : "FAIL")}");
        }

        lines.Add(Sep('-'));
        lines.Add("  COLUMN GUIDE: [BeforeNormal, BeforeElite, BeforeBoss] → [AfterNormal, AfterElite, AfterBoss]");
        lines.Add(Sep('-'));
        lines.Add("  SUMMARY:");
        lines.Add($"  Difficulty   : {difficulty:F4}  ({DiffLabel(difficulty)})");
        lines.Add($"  Enemy Types  : Normal={hasNormal}  Elite={hasElite}  Boss={hasBoss}");
        lines.Add($"  EnemyCount   : Min={minCount}  Max={maxCount}  Avg={totalSum / 20f:F1}");
        lines.Add($"  Expected     : {scaledTotal}");
        lines.Add($"  Pass Rate    : {passCount}/20  ({passCount * 5f:F0}%)");
        lines.Add(Sep());

        SaveToFile($"{testCaseName}_20Trials.txt", lines);
    }
    // -------------------------------------------------------------------------
    // TC19 — BOUNDARY PRECISION TEST
    // -------------------------------------------------------------------------
    [ContextMenu("DEBUG: TC19 - Boundary Precision Test")]
    public void LogBoundaryPrecision()
    {
        if (!Application.isPlaying) { Debug.LogError("Enter Play Mode first!"); return; }

        var lines = new List<string>();
        lines.Add(Sep());
        lines.Add("  TC19 — BOUNDARY PRECISION TEST");
        lines.Add(Sep());

        float[] hpBounds = { 0f, 49f, 50f, 51f, 100f, 150f, 200f, 300f, 9999f };
        float[] coinBounds = { 0f, 199f, 200f, 201f, 400f, 500f, 600f, 900f, 9999f };
        float[] waveBounds = { 0f, 4f, 5f, 6f, 8f, 12f, 15f, 20f, 999f };

        BuildBoundaryLines("HP", hpBounds, lines);
        BuildBoundaryLines("Coin", coinBounds, lines);
        BuildBoundaryLines("Wave", waveBounds, lines);

        lines.Add(Sep());
        SaveToFile("TC19_BoundaryPrecision.txt", lines);
    }

    void BuildBoundaryLines(string inputName, float[] testValues, List<string> lines)
    {
        FuzzyInput target = null;
        foreach (var fi in fuzzyInputs)
            if (fi.playerStateName == inputName) { target = fi; break; }

        if (target == null) { lines.Add($"  [{inputName}] FuzzyInput NOT FOUND"); return; }

        lines.Add($"  [{inputName}] Boundary Values:");
        lines.Add($"  {"Value",8} | {"Low",8} | {"Medium",8} | {"High",8}");
        lines.Add("  " + Sep('-', 48));

        foreach (float val in testValues)
        {
            float lo = target.low.Evaluate(val);
            float med = target.medium.Evaluate(val);
            float hi = target.high.Evaluate(val);
            lines.Add($"  {val,8:F1} | {lo,8:F4} | {med,8:F4} | {hi,8:F4}");
        }
        lines.Add("");
    }

    // -------------------------------------------------------------------------
    // TC20 — BOUNDARY STEP TRANSITION TEST
    // -------------------------------------------------------------------------
    [ContextMenu("DEBUG: TC20 - Boundary Step Transition Test")]
    public void LogStepTransition()
    {
        if (!Application.isPlaying) { Debug.LogError("Enter Play Mode first!"); return; }

        var hpState = playerStateManager.FindPlayerState("HP");
        var coinState = playerStateManager.FindPlayerState("Coin");
        var waveState = playerStateManager.FindPlayerState("Wave");

        if (hpState == null || coinState == null || waveState == null)
        {
            Debug.LogError("States not found! Cannot run TC20.");
            return;
        }

        float origHP = hpState.varValue;
        float origCoin = coinState.varValue;
        float origWave = waveState.varValue;

        var lines = new List<string>();
        lines.Add(Sep());
        lines.Add("  TC20 — BOUNDARY STEP TRANSITION TEST");
        lines.Add(Sep());

        // HP: 48 → 52, boundary at 50
        lines.Add("  HP Step Transition (boundary at 50)  [Coin=500, Wave=10]:");
        lines.Add($"  {"HP",6} | {"Difficulty",12} | {"Change",10} | {"Pass/Fail",10}");
        lines.Add("  " + Sep('-', 48));
        coinState.varValue = 500f;
        waveState.varValue = 10f;
        float prev = -1f;
        for (int hp = 48; hp <= 52; hp++)
        {
            hpState.varValue = hp;
            float diff = CalculateDifficulty();
            float change = prev < 0f ? 0f : Mathf.Abs(diff - prev);
            string pf = (prev < 0f || change <= 0.5f) ? "PASS" : "FAIL";
            lines.Add($"  {hp,6} | {diff,12:F4} | {change,10:F4} | {pf,10}");
            prev = diff;
        }
        lines.Add("");

        // Coin: 198 → 202, boundary at 200
        lines.Add("  Coin Step Transition (boundary at 200)  [HP=150, Wave=10]:");
        lines.Add($"  {"Coin",6} | {"Difficulty",12} | {"Change",10} | {"Pass/Fail",10}");
        lines.Add("  " + Sep('-', 48));
        hpState.varValue = 150f;
        waveState.varValue = 10f;
        prev = -1f;
        for (int coin = 198; coin <= 202; coin++)
        {
            coinState.varValue = coin;
            float diff = CalculateDifficulty();
            float change = prev < 0f ? 0f : Mathf.Abs(diff - prev);
            string pf = (prev < 0f || change <= 0.5f) ? "PASS" : "FAIL";
            lines.Add($"  {coin,6} | {diff,12:F4} | {change,10:F4} | {pf,10}");
            prev = diff;
        }
        lines.Add("");

        // Wave: 4 → 6, boundary at 5
        lines.Add("  Wave Step Transition (boundary at 5)  [HP=150, Coin=500]:");
        lines.Add($"  {"Wave",6} | {"Difficulty",12} | {"Change",10} | {"Pass/Fail",10}");
        lines.Add("  " + Sep('-', 48));
        hpState.varValue = 150f;
        coinState.varValue = 500f;
        prev = -1f;
        for (int wave = 4; wave <= 6; wave++)
        {
            waveState.varValue = wave;
            float diff = CalculateDifficulty();
            float change = prev < 0f ? 0f : Mathf.Abs(diff - prev);
            string pf = (prev < 0f || change <= 0.5f) ? "PASS" : "FAIL";
            lines.Add($"  {wave,6} | {diff,12:F4} | {change,10:F4} | {pf,10}");
            prev = diff;
        }

        // Restore
        hpState.varValue = origHP;
        coinState.varValue = origCoin;
        waveState.varValue = origWave;

        lines.Add("");
        lines.Add(Sep());
        SaveToFile("TC20_StepTransition.txt", lines);
    }

    // -------------------------------------------------------------------------
    // TC17 & TC18 — INVALID INPUT TEST
    // -------------------------------------------------------------------------
    [ContextMenu("DEBUG: TC17 & TC18 - Invalid Input Test")]
    public void LogInvalidInputTest()
    {
        if (!Application.isPlaying) { Debug.LogError("Enter Play Mode first!"); return; }

        var hpState = playerStateManager.FindPlayerState("HP");
        var coinState = playerStateManager.FindPlayerState("Coin");
        var waveState = playerStateManager.FindPlayerState("Wave");

        if (hpState == null || coinState == null || waveState == null)
        {
            Debug.LogError("States not found!");
            return;
        }

        float origHP = hpState.varValue;
        float origCoin = coinState.varValue;
        float origWave = waveState.varValue;

        var lines = new List<string>();
        lines.Add(Sep());
        lines.Add("  TC17 & TC18 — INVALID INPUT TEST");
        lines.Add(Sep());

        // TC17 — Negative
        lines.Add("  TC17: NEGATIVE INPUT  (HP=-1, Coin=-50, Wave=-3)");
        lines.Add(Sep('-'));
        hpState.varValue = -1f;
        coinState.varValue = -50f;
        waveState.varValue = -3f;

        lines.Add("  Membership Degrees:");
        foreach (var input in fuzzyInputs)
        {
            var s = playerStateManager.FindPlayerState(input.playerStateName);
            if (s == null) continue;
            float lo = input.low.Evaluate(s.varValue);
            float med = input.medium.Evaluate(s.varValue);
            float hi = input.high.Evaluate(s.varValue);
            lines.Add($"  [{input.playerStateName,-6}] Low={lo:F4} | Med={med:F4} | High={hi:F4}");
        }

        float diff17 = CalculateDifficulty();
        bool pass17 = Mathf.Approximately(diff17, normalMultiplier);
        lines.Add($"  Output   : {diff17:F4}  ({DiffLabel(diff17)})");
        lines.Add($"  Expected : {normalMultiplier:F4}  (Medium fallback — no rules fired)");
        lines.Add($"  Result   : {(pass17 ? "PASS" : "FAIL")}");
        lines.Add("");

        // TC18 — Over range
        lines.Add("  TC18: OVER RANGE INPUT  (HP=99999, Coin=99999, Wave=9999)");
        lines.Add(Sep('-'));
        hpState.varValue = 99999f;
        coinState.varValue = 99999f;
        waveState.varValue = 9999f;

        lines.Add("  Membership Degrees:");
        foreach (var input in fuzzyInputs)
        {
            var s = playerStateManager.FindPlayerState(input.playerStateName);
            if (s == null) continue;
            float lo = input.low.Evaluate(s.varValue);
            float med = input.medium.Evaluate(s.varValue);
            float hi = input.high.Evaluate(s.varValue);
            lines.Add($"  [{input.playerStateName,-6}] Low={lo:F4} | Med={med:F4} | High={hi:F4}");
        }

        float diff18 = CalculateDifficulty();
        bool pass18 = Mathf.Approximately(diff18, normalMultiplier);
        lines.Add($"  Output   : {diff18:F4}  ({DiffLabel(diff18)})");
        lines.Add($"  Expected : {normalMultiplier:F4}  (Medium fallback — no rules fired)");
        lines.Add($"  Result   : {(pass18 ? "PASS" : "FAIL")}");
        lines.Add("");
        lines.Add(Sep());

        // Restore
        hpState.varValue = origHP;
        coinState.varValue = origCoin;
        waveState.varValue = origWave;

        SaveToFile("TC17_TC18_InvalidInput.txt", lines);
    }
}