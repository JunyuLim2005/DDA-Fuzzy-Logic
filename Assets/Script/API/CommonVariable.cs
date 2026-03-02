using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "CommonVariable", menuName = "CommonAttribute")]
public class CommonVariable : ScriptableObject
{
    public string varName;
    public string description;
    public float value;
    public FuzzyType fuzzyType;
}
