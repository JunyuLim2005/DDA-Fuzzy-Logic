using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(FuzzyCondition))]
public class FuzzyConditionDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        var indexProp = property.FindPropertyRelative("inputIndex");
        var levelProp = property.FindPropertyRelative("level");

        float lineHeight = EditorGUIUtility.singleLineHeight;
        float spacing = 4f;

        Rect inputRect = new Rect(position.x, position.y, position.width, lineHeight);
        Rect levelRect = new Rect(position.x, position.y + lineHeight + spacing, position.width, lineHeight);

        WaveManager manager = Object.FindObjectOfType<WaveManager>();

        if (manager != null && manager.fuzzyInputs.Count > 0)
        {
            string[] options = new string[manager.fuzzyInputs.Count];

            for (int i = 0; i < options.Length; i++)
            {
                options[i] = manager.fuzzyInputs[i].playerStateName;
            }

            int currentIndex = Mathf.Clamp(indexProp.intValue, 0, options.Length - 1);

            int newIndex = EditorGUI.Popup(inputRect, "Input", currentIndex, options);

            indexProp.intValue = newIndex;
        }
        else
        {
            EditorGUI.LabelField(inputRect, "No FuzzyInputs found");
        }

        EditorGUI.PropertyField(levelRect, levelProp);

        EditorGUI.EndProperty();
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return (EditorGUIUtility.singleLineHeight + 4f) * 2;
    }
}