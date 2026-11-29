using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ju.RuleSystem
{
    public enum RuleMode 
    { 
        Prohibition,        // "~하지 마시오": 트리거가 발생하면 위반
        Obligation,         // "~하면 N초 안에 ~하시오": 트리거 발생 후 N초 내에 수행 필요
        Passive             // 트리거 없이 onActivated / reactions만 사용 (상시 제약, 시간 경과 등)
    }

    public enum RuleVeracity 
    { 
        Truthful,           // 규칙대로 적용
        Deceptive           // 가짜 규칙 -> 어떻게 할지 의논 필요
    }

    public enum RuleRepeat
    {
        Always,             // 조건이 맞을 때마다
        OncePerTarget,      // 같은 대상에 대해선 규칙이 한 번 완결되면 비활성
        OncePerRule         // 규칙이 완결되면 이후 영구 비활성
    }

    [Serializable]
    public class RuleReaction
    {
        public RuleTrigger trigger = new();
        public List<RuleEffect> effects = new();
    }

    [CreateAssetMenu(menuName = "Data/Rule Definition", fileName = "Rule")]
    public class RuleDefinition : ScriptableObject
    {
        [Header("식별")]
        public int ruleId;
        [TextArea] public string displayText;

        [Header("논리")]
        public RuleMode mode;
        public RuleVeracity veracity;
        [Tooltip("Prohibition: 금지된 행동 / Obligation: 발동 계기")]
        public RuleTrigger trigger = new();
        [Tooltip("Obligation 전용: 트리거 이후 수행해야 하는 행동")]
        public RuleTrigger response = new();
        [Tooltip("Obligation 전용: 0 이하면 제한 시간 없음 (응답 또는 실패 트리거 발생 때까지 대기")]
        public float deadline = 5f;
        [Tooltip("Obligation 전용: 대기 중 이 사건이 발생하면 즉시 위반 처리")]
        public bool useFailTrigger;
        public RuleTrigger failTrigger = new();
        public RuleRepeat repeat = RuleRepeat.Always;

        [Header("추첨 시 방 선정")]
        [Tooltip("규칙이 뽑힐 때 방을 무작위로 선정. 트리거의 TargetFilter.useSelectedRooms로 참조")]
        public bool useRandomRooms;
        [Tooltip("선정할 방 개수 (최소, 최대). 고정 개수는 같은 값")]
        public Vector2Int randomRoomCount = new(3, 3);
        public bool excludeStartRoom = true;

        [Header("등장 조건")]
        [Tooltip("이 방 ID가 이번 판 맵에 모두 존재할 때만 추첨 대상. (맵이 방 프리팹을 무작위로 고르므로 필요)")]
        public List<int> requiredRoomIds = new();

        [Header("효과")]
        [Tooltip("규칙이 뽑힌 직후 1회 실행 (아이템 배치, 상시 제약 적용, 일정 시간 뒤 발동 예약 등)")]
        public List<RuleEffect> onActivated = new();
        [Tooltip("Obligation 전용: 계기가 발생한 즉시 실행")]
        public List<RuleEffect> onTrigger = new();
        [Tooltip("Obligation 전용: 응답에 성공했을 때 실행")]
        public List<RuleEffect> onFulfilled = new();
        [Tooltip("Prohibition: 금지 행동 발생 시 / Obligation: 제한 시간 초과 또는 실패 트리거 발생 시")]
        public List<RuleEffect> onViolation = new();
        [Tooltip("모든 모드에서 동작하는 보조 반응 (복합 규칙용)")]
        public List<RuleReaction> reactions = new();

        [Header("추첨")]
        [Min(0)] public float weight = 1f;
        [Tooltip("같은 그룹의 규칙은 한 판에 하나로 제한(모순/중복 방지). 비우면 제한 없음")]
        public string exclusiveGroup;
    }
}

