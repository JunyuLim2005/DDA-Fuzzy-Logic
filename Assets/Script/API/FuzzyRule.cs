using System.Collections.Generic;

public enum FuzzyLevel
{
    Low,
    Medium,
    High
}

public enum FuzzyOperator
{
    AND,
    OR
}

[System.Serializable]
public class FuzzyCondition
{
    public int inputIndex;      // 选哪个变量
    public FuzzyLevel level;      // Low / Medium / High
}

[System.Serializable]
public class FuzzyRule
{
    public string ruleName;
    public List<FuzzyCondition> conditions = new List<FuzzyCondition>();

    public FuzzyOperator operatorType;   // AND / OR

    public FuzzyLevel output;            // 输出难度等级
}