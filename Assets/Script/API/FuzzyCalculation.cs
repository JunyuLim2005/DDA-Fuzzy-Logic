using System;
using System.Collections.Generic;

public enum FuzzyType {  triangular , trapezoidal}
public static class FuzzyCalculation
{
    public static float Triangular(float x, float a, float b, float c)
    {
        if (x <= a || x >= c)
            return 0f;

        if (x > a && x < b)
            return (x - a) / (b - a);

        if (x >= b && x < c)
            return (c - x) / (c - b);

        return 0f;
    }

    public static float Trapezoidal(float x, float a, float b, float c, float d)
    {
        if (x < a || x > d)     // ← use strict less/greater without equals
            return 0f;

        if (x >= a && x < b)
            return (b == a) ? 1f : (x - a) / (b - a);

        if (x >= b && x <= c)
            return 1f;

        if (x > c && x <= d)
            return (d == c) ? 1f : (d - x) / (d - c);

        return 0f;
    }

    public static float AND(float a, float b)
    {
        return Math.Min(a, b);
    }

    public static float OR(float a, float b)
    {
        return Math.Max(a, b);
    }

    public static float NOT(float a)
    {
        return 1f - a;
    }
    public static float DefuzzifyCentroid(
        List<float> outputValues,
        List<float> membershipDegrees)
    {
        float numerator = 0f;
        float denominator = 0f;

        for (int i = 0; i < outputValues.Count; i++)
        {
            numerator += outputValues[i] * membershipDegrees[i];
            denominator += membershipDegrees[i];
        }

        if (denominator == 0)
            return 0;

        return numerator / denominator;
    }
}