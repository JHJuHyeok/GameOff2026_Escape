#if ENABLE_INPUT_SYSTEM
using MainSystem;
#endif
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ju.RuleSystem
{
    [CreateAssetMenu(menuName = "Effects/Movement Input Penalty")]
    public class MovementInputPenaltyEffect : RuleEffect
    {
        [Serializable] public struct Entry { public StatType stat; public float amount; }

        [Min(0.1f)] public float duration = 10f;
        public List<Entry> penalties = new()
        {
            new Entry { stat = StatType.Hunger, amount = -20f },
            new Entry { stat = StatType.Thirst, amount = -20f },
            new Entry { stat = StatType.Stress, amount = 20f },
        };
        [Tooltip("0이면 제한 없음")] [Min(0)] public int maxTriggers = 1;
        [Min(0f)] public float cooldown = 0.5f;

        public override void Apply(RuleContext ctx, RuleEvent trigger) => ctx.Runner.StartCoroutine(Run(ctx));

        private IEnumerator Run(RuleContext ctx)
        {
            float t = 0f, cd = 0f;
            int fired = 0;
            bool prev = false;

            while (t < duration)
            {
                float dt = Time.deltaTime;
                t += dt; cd -= dt;

                bool now = ReadMoveInput();
                if (now && !prev && cd <= 0f)
                {
                    foreach (var e in penalties) ctx.Stats.Modify(e.stat, e.amount);
                    cd = cooldown;
                    if (maxTriggers > 0 && ++fired >= maxTriggers) yield break;
                }
                prev = now;
                yield return null;
            }
        }

        // PlayerController.ReadMoveX와 같은 입력 경로
        private static bool ReadMoveInput()
        {
#if ENABLE_INPUT_SYSTEM
            var input = InputManager.Instance;
            return input != null && Mathf.Abs(input.Move.x) > 0.01f;
#else
            return Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.01f;
#endif
        }
    }
}
