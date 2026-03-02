using UnityEngine;
using System.Collections.Generic;

public class WaveManager : MonoBehaviour
{
    [Header("References")]
    public PlayerStateManager playerStateManager;
    public EnemyManager enemyManager;

    [Header("Fuzzy Inputs")]
    public List<FuzzyInput> fuzzyInputs = new List<FuzzyInput>();

    [Header("Difficulty Output Values")]
    public float easyMultiplier = 0.8f;
    public float normalMultiplier = 1.0f;
    public float hardMultiplier = 1.3f;

    [Header("Debug")]
    public float currentDifficulty;

    public void StartWave()
    {
        currentDifficulty = CalculateDifficulty();
        ApplyDifficultyToEnemies(currentDifficulty);

        Debug.Log("Wave Difficulty Multiplier: " + currentDifficulty);
    }

    float CalculateDifficulty()
    {
        float totalEasy = 0f;
        float totalNormal = 0f;
        float totalHard = 0f;

        foreach (var input in fuzzyInputs)
        {
            PlayerState state = playerStateManager.FindPlayerState(input.playerStateName);
            if (state == null) continue;

            float value = state.varValue;

            float lowVal = input.low.Evaluate(value);
            float mediumVal = input.medium.Evaluate(value);
            float highVal = input.high.Evaluate(value);

            totalEasy += lowVal;
            totalNormal += mediumVal;
            totalHard += highVal;
        }

        int count = fuzzyInputs.Count;
        if (count > 0)
        {
            totalEasy /= count;
            totalNormal /= count;
            totalHard /= count;
        }

        List<float> outputs = new List<float>()
        {
            easyMultiplier,
            normalMultiplier,
            hardMultiplier
        };

        List<float> memberships = new List<float>()
        {
            totalEasy,
            totalNormal,
            totalHard
        };

        return FuzzyCalculation.DefuzzifyCentroid(outputs, memberships);
    }

    void ApplyDifficultyToEnemies(float multiplier)
    {
        foreach (Enemy enemy in enemyManager.enemyList)
        {
            foreach (EnemyState state in enemy.enemyStateList)
            {
                state.varValue = state.baseValue * multiplier;
            }
        }
    }
}