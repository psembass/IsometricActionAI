using Game.Combat.Moves;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Draws a <see cref="MovePoint"/> on one line: phase popup, 0–1 slider and the frame it resolves to under the
    /// phase lengths of the move it belongs to (found by walking up the property path).
    /// </summary>
    [CustomPropertyDrawer(typeof(MovePoint))]
    public sealed class MovePointDrawer : PropertyDrawer
    {
        private const float PhaseWidth = 78f;
        private const float FrameWidth = 44f;
        private const float Gap = 4f;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            SerializedProperty phase = property.FindPropertyRelative("phase");
            SerializedProperty at = property.FindPropertyRelative("at");

            EditorGUI.BeginProperty(position, label, property);
            Rect rest = EditorGUI.PrefixLabel(position, label);
            int indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            var phaseRect = new Rect(rest.x, rest.y, PhaseWidth, rest.height);
            var frameRect = new Rect(rest.xMax - FrameWidth, rest.y, FrameWidth, rest.height);
            var sliderRect = new Rect(phaseRect.xMax + Gap, rest.y, frameRect.x - phaseRect.xMax - 2f * Gap, rest.height);

            EditorGUI.PropertyField(phaseRect, phase, GUIContent.none);
            at.floatValue = EditorGUI.Slider(sliderRect, at.floatValue, 0f, 1f);

            SerializedProperty move = MoveDataLookup.Find(property);
            if (move != null)
            {
                int frame = new MovePoint((MovePointPhase)phase.enumValueIndex, at.floatValue).Resolve(MoveDataLookup.Lengths(move));
                EditorGUI.LabelField(frameRect, $"f {frame}", EditorStyles.miniLabel);
            }

            EditorGUI.indentLevel = indent;
            EditorGUI.EndProperty();
        }
    }

    /// <summary>
    /// Draws a <see cref="MoveWindow"/> as its type with the frames it resolves to, then its start and end points.
    /// </summary>
    [CustomPropertyDrawer(typeof(MoveWindow))]
    public sealed class MoveWindowDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return 3f * EditorGUIUtility.singleLineHeight + 2f * EditorGUIUtility.standardVerticalSpacing;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            float line = EditorGUIUtility.singleLineHeight;
            float step = line + EditorGUIUtility.standardVerticalSpacing;
            SerializedProperty type = property.FindPropertyRelative("type");
            SerializedProperty start = property.FindPropertyRelative("start");
            SerializedProperty end = property.FindPropertyRelative("end");

            EditorGUI.BeginProperty(position, label, property);
            var row = new Rect(position.x, position.y, position.width, line);
            string frames = "";
            SerializedProperty move = MoveDataLookup.Find(property);
            if (move != null)
            {
                MoveData lengths = MoveDataLookup.Lengths(move);
                int a = ReadPoint(start).Resolve(lengths);
                int b = ReadPoint(end).Resolve(lengths);
                frames = $"  (frames {a}–{b})";
            }

            EditorGUI.PropertyField(row, type, new GUIContent(label.text + frames));
            EditorGUI.indentLevel++;
            row.y += step;
            EditorGUI.PropertyField(row, start, new GUIContent("Start"));
            row.y += step;
            EditorGUI.PropertyField(row, end, new GUIContent("End"));
            EditorGUI.indentLevel--;
            EditorGUI.EndProperty();
        }

        private static MovePoint ReadPoint(SerializedProperty point) => new MovePoint(
            (MovePointPhase)point.FindPropertyRelative("phase").enumValueIndex,
            point.FindPropertyRelative("at").floatValue);
    }

    /// <summary>Finds the <see cref="MoveData"/> a property sits in or next to, by walking up its property path.</summary>
    internal static class MoveDataLookup
    {
        public static SerializedProperty Find(SerializedProperty property)
        {
            string path = property.propertyPath;
            while (true)
            {
                int cut = path.LastIndexOf('.');
                if (cut < 0)
                {
                    return null;
                }

                path = path.Substring(0, cut);
                if (path.EndsWith(".Array"))
                {
                    continue;
                }

                SerializedProperty parent = property.serializedObject.FindProperty(path);
                if (parent == null)
                {
                    continue;
                }

                if (parent.FindPropertyRelative("startupFrames") != null)
                {
                    return parent;
                }

                SerializedProperty move = parent.FindPropertyRelative("move");
                if (move != null && move.FindPropertyRelative("startupFrames") != null)
                {
                    return move;
                }
            }
        }

        public static MoveData Lengths(SerializedProperty move) => new MoveData
        {
            startupFrames = move.FindPropertyRelative("startupFrames").intValue,
            activeFrames = move.FindPropertyRelative("activeFrames").intValue,
            recoveryFrames = move.FindPropertyRelative("recoveryFrames").intValue,
        };
    }
}
