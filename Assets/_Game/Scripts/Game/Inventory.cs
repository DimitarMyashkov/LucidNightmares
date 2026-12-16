using System.Collections.Generic;

namespace LucidNightmares.Game
{
    /// <summary>The things the player has picked up.</summary>
    public class Inventory
    {
        private readonly HashSet<string> _items = new HashSet<string>();

        public void Add(string itemId) => _items.Add(itemId);

        public bool Has(string itemId) => _items.Contains(itemId);
    }
}
