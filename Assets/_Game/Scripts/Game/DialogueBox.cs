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
        public class Picture
        {
            public string id;
            public Sprite sprite;
        }

        [Tooltip("The compiled .json file that Unity creates next to your .ink file.")]
        public TextAsset story;
        public StyleSheet styles;
        public List<Picture> portraits = new List<Picture>();
        [Tooltip("Full-screen pictures for cutscenes, shown with the \"# image: id\" tag.")]
        public List<Picture> images = new List<Picture>();

        public DialogueRunner Runner { get; private set; }
        public bool IsOpen => Runner != null && Runner.IsOpen;

        private Action _whenClosed;
        private bool _wasOpen;
        private Label _prompt;
        private VisualElement _image;
        private VisualElement _box;
        private VisualElement _portrait;
        private VisualElement _choices;
        private Label _speaker;
        private Label _text;
        private Label _more;

        private void OnEnable()
        {
            if (Runner == null)
            {
                Runner = new DialogueRunner(story.text);
                if (GameSession.Active && !string.IsNullOrEmpty(GameSession.Progress.Data.inkState))
                    Runner.LoadState(GameSession.Progress.Data.inkState);
            }

            var root = UiKit.Root(GetComponent<UIDocument>(), styles);
            _image = UiKit.Box(root, "cutscene");
            _prompt = UiKit.Text(root, "", "prompt");
            _box = UiKit.Box(root, "dialogue");
            _portrait = UiKit.Box(_box, "portrait");
            var body = UiKit.Box(_box, "body");
            _speaker = UiKit.Text(body, "", "speaker");
            _text = UiKit.Text(body, "", "line");
            _choices = UiKit.Box(body, "choices");
            _more = UiKit.Text(body, "E or click to continue", "more");
            _box.RegisterCallback<ClickEvent>(_ => Advance());
            _image.RegisterCallback<ClickEvent>(_ => Advance());

            ShowPrompt(null);
            Refresh();
        }

        public bool StartDialogue(string knot)
        {
            var started = Runner.Start(knot);
            Refresh();
            return started;
        }

        /// <summary>Plays a knot and then runs the next step. A missing or empty knot goes straight on.</summary>
        public void Play(string knot, Action whenClosed)
        {
            _whenClosed = whenClosed;
            if (!string.IsNullOrEmpty(knot) && StartDialogue(knot)) return;

            _whenClosed = null;
            whenClosed?.Invoke();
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
            var image = IsOpen ? images.Find(p => p.id == Runner.Image) : null;
            Show(_image, image != null);
            if (image != null) _image.style.backgroundImage = new StyleBackground(image.sprite);

            if (!IsOpen)
            {
                Closed();
                return;
            }
            _wasOpen = true;

            _speaker.text = Runner.Speaker;
            _text.text = Runner.Text;

            var portrait = portraits.Find(p => p.id == Runner.Portrait);
            Show(_portrait, portrait != null);
            if (portrait != null) _portrait.style.backgroundImage = new StyleBackground(portrait.sprite);

            _choices.Clear();
            for (var i = 0; i < Runner.Choices.Count; i++)
            {
                var index = i;
                UiKit.Button(_choices, $"{i + 1}.  {Runner.Choices[i]}", () => Choose(index), "choice");
            }
            Show(_more, Runner.Choices.Count == 0);
        }

        private void Closed()
        {
            if (!_wasOpen) return;
            _wasOpen = false;

            if (GameSession.Active)
            {
                GameSession.Progress.Data.inkState = Runner.SaveState();
                GameSession.Save();
            }
            var next = _whenClosed;
            _whenClosed = null;
            next?.Invoke();
        }

        private static void Show(VisualElement element, bool visible) =>
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
