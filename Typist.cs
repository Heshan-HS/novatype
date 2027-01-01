using System;
using System.Text;
using System.Windows.Forms;

namespace NovaType
{
    /// <summary>
    /// Decides what one key press does to the word being typed. It knows nothing about hooks or windows,
    /// so the rules can be tested without touching the keyboard.
    /// </summary>
    public class Typist
    {
        private readonly StringBuilder _buffer = new StringBuilder();
        private string _lastOutput = string.Empty;

        public OutputMode Mode { get; set; }

        public void Reset()
        {
            _buffer.Clear();
            _lastOutput = string.Empty;
        }

        /// <summary>
        /// Returns true when the key is replaced: remove <paramref name="back"/> letters, then type <paramref name="text"/>.
        /// Returns false when Windows should handle the key. <paramref name="mark"/> is the character the key prints, or '\0'.
        /// </summary>
        public bool Press(Keys key, bool shift, bool caps, char mark, out int back, out string text)
        {
            back = 0;
            text = string.Empty;

            if (IsModifier(key)) return false; // Shift or Caps Lock in the middle of a word

            if (key == Keys.Back)
            {
                if (_buffer.Length == 0) return false;
                _buffer.Length -= 1;
                Replace(out back, out text);
                return true;
            }

            // Letters A-Z plus UCSC vowel modifier keys: backslash (\) and apostrophe (')
            bool letter = key >= Keys.A && key <= Keys.Z;
            if (letter || (!shift && (key == Keys.Oem5 || key == Keys.OemQuotes)))
            {
                char ch = key == Keys.Oem5 ? '\\' : key == Keys.OemQuotes ? '\'' : (char)((shift ^ caps ? 'A' : 'a') + (key - Keys.A));
                _buffer.Append(ch);
                Replace(out back, out text);
                return true;
            }

            // Every other key ends the word, including a hyphen, a bracket or an arrow
            Reset();
            string code = Mode == OutputMode.FmAbhaya && mark != '\0' ? SinglishEngine.FmPunctuation(mark) : null;
            if (code == null) return false;
            text = code;
            return true;
        }

        private void Replace(out int back, out string text)
        {
            string now = SinglishEngine.Convert(_buffer.ToString(), Mode);
            int same = 0, max = Math.Min(_lastOutput.Length, now.Length);
            while (same < max && _lastOutput[same] == now[same]) same++;
            back = _lastOutput.Length - same;
            text = now.Substring(same);
            _lastOutput = now;
        }

        private static bool IsModifier(Keys key)
        {
            return (key >= Keys.ShiftKey && key <= Keys.Menu) || (key >= Keys.LShiftKey && key <= Keys.RMenu)
                || key == Keys.Capital || key == Keys.NumLock || key == Keys.Scroll || key == Keys.LWin || key == Keys.RWin;
        }
    }
}
