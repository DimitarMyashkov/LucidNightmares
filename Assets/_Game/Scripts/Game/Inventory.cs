using System.Collections.Generic;

namespace LucidNightmares.Game
{
    /// <summary>The things the player has picked up.</summary>
    public class Inventory
    {
        private readonly List<string> _items;

        /// <param name="items">The saved list to keep in step, if there is one.</param>
        public Inventory(List<string> items = null) => _items = items ?? new List<string>();

        public void Add(string itemId)
        {
            if (!_items.Contains(itemId)) _items.Add(itemId);
        }

        public bool Has(string itemId) => _items.Contains(itemId);
    }
}
