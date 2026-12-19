using System.Collections.Generic;

namespace Game.UI
{
    /// <summary>
    /// Turns a moves-list input sequence such as "LLR" into mouse buttons: L is left, M is middle,
    /// R is right, in either case. Plain C# so it is tested without a scene.
    /// </summary>
    public static class MoveListInput
    {
        /// <summary>
        /// Fills <paramref name="result"/> with the buttons of <paramref name="inputs"/>, in order.
        /// Returns false with a readable <paramref name="error"/> when the sequence is empty or holds
        /// any other character; <paramref name="result"/> is then left empty.
        /// </summary>
        public static bool TryParse(string inputs, List<MoveButton> result, out string error)
        {
            result.Clear();

            if (string.IsNullOrEmpty(inputs))
            {
                error = "the input sequence is empty";
                return false;
            }

            for (int i = 0; i < inputs.Length; i++)
            {
                char c = inputs[i];
                switch (char.ToUpperInvariant(c))
                {
                    case 'L':
                        result.Add(MoveButton.Left);
                        break;
                    case 'M':
                        result.Add(MoveButton.Middle);
                        break;
                    case 'R':
                        result.Add(MoveButton.Right);
                        break;
                    default:
                        result.Clear();
                        error = $"'{c}' at position {i + 1} of \"{inputs}\" is not L, M or R";
                        return false;
                }
            }

            error = null;
            return true;
        }
    }
}
