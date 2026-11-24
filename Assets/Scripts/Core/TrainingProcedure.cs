using System.Collections.Generic;
using UnityEngine;

namespace VRTraining
{
    /// <summary>
    /// 一套完整作业流程。换设备（配电柜 → 减速机）只换这个资产，场景交互对象复用。
    /// </summary>
    [CreateAssetMenu(menuName = "VR Training/Procedure", fileName = "Procedure_00_New", order = 1)]
    public class TrainingProcedure : ScriptableObject
    {
        [Tooltip("唯一 ID")]
        public string procedureId = "procedure_00";

        [Tooltip("显示在结算面板标题上")]
        public string title = "配电柜停送电安全操作";

        [TextArea(2, 4)]
        [Tooltip("作业目标，开始界面可显示")]
        public string objective = "在断电、挂牌上锁、验电三项安全措施完成后，完成设备检查并安全复电。";

        [Tooltip("按顺序执行的步骤列表")]
        public List<TrainingStep> steps = new List<TrainingStep>();

        [Header("评分规则")]
        [Tooltip("标准作业时间（秒）。超过后开始扣分")]
        public float parTimeSeconds = 180f;

        [Tooltip("每超时 1 分钟扣多少分")]
        public int timePenaltyScore = 2;

        [Range(0, 100)]
        [Tooltip("及格分")]
        public int passScore = 60;
    }
}
