using System.Collections.Generic;
using Ink.Runtime;
using UnityEngine;

namespace LucidNightmares.Game
{
    /// <summary>
    /// Steps through an Ink story one line at a time. The same story is kept between conversations,
    /// so variables set in one are remembered in the next.
    /// Tags: "# speaker: Name" and "# portrait: id" apply until changed or the conversation ends.
    /// </summary>
    public class DialogueRunner
    {
        private readonly Story _story;

        public bool IsOpen { get; private set; }
        public string Text { get; private set; } = "";
        public string Speaker { get; private set; } = "";
        public string Portrait { get; private set; } = "";
        public readonly List<string> Choices = new List<string>();

        public DialogueRunner(string compiledJson) => _story = new Story(compiledJson);

        /// <returns>False when there is no knot with that name or it has nothing to say.</returns>
        public bool Start(string knot)
        {
            if (string.IsNullOrEmpty(knot) || _story.KnotContainerWithName(knot) == null)
            {
                Debug.LogWarning($"There is no Ink knot called '{knot}'.");
                return false;
            }

            Speaker = Portrait = Text = "";
            Choices.Clear();
            _story.ChoosePathString(knot);
            IsOpen = true;
            Advance();
            return IsOpen;
        }

        /// <summary>Shows the next line, or closes when the conversation is over. Waits while choices are open.</summary>
        public void Advance()
        {
            if (!IsOpen || Choices.Count > 0) return;

            while (_story.canContinue)
            {
                var line = _story.Continue().Trim();
                ReadTags();
                if (line.Length == 0) continue;

                Text = line;
                if (!_story.canContinue) ReadChoices();
                return;
            }

            ReadChoices();
            if (Choices.Count == 0) IsOpen = false;
        }

        public void Choose(int index)
        {
            if (!IsOpen || index < 0 || index >= Choices.Count) return;
            Choices.Clear();
            _story.ChooseChoiceIndex(index);
            Advance();
        }

        private void ReadChoices()
        {
            Choices.Clear();
            foreach (var choice in _story.currentChoices) Choices.Add(choice.text.Trim());
        }

        private void ReadTags()
        {
            foreach (var tag in _story.currentTags)
            {
                var split = tag.IndexOf(':');
                if (split < 0) continue;
                var key = tag.Substring(0, split).Trim();
                var value = tag.Substring(split + 1).Trim();
                if (key == "speaker") Speaker = value;
                else if (key == "portrait") Portrait = value;
            }
        }
    }
}
