using UnityEngine;

[System.Serializable]
public class MembershipFunction
{
    public FuzzyType fuzzyType;

    [Header("Parameters")]
    public float a = 0;
    public float b = 0;
    public float c = 0;
    public float d = 0; // 只有 trapezoidal 会用到

    public float Evaluate(float x)
    {
        switch (fuzzyType)
        {
            case FuzzyType.triangular:
                return FuzzyCalculation.Triangular(x, a, b, c);

            case FuzzyType.trapezoidal:
                return FuzzyCalculation.Trapezoidal(x, a, b, c, d);

            default:
                return 0f;
        }
    }
}