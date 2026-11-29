using System;
using System.Collections.Generic;
using UnityEngine;
using MainSystem;
using Ju.Player;
using Ju.Environment;

namespace Ju.RuleSystem
{
    public class ActiveRule
    {
        public RuleDefinition Def;
        public bool Pending;
        public float Remaining;
        public RuleEvent Activator;
        public HashSet<int> SelectedRoomIds;                       // 추첨 때 뽑은 방 (없으면 null)
        public readonly HashSet<ITargetable> Consumed = new();     // OncePerTarget: 이미 완결된 대상
        public bool Exhausted;                                     // OncePerRule: 완결됨
    }

    public class RuleManager : MonoBehaviour
    {
        public static RuleManager Instance { get; private set; }

        [SerializeField] RuleDatabase database;
        [SerializeField] int ruleCount = 3;
        [SerializeField] PlayerStats stats;
        [SerializeField] PlayerController player;
        [Tooltip("지정하면 맵 생성이 끝난 뒤에 규칙을 추첨한다 (랜덤 방 선정, 등장 조건, 컨테이너 배치에 필요)")]
        [SerializeField] MapGenerator map;

        public RuleContext Context { get; private set; }
        public IReadOnlyList<ActiveRule> ActiveRules => active;

        // UI 연결용
        public event Action<IReadOnlyList<ActiveRule>> RulesDrawn;
        public event Action<ActiveRule> RuleViolated, RuleFulfilled, ObligationStarted;

        private readonly List<ActiveRule> active = new();
        private readonly Queue<RuleEvent> queue = new();        // 이벤트 재진입 방지용

        private void Awake()
        {
            Instance = this;
            Context = new RuleContext
            {
                Stats = stats,
                Player = player,
                World = new WorldState(),
                Runner = this
            };
        }

        private void OnEnable() => EventBus<RuleEvent>.Subscribe(queue.Enqueue);
        private void OnDisable() => EventBus<RuleEvent>.UnSubscribe(queue.Enqueue);

        private void Start()
        {
            // MapGenerator.Start와의 실행 순서에 의존하지 않도록, 맵이 준비된 뒤에 시작
            if (map == null || map.IsGenerated) { StartNewRun(0); return; }
            map.Generated += OnMapGenerated;
        }

        private void OnMapGenerated()
        {
            map.Generated -= OnMapGenerated;
            StartNewRun(0);
        }

        private void OnDestroy()
        {
            if (map != null) map.Generated -= OnMapGenerated;
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            while (queue.Count > 0) Process(queue.Dequeue());

            // Obligation 타이머 (deadline <= 0이면 시간 제한 없음)
            foreach (var r in active)
            {
                if (!r.Pending || r.Def.deadline <= 0f) continue;
                r.Remaining -= Time.deltaTime;
                if (r.Remaining > 0f) continue;

                r.Pending = false;
                if (r.Def.veracity == RuleVeracity.Truthful)
                {
                    Violate(r, r.Activator);
                    Consume(r, r.Activator);
                }
            }
        }

        // ---------------- 추첨 ----------------
        /// 새 게임 시작: 규칙 n개 추첨, 상태 초기화. seed 0 = 랜덤
        public void StartNewRun(int seed)
        {
            StopAllCoroutines();                // 이전 판에서 예약된 지연/지속 효과 정리
            active.Clear(); queue.Clear(); Context.World.Clear();
            Context.Inventory = player != null ? player.Inventory : null;

            var rng = seed == 0 ? new System.Random() : new System.Random(seed);
            foreach (var def in Draw(rng, ruleCount))
            {
                var r = new ActiveRule { Def = def };
                if (def.useRandomRooms) r.SelectedRoomIds = PickRooms(def, rng);
                active.Add(r);
            }

            RulesDrawn?.Invoke(active);
            foreach (var r in active) ApplyAll(r.Def.onActivated, default);
        }

        /// 가중치로 규칙 추첨 + 맵 등장 조건 + exclusiveGroup 충돌 방지
        private List<RuleDefinition> Draw(System.Random rng, int count)
        {
            var roomIds = CollectRoomIds();
            var pool = new List<RuleDefinition>(database.rules.FindAll(r => r != null && r.weight > 0 && IsEligible(r, roomIds)));
            var result = new List<RuleDefinition>();
            var usedGroups = new HashSet<string>();

            while (result.Count < count && pool.Count > 0)
            {
                float total = 0;
                foreach (var r in pool) total += r.weight;
                float roll = (float)rng.NextDouble() * total;
                int idx = 0;
                for (; idx < pool.Count - 1; idx++) { roll -= pool[idx].weight; if (roll <= 0) break; }
                var pick = pool[idx]; pool.RemoveAt(idx);

                if (!string.IsNullOrEmpty(pick.exclusiveGroup) && !usedGroups.Add(pick.exclusiveGroup)) continue;
                result.Add(pick);
            }
            return result;
        }

