using System;
using System.Collections.Generic;
using UnityEngine;
using MainSystem;
using Ju.Player;
using Ju.Environment;

namespace Ju.RuleSystem
{
    /// "어디서(Floor) 무엇을(Target) 어떻게(Action) 했는가" - 'Floor'는 이후 수정 가능성 있음
    public readonly struct RuleEvent : IEvent
    {
        public readonly ActionType Action;
        public readonly ITargetable Target;
        public readonly int Floor;
        public RuleEvent(ActionType action, ITargetable target, int floor)
        { Action = action; Target = target; Floor = floor; }
    }

    // ----------- 트리거 = 행동 + 대상 + 조건 -----------
    [Serializable]
    public class RuleTrigger
    {
        public ActionType action;
        public TargetFilter target = new();
        public List<RuleCondition> conditions = new();

        public bool Matches(RuleEvent e, RuleContext ctx, HashSet<int> selectedRooms = null, ITargetable activatorTarget = null)
        {
            if (e.Action != action) return false;
            if (!target.Matches(e.Target, e.Floor, selectedRooms, activatorTarget)) return false;
            foreach (var c in conditions) if (!c.Evaluate(ctx)) return false;
            return true;
        }
    }

    public enum TargetSubtype { Any, Container, Teleporter }

    /// ----------- 대상 필터 -----------
    [Serializable]
    public class TargetFilter
    {
        public TargetKind kind = TargetKind.Any;
        public int specificId;                       // 비었으면 무시
        public bool restrictFloor;
        public int floor;

        [Tooltip("Kind가 Object일 때 Container / Teleporter로 한 번 더 구분")]
        public TargetSubtype subtype = TargetSubtype.Any;
        [Tooltip("대상이 이 규칙이 추첨한 방 중 하나일 때만 일치 (RuleDefinition.useRandomRooms와 함께 사용)")]
        public bool useSelectedRooms;
        [Tooltip("Obligation 응답용: 계기가 된 대상과 '다른' 대상일 때만 일치")]
        public bool differentFromActivator;

        public bool Matches(ITargetable t, int eventFloor, HashSet<int> selectedRooms = null, ITargetable activatorTarget = null)
        {
            if (restrictFloor && eventFloor != floor) return false;

            if (t == null)
                return kind == TargetKind.Any && specificId == 0 && subtype == TargetSubtype.Any
                       && !useSelectedRooms && !differentFromActivator;

            if (kind != TargetKind.Any && t.Kind != kind) return false;
            if (specificId != 0 && t.Id != specificId) return false;

            switch (subtype)
            {
                case TargetSubtype.Container: if (t is not ContainerObject) return false; break;
                case TargetSubtype.Teleporter: if (t is not TeleportObject) return false; break;
            }

            if (useSelectedRooms)
            {
                if (selectedRooms == null || t is not RoomSpace room || !selectedRooms.Contains(room.Id)) return false;
            }

            if (differentFromActivator && activatorTarget != null && ReferenceEquals(t, activatorTarget)) return false;
            return true;
        }
    }

    // ----------- 조건 -----------
    [Serializable]
    public class RuleCondition
    {
        public enum Kind { Stat, WeightRatio, FlagOn, FlagOff, TotalWeight, HasItem, InRoom, NearMarker }
        public Kind kind;
        public StatType stat;
        public Comparison comparison;
        public float value;
        public string flag;


        [Tooltip("HasItem")] public ItemData item;
        [Tooltip("InRoom")] public int roomId;
        [Tooltip("NearMarker: WorldMarker ID와 반경")] public int markerId;
        public float radius = 3f;

        public bool Evaluate(RuleContext c)
        {
            switch (kind)
            {
                case Kind.Stat: return Compare(c.Stats.Get(stat), comparison, value);
                case Kind.WeightRatio: return Compare(c.Player.Inventories.WeightRatio, comparison, value);
                case Kind.TotalWeight: return Compare(c.Player.Inventories.TotalWeight, comparison, value);
                case Kind.FlagOn: return c.World.Has(flag);
                case Kind.FlagOff: return !c.World.Has(flag);

                case Kind.HasItem:
                    if (item == null) return false;
                    foreach (var g in c.Player.Inventories.Inventories)
                        if (g.Contains(item)) return true;
                    return false;

                case Kind.InRoom:
                    return c.Room != null && c.Room.Id == roomId;

                case Kind.NearMarker:
                    if (!WorldMarker.TryGet(markerId, out var m, c.Room)) return false;
                    return ((Vector2)(c.Player.transform.position - m.position)).sqrMagnitude <= radius * radius;
            }
            return true;
        }
        private static bool Compare(float a, Comparison op, float b) => op switch
        {
            Comparison.Less => a < b,
            Comparison.LessOrEqual => a <= b,
            Comparison.Greater => a > b,
            _ => a >= b
        };
    }

    // ----------- 월드 상태 & 컨텍스트 -----------
    /// 공간/환경 상태 플래그
    public class WorldState
    {
        private readonly HashSet<string> flags = new();
        public bool Has(string f) => flags.Contains(f);
        public void Set(string f, bool on) { if (on) flags.Add(f); else flags.Remove(f); }
        public void Clear() => flags.Clear();
    }

    /// 효과/조건이 접근할 게임 상태 집합
    public class RuleContext
    {
        public PlayerStats Stats;
        public GridInventory Inventory;
        public PlayerController Player;
        public WorldState World;
        public MonoBehaviour Runner;            // 코루틴 실행용
        public int Floor => Player.CurrentFloor;
        public RoomSpace Room => Player.CurrentSpace;
    }
}
