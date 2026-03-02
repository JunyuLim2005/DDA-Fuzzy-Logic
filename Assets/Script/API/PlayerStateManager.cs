using UnityEngine;
using System.Collections.Generic;

public class PlayerStateManager : MonoBehaviour
{
    public List<PlayerState> playerStateList = new List<PlayerState>();

    void Start()
    {
        // Binary search ONLY works on sorted lists!
        playerStateList.Sort((a, b) => a.varName.CompareTo(b.varName));
    }
    public PlayerState FindPlayerState(string name)
    {
        int low = 0;
        int high = playerStateList.Count - 1;

        while (low <= high)
        {
            int mid = low + (high - low) / 2;
            int comparison = string.Compare(playerStateList[mid].varName, name);

            if (comparison == 0)
            {
                Debug.Log("Found: " + playerStateList[mid].varValue);
                return playerStateList[mid];
            }

            if (comparison < 0)
                low = mid + 1;
            else
                high = mid - 1;
        }
        Debug.Log("State not found.");
        return null;
    }

    public void ChangePlayerState(string name,float value)
    {
        PlayerState state = FindPlayerState(name);
        if (state == null) return;
        state.varValue = value;
    }
}
