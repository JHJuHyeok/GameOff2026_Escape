using System.Collections.Generic;
using UnityEngine;

namespace Ju.RuleSystem
{
    [CreateAssetMenu(menuName = "Effects/Restrict Acquire while Duplicates")]
    public class RestrictAcquireWhileDuplicatesEffect : RuleEffect
    {
        public ItemType blockedType = ItemType.Use;
        [Min(2)] public int duplicateThreshold = 3;
        public string reasonText = "같은 물건이 많습니다.";

        public override void Apply(RuleContext ctx, RuleEvent trigger)
        {
            var owner = ctx.Player.Inventories;
            var rule = new DuplicateRule(owner, blockedType, duplicateThreshold, reasonText);
            foreach (var g in new List<GridInventory>(owner.Inventories)) g.AddRule(rule);
        }

        private sealed class DuplicateRule : IPlacementRule
        {
            private readonly PlayerInventory owner;
            private readonly ItemType blocked;
            private readonly int threshold;
            private readonly string reasonText;

            public DuplicateRule(PlayerInventory owner, ItemType blocked, int threshold, string reasonText)
            { this.owner = owner; this.blocked = blocked; this.threshold = threshold; this.reasonText = reasonText; }

            public bool CanAccept(GridInventory inv, ItemInstance item, out string reason)
            {
                reason = null;
                if (item.Data.type != blocked) return true;
                if (item.Owner != null && owner.Contains(item.Owner)) return true;
                if (!HasDuplicates()) return true;
                reason = reasonText;
                return false;
            }

            private bool HasDuplicates()
            {
                var counts = new Dictionary<ItemData, int>();
                foreach (var grid in owner.Inventories)
                    foreach (var it in grid.Items)
                    {
                        counts.TryGetValue(it.Data, out int n);
                        if (++n >= threshold) return true;
                        counts[it.Data] = n;
                    }
                return false;
            }
        }
    }
}