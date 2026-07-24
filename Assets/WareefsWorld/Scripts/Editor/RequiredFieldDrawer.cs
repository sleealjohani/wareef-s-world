#nullable enable
using UnityEditor;
using UnityEngine;
using WareefsWorld.Core;

namespace WareefsWorld.Editor
{
    /// <summary>
    /// Inspector drawer for <see cref="RequiredFieldAttribute"/>: paints an unassigned reference red
    /// and shows its hint, so the problem is visible at author time.
    /// </summary>
    /// <remarks>
    /// This is the first line of defence; the scene validator (make validate / CI) is the second. The
    /// drawer only judges reference-type fields — a required <c>int</c> has no "empty" state — and an
    /// empty required reference draws a help box beneath it, so a designer sees the gap in the same
    /// place they would fix it rather than discovering it as a null reference on device.
    /// </remarks>
    [CustomPropertyDrawer(typeof(RequiredFieldAttribute))]
    public sealed class RequiredFieldDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var attr = (RequiredFieldAttribute)attribute;
            bool missing = IsMissing(property);

            if (missing)
            {
                var help = new Rect(position.x, position.y, position.width, HelpHeight);
                EditorGUI.HelpBox(help, attr.Hint ?? $"'{label.text}' must be assigned.", MessageType.Error);
                position.y += HelpHeight + 2f;
            }

            var prev = GUI.color;
            if (missing) GUI.color = new Color(1f, 0.6f, 0.6f);
            EditorGUI.PropertyField(new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight), property, label, true);
            GUI.color = prev;
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float h = EditorGUI.GetPropertyHeight(property, label, true);
            if (IsMissing(property)) h += HelpHeight + 2f;
            return h;
        }

        private const float HelpHeight = 30f;

        private static bool IsMissing(SerializedProperty property)
        {
            return property.propertyType switch
            {
                SerializedPropertyType.ObjectReference => property.objectReferenceValue == null,
                SerializedPropertyType.String => string.IsNullOrEmpty(property.stringValue),
                _ => false,
            };
        }
    }
}
