using System.Collections.Generic;

public enum FuzzyLevel { Low, Medium, High }
public enum FuzzyOperator { AND, OR }

[System.Serializable]
public class FuzzyCondition
{
    public int inputIndex;
    public FuzzyLevel level;
}

[System.Serializable]
public class FuzzyConditionGroup
{
    public string groupName;
    public List<FuzzyCondition> conditions = new List<FuzzyCondition>();
    // All conditions inside this group are AND-ed together
}

[System.Serializable]
public class FuzzyRule
{
    public string ruleName;
    // Groups are OR-ed together
    // Inside each group, conditions are AND-ed
    public List<FuzzyConditionGroup> groups = new List<FuzzyConditionGroup>();
    public FuzzyLevel output;
}