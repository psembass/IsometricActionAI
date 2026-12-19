using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Thin view of <see cref="MoveListConfig"/>: builds the static moves list in the bottom-right of the
    /// HUD once, in <c>Start</c>. Each row is the move's mouse icons (right-aligned in a shared column)
    /// followed by its name, so all names start at the same x. Nothing is updated afterwards.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class MoveListView : MonoBehaviour
    {
        [Tooltip("Moves and icons to show. Required.")]
        [SerializeField] private MoveListConfig config;

        [Tooltip("Height of each mouse icon, in canvas units. Width follows the sprite's aspect ratio.")]
        [SerializeField, Min(1f)] private float iconHeight = 32f;

        [Tooltip("Space between icons of one sequence.")]
        [SerializeField, Min(0f)] private float iconSpacing = 2f;

        [Tooltip("Space between the icon column and the move name.")]
        [SerializeField, Min(0f)] private float nameGap = 12f;

        [Tooltip("Space between rows.")]
        [SerializeField, Min(0f)] private float rowSpacing = 6f;

        [Tooltip("Font of the move names. Falls back to the TextMeshPro default when empty.")]
        [SerializeField] private TMP_FontAsset font;

        [Tooltip("Font size of the move names.")]
        [SerializeField, Min(1f)] private float fontSize = 26f;

        [Tooltip("Colour of the move names.")]
        [SerializeField] private Color textColor = Color.white;

        private void Start()
        {
            if (config == null || !config.HasAllIcons)
            {
                Debug.LogError(
                    $"{nameof(MoveListView)} on '{name}' needs a {nameof(MoveListConfig)} with all three mouse icons; hiding the moves list.",
                    this);
                gameObject.SetActive(false);
                return;
            }

            Build();
        }

        private void Build()
        {
            var rows = new List<(MoveListConfig.Entry entry, List<MoveButton> buttons)>();
            foreach (MoveListConfig.Entry entry in config.Entries)
            {
                var buttons = new List<MoveButton>();
                if (MoveListInput.TryParse(entry.inputs, buttons, out string error))
                {
                    rows.Add((entry, buttons));
                }
                else
                {
                    Debug.LogError($"{nameof(MoveListView)}: move '{entry.name}' is skipped: {error}.", this);
                }
            }

            float columnWidth = 0f;
            foreach (var row in rows)
            {
                columnWidth = Mathf.Max(columnWidth, SequenceWidth(row.buttons));
            }

            var list = gameObject.AddComponent<VerticalLayoutGroup>();
            list.childAlignment = TextAnchor.LowerRight;
            list.spacing = rowSpacing;
            list.childControlWidth = true;
            list.childControlHeight = true;
            list.childForceExpandWidth = true;
            list.childForceExpandHeight = false;

            var fitter = gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            foreach (var row in rows)
            {
                BuildRow(row.entry, row.buttons, columnWidth);
            }
        }

        private void BuildRow(MoveListConfig.Entry entry, List<MoveButton> buttons, float columnWidth)
        {
            RectTransform row = NewChild($"Row {entry.inputs}", transform);
            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.spacing = nameGap;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;

            RectTransform icons = NewChild("Icons", row);
            var iconsLayout = icons.gameObject.AddComponent<HorizontalLayoutGroup>();
            iconsLayout.childAlignment = TextAnchor.MiddleRight;
            iconsLayout.spacing = iconSpacing;
            iconsLayout.childControlWidth = true;
            iconsLayout.childControlHeight = true;
            iconsLayout.childForceExpandWidth = false;
            iconsLayout.childForceExpandHeight = false;
            var column = icons.gameObject.AddComponent<LayoutElement>();
            column.minWidth = columnWidth;
            column.preferredWidth = columnWidth;
            column.preferredHeight = iconHeight;

            foreach (MoveButton button in buttons)
            {
                Sprite sprite = config.IconFor(button);
                RectTransform icon = NewChild(button.ToString(), icons);
                var image = icon.gameObject.AddComponent<Image>();
                image.sprite = sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
                var size = icon.gameObject.AddComponent<LayoutElement>();
                size.preferredWidth = IconWidth(sprite);
                size.preferredHeight = iconHeight;
            }

            RectTransform label = NewChild("Name", row);
            var text = label.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                text.font = font;
            }

            text.fontSize = fontSize;
            text.color = textColor;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.SetText(entry.name);
        }

        private float SequenceWidth(List<MoveButton> buttons)
        {
            float width = 0f;
            foreach (MoveButton button in buttons)
            {
                width += IconWidth(config.IconFor(button));
            }

            return width + iconSpacing * Mathf.Max(0, buttons.Count - 1);
        }

        private float IconWidth(Sprite sprite)
        {
            Rect rect = sprite.rect;
            return rect.height > 0f ? iconHeight * rect.width / rect.height : iconHeight;
        }

        private static RectTransform NewChild(string childName, Transform parent)
        {
            var child = new GameObject(childName, typeof(RectTransform));
            child.layer = parent.gameObject.layer;
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            return rect;
        }
    }
}
