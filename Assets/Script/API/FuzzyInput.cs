using UnityEngine;

[System.Serializable]
public class FuzzyInput
{
    [Header("Select Player Variable")]
    public string playerStateName;

    public MembershipFunction low = new MembershipFunction();
    public MembershipFunction medium = new MembershipFunction();
    public MembershipFunction high = new MembershipFunction();
}