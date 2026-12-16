using System.Collections.Generic;
using System.Linq;
using LucidNightmares.Duel;

namespace LucidNightmares.Game
{
    /// <summary>
    /// Narrows down legal actions as the player clicks: first any sacrifices, then a zone, then a target.
    /// </summary>
    public class DuelSelection
    {
        private readonly List<DuelAction> _options;
        private readonly List<int> _sacrifices = new List<int>();
        private readonly bool _clickTarget;
        private int _target;
        private int _zone = -1;

        /// <param name="clickTarget">Wait for a click even when there is only one target.</param>
        public DuelSelection(IEnumerable<DuelAction> options, bool clickTarget = false)
        {
            _options = options.ToList();
            _clickTarget = clickTarget;
        }

        public IReadOnlyList<int> Sacrifices => _sacrifices;
        private int Needed => _options.Count == 0 ? 0 : _options[0].Sacrifices.Length;
        public int SacrificesLeft => Needed - _sacrifices.Count;

        private IEnumerable<DuelAction> Matching => _options.Where(a =>
            _sacrifices.All(a.Sacrifices.Contains) && (_zone < 0 || a.Zone == _zone) &&
            (_target == 0 || a.TargetId == _target));

        /// <summary>What is being played; says which kind of zone is being picked.</summary>
        public ActionType Type => _options[0].Type;

        /// <summary>Zones that can be clicked next. Empty when there is nothing to decide.</summary>
        public HashSet<int> PickableZones()
        {
            if (SacrificesLeft > 0 || _zone >= 0) return new HashSet<int>();
            var zones = new HashSet<int>(Matching.Select(a => a.Zone).Where(zone => zone >= 0));
            if (zones.Count < 2) zones.Clear();
            return zones;
        }

        public void PickZone(int zone)
        {
            if (PickableZones().Contains(zone)) _zone = zone;
        }

        /// <summary>Creatures that can be clicked next.</summary>
        public HashSet<int> Pickable()
        {
            var ids = SacrificesLeft > 0
                ? Matching.SelectMany(a => a.Sacrifices).Where(id => !_sacrifices.Contains(id))
                : PickableZones().Count > 0 ? Enumerable.Empty<int>()
                : Ready == null ? Matching.Select(a => a.TargetId).Where(id => id != 0) : Enumerable.Empty<int>();
            return new HashSet<int>(ids);
        }

        /// <summary>The finished action, or null while something still has to be picked.</summary>
        public DuelAction Ready
        {
            get
            {
                if (SacrificesLeft > 0 || (_clickTarget && _target == 0)) return null;
                var left = Matching.ToList();
                return left.Count == 1 ? left[0] : null;
            }
        }

        public void Pick(int creatureId)
        {
            if (!Pickable().Contains(creatureId)) return;
            if (SacrificesLeft > 0) _sacrifices.Add(creatureId);
            else _target = creatureId;
        }
    }
}
