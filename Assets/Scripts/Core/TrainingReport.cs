using System;
using System.Collections.Generic;
using System.Text;

namespace VRTraining
{
    /// <summary>一条违规记录（运行时流水）</summary>
    [Serializable]
    public class ViolationRecord
    {
        public string violationId;
        public string displayName;
        public string stepName;
        public int penalty;
        public bool instantFail;
        public float elapsed;      // 发生时刻（秒，从开始计时）

        public override string ToString()
        {
            return $"{(int)elapsed / 60:00}:{(int)elapsed % 60:00}  {displayName}（-{penalty}）";
        }
    }

    /// <summary>一次训练的结算结果</summary>
    public class TrainingReport
    {
        public string procedureTitle = "";
        public float durationSeconds;

        public int violationPenalty;
        public int timePenalty;
        public int finalScore;
        public bool passed;
        public string rating = "";

        public List<ViolationRecord> violations = new List<ViolationRecord>();

        public string DurationText
        {
            get
            {
                int total = (int)durationSeconds;
                return $"{total / 60:00}:{total % 60:00}";
            }
        }

        /// <summary>生成结算面板里的违规明细文本（可直接喂给 UI.Text）</summary>
        public string BuildViolationText()
        {
            if (violations.Count == 0) return "无违规记录，操作规范。";

            var sb = new StringBuilder();
            for (int i = 0; i < violations.Count; i++)
            {
                sb.Append(i + 1).Append(". ").Append(violations[i]).Append('\n');
            }
            return sb.ToString().TrimEnd('\n');
        }

        public override string ToString()
        {
            return $"{procedureTitle} | 用时 {DurationText} | 得分 {finalScore} | {rating} | 违规 {violations.Count} 次";
        }
    }
}
