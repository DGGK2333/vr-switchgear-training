using System;
using System.Collections.Generic;
using UnityEngine;

namespace VRTraining
{
    /// <summary>
    /// 按步骤点亮当前操作对象（高亮 = 学员知道该动哪里）。
    /// 挂在 TrainingSystem 上，按「步骤 ID → 目标列表」配置，步骤切换时自动切换高亮。
    ///
    /// 用 Highlightable 组件的实现，所以目标物体必须带 Renderer。
    /// </summary>
    public class StepHighlighter : MonoBehaviour
    {
        [Serializable]
        public class StepTargets
        {
            public string stepId = "step_01";
            public List<Highlightable> targets = new List<Highlightable>();
        }

        [SerializeField] private TrainingSession session;
        [SerializeField] private List<StepTargets> map = new List<StepTargets>();

        [Tooltip("前一步的高亮在步骤切换后是否立即熄灭（建议开）")]
        [SerializeField] private bool clearOnSwitch = true;

        private readonly List<Highlightable> current = new List<Highlightable>();

        private void Awake()
        {
            if (session == null) session = FindObjectOfType<TrainingSession>();
        }

        private void OnEnable()
        {
            if (session == null) return;
            session.StepStarted += OnStepStarted;
            session.Finished += OnFinished;
            session.Started += OnStarted;
        }

        private void OnDisable()
        {
            if (session == null) return;
            session.StepStarted -= OnStepStarted;
            session.Finished -= OnFinished;
            session.Started -= OnStarted;
        }

        private void OnStarted(TrainingSession s) => Clear();
        private void OnFinished(TrainingReport r) => Clear();

        private void OnStepStarted(TrainingStep step, int index)
        {
            if (step == null) return;
            if (clearOnSwitch) Clear();

            for (int i = 0; i < map.Count; i++)
            {
                var entry = map[i];
                if (entry == null || entry.stepId != step.stepId) continue;

                for (int j = 0; j < entry.targets.Count; j++)
                {
                    var h = entry.targets[j];
                    if (h == null) continue;
                    h.SetHighlight(true);
                    current.Add(h);
                }
                break;
            }
        }

        private void Clear()
        {
            Highlightable.SetAll(current, false);
            current.Clear();
        }

        /// <summary>装配用：stepId → 目标 批量写入（Editor 构建脚本调用）</summary>
        public void Configure(TrainingSession s, IDictionary<string, List<Highlightable>> entries)
        {
            session = s;
            map.Clear();

            foreach (var kv in entries)
                map.Add(new StepTargets { stepId = kv.Key, targets = kv.Value });
        }
    }
}
