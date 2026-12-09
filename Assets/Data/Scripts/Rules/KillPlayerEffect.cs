using UnityEngine;

namespace Ju.RuleSystem
{
    [CreateAssetMenu(menuName = "Effects/Kill Player")]
    public class KillPlayerEffect : RuleEffect
    {
        public override void Apply(RuleContext ctx, RuleEvent trigger)
            => ctx.Stats.Killed();
        
    }
}