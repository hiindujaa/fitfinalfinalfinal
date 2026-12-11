using UnityEngine;

namespace ChemBench
{
    /// <summary>A board standing at the back of the bench with the current instruction (guidance lives in the world, not on a 2D screen).</summary>
    public class InstructionPanel : MonoBehaviour
    {
        public TextMesh title, body;
        public Transform backing;
        const int WrapChars = 42;

        /// <summary>Simple word wrap, since TextMesh does not wrap.</summary>
        static string Wrap(string text, int maxChars)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var paragraph in text.Split('\n'))
            {
                int line = 0;
                foreach (var word in paragraph.Split(' '))
                {
                    if (line > 0 && line + word.Length + 1 > maxChars) { sb.Append('\n'); line = 0; }
                    else if (line > 0) { sb.Append(' '); line++; }
                    sb.Append(word);
                    line += word.Length;
                }
                sb.Append('\n');
            }
            return sb.ToString().TrimEnd('\n');
        }

        public void Set(string heading, string text)
        {
            title.text = heading ?? "";
            body.text = Wrap(text ?? "", WrapChars);
            int lines = 1 + body.text.Split('\n').Length;
            float h = Mathf.Max(0.08f, 0.03f + lines * 0.0135f);
            backing.localScale = new Vector3(0.4f, h, 1f);
            backing.localPosition = new Vector3(0, 0.08f - h * 0.5f, 0.002f);
        }
    }
}
