using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using static UnityEngine.Rendering.DebugUI.Table;

public class UIManager : MonoBehaviour
{
    [Header("References")]
    public PlayerStateManager playerStateManager;
    public EnemyManager enemyManager;
    public WaveManager waveManager;

    [Header("Player UI")]
    public Transform playerStatsContainer;
    public GameObject statRowPrefab;

    [Header("Enemy UI")]
    public Transform enemyListContainer;
    public GameObject enemyRowPrefab;

    [Header("Wave UI")]
    public TextMeshProUGUI waveText;
    public TextMeshProUGUI difficultyText;
    public TextMeshProUGUI enemyCountText;
    private string difficutyFormat;
    

    private List<GameObject> playerRows = new List<GameObject>();
    private List<GameObject> enemyRows = new List<GameObject>();

    void Start()
    {
        if (waveText == null || difficultyText == null || enemyCountText == null)
            Debug.LogError("UIManager: Wave UI references not assigned!");

        BuildPlayerRows();
        BuildEnemyRows();
        UpdateWaveInfo();
    }

    void Update()
    {
        UpdatePlayerStatValues();
        UpdateEnemyStatValues();
        UpdateWaveInfo();
    }

void BuildPlayerRows()
    {
        foreach (var row in playerRows)
            if (row != null) Destroy(row);
        playerRows.Clear();

        if (playerStateManager == null) return;

        foreach (var state in playerStateManager.playerStateList)
        {
            GameObject row = Instantiate(statRowPrefab, playerStatsContainer);
            row.name = "PlayerRow_" + state.varName;

            TextMeshProUGUI[] texts = row.GetComponentsInChildren<TextMeshProUGUI>();
            if (texts.Length >= 2)
            {
                texts[0].text = state.varName;
                texts[1].text = state.varValue.ToString("F1");
            }
            playerRows.Add(row);
        }

        // Force layout rebuild
        LayoutRebuilder.ForceRebuildLayoutImmediate(playerStatsContainer.GetComponent<RectTransform>());
    }

    void UpdatePlayerStatValues()
    {
        if (playerStateManager == null) return;

        for (int i = 0; i < playerStateManager.playerStateList.Count; i++)
        {
            if (i >= playerRows.Count) break;
            if (playerRows[i] == null) continue;

            var state = playerStateManager.playerStateList[i];
            TextMeshProUGUI[] texts = playerRows[i].GetComponentsInChildren<TextMeshProUGUI>();

            if (texts.Length >= 2)
            {
                texts[0].text = state.varName;
                texts[1].text = state.varValue.ToString("F1");
            }
        }
    }


    void BuildEnemyRows()
    {
        foreach (var row in enemyRows)
            if (row != null) Destroy(row);
        enemyRows.Clear();

        if (enemyManager == null) return;

        foreach (var enemy in enemyManager.enemyList)
        {
            GameObject row = Instantiate(enemyRowPrefab, enemyListContainer);
            row.name = "EnemyRow_" + enemy.name;

            TextMeshProUGUI[] texts = row.GetComponentsInChildren<TextMeshProUGUI>();
            if (texts.Length >= 2)
            {
                texts[0].text = enemy.name + "  [" + enemy.type.ToString() + "]";
                EnemyState hpState = enemy.enemyStateList.Find(s => s.varName == "HP");
                EnemyState speedState = enemy.enemyStateList.Find(s => s.varName == "RunSpeed");
                EnemyState dmgState = enemy.enemyStateList.Find(s => s.varName == "DamageGiven");
                texts[1].text = hpState != null
                    ? "HP: " + hpState.varValue.ToString("F1") + " / " + hpState.baseValue.ToString("F1")
                    : "HP: -";
                texts[1].text += speedState != null
                    ? " SPD: " + speedState.varValue.ToString("F1") + " / " + speedState.baseValue.ToString("F1")
                    : "SPD: -";
                texts[1].text += dmgState != null
                    ? " DMG: " + dmgState.varValue.ToString("F1") + " / " + dmgState.baseValue.ToString("F1")
                    : "DMG: -";
            }
            enemyRows.Add(row);
        }

        // Force layout rebuild
        LayoutRebuilder.ForceRebuildLayoutImmediate(enemyListContainer.GetComponent<RectTransform>());
    }

    void UpdateEnemyStatValues()
    {
        if (enemyManager == null) return;

        for (int i = 0; i < enemyManager.enemyList.Count; i++)
        {
            if (i >= enemyRows.Count) break;
            if (enemyRows[i] == null) continue;

            var enemy = enemyManager.enemyList[i];
            TextMeshProUGUI[] texts = enemyRows[i].GetComponentsInChildren<TextMeshProUGUI>();

            if (texts.Length >= 2)
            {
                EnemyState hpState = enemy.enemyStateList.Find(s => s.varName == "HP");
                EnemyState speedState = enemy.enemyStateList.Find(s => s.varName == "RunSpeed");
                EnemyState dmgState = enemy.enemyStateList.Find(s => s.varName == "DamageGiven");
                texts[1].text = hpState != null
                    ? "HP: " + hpState.varValue.ToString("F1") + " / " + hpState.baseValue.ToString("F1")
                    : "HP: -";
                texts[1].text += speedState != null
                    ? " SPD: " + speedState.varValue.ToString("F1") + " / " + speedState.baseValue.ToString("F1")
                    : "SPD: -";
                texts[1].text += dmgState != null
                    ? " DMG: " + dmgState.varValue.ToString("F1") + " / " + dmgState.baseValue.ToString("F1")
                    : "DMG: -";
            }
        }
    }

    void UpdateWaveInfo()
    {
        if (playerStateManager == null || waveManager == null) return;

        var waveState = playerStateManager.FindPlayerState("Wave");

        if (waveText != null)
            waveText.text = "Wave: " + (waveState != null ? waveState.varValue.ToString("F0") : "?");

        
        switch (waveManager.currentDifficulty)
        {
            case float d when d < 0.8f:
                difficutyFormat = "Easy";
                break;
            case float d when d < 1.4f:
                difficutyFormat = "Medium";
                break;
            case float d when d < 2f:
                difficutyFormat = "Hard";
                break;
            default:
                difficutyFormat = "Insane";
                break;
        }
        if (difficultyText != null)
            difficultyText.text = "Difficulty: " + waveManager.currentDifficulty.ToString("F2") + " (" + difficutyFormat + ")";


        if (enemyCountText != null)
            enemyCountText.text = "Enemies: " + waveManager.currentEnemySpawn
                                + " / " + waveManager.currentEnemyCount + " = ( " + waveManager.baseEnemyCount + " + ( " + waveManager.GetCurrentWave() + " - 1 ) * " + waveManager.increasePerWave +" ) * " + waveManager.currentDifficulty ;
          
    }

    public void OnWaveStart()
    {
        BuildEnemyRows();   // rebuild because stats may have changed
        BuildPlayerRows();  // rebuild in case player state list changed
        UpdateWaveInfo();
    }

}