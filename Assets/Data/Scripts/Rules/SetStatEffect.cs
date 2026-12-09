using UnityEngine;

namespace Ju.RuleSystem
{
    [CreateAssetMenu(menuName = "Effects/Set Stat")]
    public class SetStatEffect : RuleEffect
    {
        public StatType stat = StatType.Hunger;
        public float value = 0f;

        public override void Apply(RuleContext ctx, RuleEvent trigger)
            => ctx.Stats.Modify(stat, value - ctx.Stats.Get(stat));
    }
}