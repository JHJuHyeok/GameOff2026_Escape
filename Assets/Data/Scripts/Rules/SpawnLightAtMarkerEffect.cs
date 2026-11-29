using UnityEngine;
using Ju.Environment;
using Ju.Visual;

namespace Ju.RuleSystem
{
    /// 씬에 배치한 WorldMarker(ID로 지정)의 위치에 원형 광원을 만든다. 플레이어가 있는 방의 마커를 우선 사용.
    [CreateAssetMenu(menuName = "Effects/Spawn Light At Marker")]
    public class SpawnLightAtMarkerEffect : RuleEffect
    {
        public int markerId;
        [Min(0.1f)] public float radius = 3f;
        [Range(0f, 1f)] public float softness = 0.35f;
        [Tooltip("0이면 무기한 (RemoveMarkerLightEffect로 끄기)")]
        public float duration = 0f;
        public float fadeIn = 0.5f;
        public float fadeOut = 1.5f;

        public override void Apply(RuleContext ctx, RuleEvent trigger)
        {
            var o = BlackoutOverlay.Instance;
            if (o == null) return;
            if (!WorldMarker.TryGet(markerId, out var t, ctx.Room))
            {
                Debug.LogWarning($"[SpawnLightAtMarkerEffect] WorldMarker ID {markerId}를 찾지 못했습니다.");
                return;
            }
            o.AddLight(t, radius, softness, duration > 0f ? duration : -1f, fadeIn, fadeOut);
        }
    }
}
