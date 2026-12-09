using UnityEngine;

namespace Ju.RuleSystem
{
    [CreateAssetMenu(menuName = "Effects/Kill If Overweight")]
    public class KillIfOverweightEffect : RuleEffect
    {
        public float extraMaxWeight = 20f;

        public override void Apply(RuleContext ctx, RuleEvent trigger)
        {
            var inv = ctx.Player.Inventories;
            if (inv.TotalWeight > inv.MaxWeight - extraMaxWeight) ctx.Stats.Killed();
        }
    }
}