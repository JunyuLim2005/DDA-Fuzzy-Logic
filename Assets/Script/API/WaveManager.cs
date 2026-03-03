using UnityEngine;
using System.Collections.Generic;

public class WaveManager : MonoBehaviour
{
    [Header("References")]
    public PlayerStateManager playerStateManager;
    public EnemyManager enemyManager;

    [Header("Fuzzy Inputs")]
    public List<FuzzyInput> fuzzyInputs = new List<FuzzyInput>();

    [Header("Fuzzy Rules")]
    public List<FuzzyRule> rules = new List<FuzzyRule>();

    [Header("Difficulty Output Values")]
    public float easyMultiplier = 0.8f;
    public float normalMultiplier = 1.0f;
    public float hardMultiplier = 1.3f;

    [Header("Debug")]
    public float currentDifficulty;

    // =========================
    // START WAVE
    // =========================
    public void StartWave()
    {
        currentDifficulty = CalculateDifficulty();
        ApplyDifficultyToEnemies(currentDifficulty);

        Debug.Log("Wave Difficulty Multiplier: " + currentDifficulty);
    }

    // =========================
    // CONDITION EVALUATION
    // =========================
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

    // =========================
    // RULE EVALUATION
    // =========================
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

    // =========================
    // DIFFICULTY CALCULATION
    // =========================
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

    // =========================
    // APPLY TO ENEMIES
    // =========================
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
}