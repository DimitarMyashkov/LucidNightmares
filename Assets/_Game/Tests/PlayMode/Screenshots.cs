using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace LucidNightmares.Tests
{
    /// <summary>
    /// Saves pictures of a running scene when the LUCID_SHOTS environment variable names a folder.
    /// Works without a game window, so it also works on the command line.
    /// </summary>
    public static class Screenshots
    {
        public static IEnumerator Save(string name, UIDocument document = null)
        {
            var folder = Environment.GetEnvironmentVariable("LUCID_SHOTS");
            if (string.IsNullOrEmpty(folder) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                yield break;

            var target = new RenderTexture(1920, 1080, 24);
            var camera = Camera.main;
            var panel = document != null ? document.panelSettings : null;
            var previousPanelTarget = panel != null ? panel.targetTexture : null;
            var previousCameraTarget = camera != null ? camera.targetTexture : null;

            if (panel != null) panel.targetTexture = target;
            else if (camera != null) camera.targetTexture = target;
            for (var i = 0; i < 20; i++) yield return null;

            var active = RenderTexture.active;
            RenderTexture.active = target;
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            picture.Apply();
            RenderTexture.active = active;

            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());

            if (panel != null) panel.targetTexture = previousPanelTarget;
            if (camera != null) camera.targetTexture = previousCameraTarget;
            UnityEngine.Object.Destroy(picture);
            target.Release();
        }
    }
}
