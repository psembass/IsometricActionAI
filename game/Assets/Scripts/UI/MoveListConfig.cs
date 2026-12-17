using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.UI
{
    /// <summary>The moves shown in the HUD moves list, in display order, and the mouse icons that draw them.</summary>
    [CreateAssetMenu(fileName = "MoveListConfig", menuName = "Game/UI/Move List Config")]
    public sealed class MoveListConfig : ScriptableObject
    {
        /// <summary>One row of the list.</summary>
        [Serializable]
        public struct Entry
        {
            [Tooltip("Button sequence: L, M or R per press, e.g. \"LLR\".")]
            public string inputs;

            [Tooltip("Move name shown after the icons.")]
            public string name;

            public Entry(string inputs, string name)
            {
                this.inputs = inputs;
                this.name = name;
            }
        }

        [Tooltip("Icon for L (left mouse button).")]
        [SerializeField] private Sprite leftIcon;

        [Tooltip("Icon for M (middle mouse button).")]
        [SerializeField] private Sprite middleIcon;

        [Tooltip("Icon for R (right mouse button).")]
        [SerializeField] private Sprite rightIcon;

        [Tooltip("Rows of the list, top to bottom.")]
        [SerializeField] private List<Entry> entries = new()
        {
            new Entry("LLLL", "Swordplay"),
            new Entry("LLLR", "Vortex"),
            new Entry("LLR", "Severance"),
            new Entry("LR", "Backslash"),
            new Entry("R", "Rising Strike"),
            new Entry("M", "Block/Parry"),
        };

        public IReadOnlyList<Entry> Entries => entries;

        public bool HasAllIcons => leftIcon != null && middleIcon != null && rightIcon != null;

        public Sprite IconFor(MoveButton button) => button switch
        {
            MoveButton.Left => leftIcon,
            MoveButton.Middle => middleIcon,
            _ => rightIcon,
        };
    }
}
