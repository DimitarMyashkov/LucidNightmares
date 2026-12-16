using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace LucidNightmares.Game
{
    /// <summary>The text box at the bottom of the screen with portrait, name, line and choices.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class DialogueBox : MonoBehaviour
    {
        [Serializable]
        public class PortraitEntry
        {
            public string id;
            public Sprite sprite;
        }

        [Tooltip("The compiled .json file that Unity creates next to your .ink file.")]
        public TextAsset story;
        public StyleSheet styles;
        public List<PortraitEntry> portraits = new List<PortraitEntry>();

        public DialogueRunner Runner { get; private set; }
        public bool IsOpen => Runner != null && Runner.IsOpen;

        private Label _prompt;
        private VisualElement _box;
        private VisualElement _portrait;
        private VisualElement _choices;
        private Label _speaker;
        private Label _text;
        private Label _more;

        private void OnEnable()
        {
            if (Runner == null) Runner = new DialogueRunner(story.text);

            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.styleSheets.Add(styles);

            _prompt = Add(root, new Label(), "prompt");
            _box = Add(root, new VisualElement(), "dialogue");
            _portrait = Add(_box, new VisualElement(), "portrait");
            var body = Add(_box, new VisualElement(), "body");
            _speaker = Add(body, new Label(), "speaker");
            _text = Add(body, new Label(), "line");
            _choices = Add(body, new VisualElement(), "choices");
            _more = Add(body, new Label("E or click to continue"), "more");
            _box.RegisterCallback<ClickEvent>(_ => Advance());

            ShowPrompt(null);
            Refresh();
        }

        public bool StartDialogue(string knot)
        {
            var started = Runner.Start(knot);
            Refresh();
            return started;
        }

        public void Advance()
        {
            Runner.Advance();
            Refresh();
        }

        public void Choose(int index)
        {
            Runner.Choose(index);
            Refresh();
        }

        public void ShowPrompt(string text)
        {
            _prompt.text = text ?? "";
            Show(_prompt, !string.IsNullOrEmpty(text));
        }

        private void Refresh()
        {
            Show(_box, IsOpen);
            if (!IsOpen) return;

            _speaker.text = Runner.Speaker;
            _text.text = Runner.Text;

            var portrait = portraits.Find(p => p.id == Runner.Portrait);
            Show(_portrait, portrait != null);
            if (portrait != null) _portrait.style.backgroundImage = new StyleBackground(portrait.sprite);

            _choices.Clear();
            for (var i = 0; i < Runner.Choices.Count; i++)
            {
                var index = i;
                var button = new Button(() => Choose(index)) { text = $"{i + 1}.  {Runner.Choices[i]}" };
                Add(_choices, button, "choice");
            }
            Show(_more, Runner.Choices.Count == 0);
        }

        private static T Add<T>(VisualElement parent, T element, string className) where T : VisualElement
        {
            element.AddToClassList(className);
            parent.Add(element);
            return element;
        }

        private static void Show(VisualElement element, bool visible) =>
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
