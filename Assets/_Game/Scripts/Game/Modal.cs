using System.Collections.Generic;
using UnityEngine;

namespace LucidNightmares.Game
{
    /// <summary>Tracks open full-screen menus, so the world ignores input behind them.</summary>
    public static class Modal
    {
        private static readonly HashSet<object> Open = new HashSet<object>();

        public static bool IsOpen => Open.Count > 0;
        /// <summary>Stops the key that closed one menu from opening another in the same frame.</summary>
        public static int ClosedOnFrame { get; private set; } = -1;

        public static void Set(object owner, bool open)
        {
            if (open) Open.Add(owner);
            else if (Open.Remove(owner)) ClosedOnFrame = Time.frameCount;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Open.Clear();
    }
}
