using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

[CustomPropertyDrawer(typeof(FuzzyInput))]
public class FuzzyInputDrawer : PropertyDrawer
{
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return EditorGUI.GetPropertyHeight(property, true);
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        // Foldout
        property.isExpanded = EditorGUI.Foldout(
            new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight),
            property.isExpanded,
            label,
            true);

        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;

            float y = position.y + EditorGUIUtility.singleLineHeight + 2;

            PlayerStateManager manager = GameObject.FindObjectOfType<PlayerStateManager>();

            SerializedProperty nameProp = property.FindPropertyRelative("playerStateName");

            if (manager != null)
            {
                List<string> names = new List<string>();
                foreach (var state in manager.playerStateList)
                {
                    names.Add(state.varName);
                }

                int index = Mathf.Max(0, names.IndexOf(nameProp.stringValue));

                index = EditorGUI.Popup(
                    new Rect(position.x, y, position.width, EditorGUIUtility.singleLineHeight),
                    "Player State",
                    index,
                    names.ToArray()
                );

                if (names.Count > 0)
                    nameProp.stringValue = names[index];
            }

            y += EditorGUIUtility.singleLineHeight + 4;

            SerializedProperty lowProp = property.FindPropertyRelative("low");
            float lowHeight = EditorGUI.GetPropertyHeight(lowProp, true);
            EditorGUI.PropertyField(
                new Rect(position.x, y, position.width, lowHeight),
                lowProp,
                true);
            y += lowHeight + 4;

            SerializedProperty mediumProp = property.FindPropertyRelative("medium");
            float medHeight = EditorGUI.GetPropertyHeight(mediumProp, true);
            EditorGUI.PropertyField(
                new Rect(position.x, y, position.width, medHeight),
                mediumProp,
                true);
            y += medHeight + 4;

            SerializedProperty highProp = property.FindPropertyRelative("high");
            float highHeight = EditorGUI.GetPropertyHeight(highProp, true);
            EditorGUI.PropertyField(
                new Rect(position.x, y, position.width, highHeight),
                highProp,
                true);

            EditorGUI.indentLevel--;
        }

        EditorGUI.EndProperty();
    }
}