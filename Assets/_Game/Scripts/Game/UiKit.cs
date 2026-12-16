using System;
using UnityEngine.UIElements;

namespace LucidNightmares.Game
{
    /// <summary>The few building blocks every screen is made from.</summary>
    public static class UiKit
    {
        /// <summary>An empty, styled, full-screen root that lets clicks through where it draws nothing.</summary>
        public static VisualElement Root(UIDocument document, StyleSheet styles)
        {
            var root = document.rootVisualElement;
            root.Clear();
            if (styles != null && !root.styleSheets.Contains(styles)) root.styleSheets.Add(styles);
            root.style.position = Position.Absolute;
            root.style.left = 0;
            root.style.right = 0;
            root.style.top = 0;
            root.style.bottom = 0;
            root.pickingMode = PickingMode.Ignore;
            return root;
        }

        public static VisualElement Box(VisualElement parent, string className) =>
            Add(parent, new VisualElement(), className);

        public static Label Text(VisualElement parent, string text, string className) =>
            Add(parent, new Label(text), className);

        public static Button Button(VisualElement parent, string text, Action clicked, string className = "button")
        {
            var button = new Button(() =>
            {
                AudioManager.Play(Sfx.Click);
                clicked();
            }) { text = text };
            return Add(parent, button, className);
        }

        public static T Add<T>(VisualElement parent, T element, string className) where T : VisualElement
        {
            element.AddToClassList(className);
            parent.Add(element);
            return element;
        }
    }
}
