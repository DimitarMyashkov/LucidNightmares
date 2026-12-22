using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace LucidNightmares.Game
{
    /// <summary>Falling asleep and waking: eyelids that close and open, and the red tunnel between.</summary>
    public static class Dream
    {
        private const float LidSeconds = 0.9f;
        private const float TunnelSeconds = 1.6f;
        private const int Rings = 12;

        /// <summary>Tests set this to skip the animations.</summary>
        public static bool Instant;

        /// <summary>Two black lids meet in the middle and stay there.</summary>
        public static IEnumerator CloseEyes(VisualElement parent)
        {
            var top = Lid(parent, true);
            var bottom = Lid(parent, false);
            yield return Animate(LidSeconds, t => SetLids(top, bottom, t * t));
        }

        /// <summary>Lids that start closed, open and are removed.</summary>
        public static IEnumerator OpenEyes(VisualElement parent)
        {
            var top = Lid(parent, true);
            var bottom = Lid(parent, false);
            yield return Animate(LidSeconds, t => SetLids(top, bottom, (1 - t) * (1 - t)));
            top.RemoveFromHierarchy();
            bottom.RemoveFromHierarchy();
        }

        /// <param name="falling">True rushes into the dream; false runs the same tunnel backwards.</param>
        public static IEnumerator Tunnel(VisualElement parent, bool falling)
        {
            var tunnel = Fill(parent);
            tunnel.name = "tunnel";
            tunnel.style.backgroundColor = Color.black;
            tunnel.style.overflow = Overflow.Hidden;

            var rings = new VisualElement[Rings];
            for (var i = 0; i < Rings; i++)
            {
                rings[i] = new VisualElement();
                rings[i].style.position = Position.Absolute;
                Round(rings[i]);
                tunnel.Add(rings[i]);
            }

            yield return Animate(TunnelSeconds, t =>
            {
                var travel = (falling ? t : 1 - t) * 3f;
                for (var i = 0; i < Rings; i++)
                {
                    var depth = Mathf.Repeat((float)i / Rings + travel, 1f);
                    // Fades towards black at both ends, so the tunnel does not start or stop abruptly.
                    var edge = Mathf.Clamp01(Mathf.Min(t, 1 - t) * 5f);
                    Draw(rings[i], depth, depth * edge);
                }
            });
            tunnel.RemoveFromHierarchy();
        }

        private static void Draw(VisualElement ring, float depth, float strength)
        {
            var size = depth * depth * 220f;
            ring.style.width = Length.Percent(size);
            ring.style.height = Length.Percent(size);
            ring.style.left = Length.Percent(50 - size / 2);
            ring.style.top = Length.Percent(50 - size / 2);

            var width = 4 + 40 * depth * depth;
            var colour = new Color(0.9f, 0.08f, 0.14f, strength);
            ring.style.borderTopWidth = ring.style.borderBottomWidth = width;
            ring.style.borderLeftWidth = ring.style.borderRightWidth = width;
            ring.style.borderTopColor = ring.style.borderBottomColor = colour;
            ring.style.borderLeftColor = ring.style.borderRightColor = colour;
        }

        private static void Round(VisualElement ring)
        {
            var half = Length.Percent(50);
            ring.style.borderTopLeftRadius = ring.style.borderTopRightRadius = half;
            ring.style.borderBottomLeftRadius = ring.style.borderBottomRightRadius = half;
        }

        private static VisualElement Fill(VisualElement parent)
        {
            var box = new VisualElement();
            box.style.position = Position.Absolute;
            box.style.left = box.style.right = box.style.top = box.style.bottom = 0;
            parent.Add(box);
            return box;
        }

        private static VisualElement Lid(VisualElement parent, bool top)
        {
            var lid = new VisualElement();
            lid.style.position = Position.Absolute;
            lid.style.left = lid.style.right = 0;
            if (top) lid.style.top = 0;
            else lid.style.bottom = 0;
            lid.style.backgroundColor = Color.black;
            parent.Add(lid);
            return lid;
        }

        /// <param name="closed">0 is open, 1 is shut.</param>
        private static void SetLids(VisualElement top, VisualElement bottom, float closed)
        {
            // Just over half each, so no line of light is left between them.
            top.style.height = bottom.style.height = Length.Percent(50.5f * closed);
        }

        private static IEnumerator Animate(float seconds, Action<float> step)
        {
            for (var time = 0f; time < seconds && !Instant; time += Time.unscaledDeltaTime)
            {
                step(time / seconds);
                yield return null;
            }
            step(1f);
        }
    }
}