        private HashSet<int> CollectRoomIds()
        {
            var set = new HashSet<int>();
            if (map != null) foreach (var room in map.Rooms) if (room != null) set.Add(room.Id);
            return set;
        }

        private bool IsEligible(RuleDefinition d, HashSet<int> roomIds)
        {
            if (map == null) return true;       // 맵 정보가 없으면 걸러내지 않음
            foreach (int id in d.requiredRoomIds) if (!roomIds.Contains(id)) return false;
            if (d.useRandomRooms && CandidateRoomIds(d).Count < Mathf.Max(1, d.randomRoomCount.x)) return false;
            return true;
        }

        /// 랜덤 선정 후보 방 ID (중복 제거, ID 0 제외, 시작 방 제외 옵션)
        private List<int> CandidateRoomIds(RuleDefinition d)
        {
            var set = new HashSet<int>();
            foreach (var room in map.Rooms)
            {
                if (room == null || room.Id == 0) continue;
                if (d.excludeStartRoom && room == map.StartRoom) continue;
                set.Add(room.Id);
            }
            return new List<int>(set);
        }

        private HashSet<int> PickRooms(RuleDefinition d, System.Random rng)
        {
            var result = new HashSet<int>();
            if (map == null) return result;

            var cands = CandidateRoomIds(d);
            int min = Mathf.Max(1, d.randomRoomCount.x);
            int max = Mathf.Max(min, d.randomRoomCount.y);
            int n = Math.Min(rng.Next(min, max + 1), cands.Count);

            for (int i = cands.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (cands[i], cands[j]) = (cands[j], cands[i]);
            }
            for (int i = 0; i < n; i++) result.Add(cands[i]);

            Debug.Log($"[RuleManager] '{d.name}' 선정된 방 ID: {string.Join(", ", result)}");
            return result;
        }

        // ---------------- 판정 ----------------
        private void Process(RuleEvent e)
        {
            for (int i = 0; i < active.Count; i++)
            {
                var r = active[i];
                var d = r.Def;

                // 보조 반응: 모든 모드에서 동작
                foreach (var re in d.reactions)
                    if (re.trigger.Matches(e, Context, r.SelectedRoomIds)) ApplyAll(re.effects, e);

                switch (d.mode)
                {
                    case RuleMode.Prohibition:
                        if (CanFire(r, e) && d.trigger.Matches(e, Context, r.SelectedRoomIds))
                        {
                            if (d.veracity == RuleVeracity.Truthful) Violate(r, e);
                            Consume(r, e);
                        }
                        break;

                    case RuleMode.Obligation:
                        ProcessObligation(r, e);
                        break;

                        // Passive: 주 트리거 없음
                }
            }
        }

        private void ProcessObligation(ActiveRule r, RuleEvent e)
        {
            var d = r.Def;
            var activatorTarget = r.Activator.Target;

            if (r.Pending)
            {
                if (d.response.Matches(e, Context, r.SelectedRoomIds, activatorTarget))
                {
                    r.Pending = false;
                    if (d.veracity == RuleVeracity.Deceptive) Violate(r, e);
                    else Fulfill(r, e);
                    Consume(r, r.Activator);
                }
                else if (d.useFailTrigger && d.failTrigger.Matches(e, Context, r.SelectedRoomIds, activatorTarget))
                {
                    r.Pending = false;
                    if (d.veracity == RuleVeracity.Truthful) Violate(r, e);
                    Consume(r, r.Activator);
                }
            }
            else if (CanFire(r, e) && d.trigger.Matches(e, Context, r.SelectedRoomIds))
            {
                r.Pending = true;
                r.Remaining = d.deadline;
                r.Activator = e;
                ApplyAll(d.onTrigger, e);
                ObligationStarted?.Invoke(r);
            }
        }

        private static bool CanFire(ActiveRule r, RuleEvent e)
        {
            if (r.Exhausted) return false;
            if (r.Def.repeat == RuleRepeat.OncePerTarget && e.Target != null && r.Consumed.Contains(e.Target)) return false;
            return true;
        }

        /// 규칙이 한 번 '완결'(응답 성공 / 위반 처리)되었을 때 반복 정책 반영
        private static void Consume(ActiveRule r, RuleEvent activator)
        {
            switch (r.Def.repeat)
            {
                case RuleRepeat.OncePerTarget:
                    if (activator.Target != null) r.Consumed.Add(activator.Target);
                    break;
                case RuleRepeat.OncePerRule:
                    r.Exhausted = true;
                    break;
            }
        }

        private void ApplyAll(List<RuleEffect> list, RuleEvent e)
        {
            if (list == null) return;
            foreach (var fx in list) if (fx != null) fx.Apply(Context, e);
        }

        private void Violate(ActiveRule r, RuleEvent e) { ApplyAll(r.Def.onViolation, e); RuleViolated?.Invoke(r); }
        private void Fulfill(ActiveRule r, RuleEvent e) { ApplyAll(r.Def.onFulfilled, e); RuleFulfilled?.Invoke(r); }
    }
}
