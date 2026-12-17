using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(VietLabelAttribute))]
public class VietLabelDrawer : PropertyDrawer
{
    public override void OnGUI(Rect pos, SerializedProperty prop, GUIContent label)
    {
        var a = (VietLabelAttribute)attribute;
        var content = new GUIContent(a.label, a.tooltip);

        if (a.isRange && prop.propertyType == SerializedPropertyType.Float)
            EditorGUI.Slider(pos, prop, a.min, a.max, content);
        else if (a.isRange && prop.propertyType == SerializedPropertyType.Integer)
            EditorGUI.IntSlider(pos, prop, (int)a.min, (int)a.max, content);
        else
            EditorGUI.PropertyField(pos, prop, content, true);
    }

    public override float GetPropertyHeight(SerializedProperty prop, GUIContent label)
        => EditorGUI.GetPropertyHeight(prop, label, true);
}