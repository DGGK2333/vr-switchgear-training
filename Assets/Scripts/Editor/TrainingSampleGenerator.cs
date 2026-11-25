using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace VRTraining.EditorTools
{
    /// <summary>
    /// 一键生成示例资产：5 条违规 + 6 个步骤 + 1 套流程。
    /// 生成位置：Assets/TrainingData/Sample
    /// 目的：省掉手点 12 次 CreateAssetMenu 的时间，生成后按需改名/改分。
    /// </summary>
    public static class TrainingSampleGenerator
    {
        private const string Root = "Assets/TrainingData";
        private const string SampleDir = Root + "/Sample";

        [MenuItem("VR Training/生成示例资产（配电柜 LOTO）", priority = 1)]
        public static void Generate()
        {
            EnsureFolder(Root);
            EnsureFolder(SampleDir);

            // ---------- 违规库 ----------
            var vPowerLive = CreateViolation("v_power_live", "带电操作",
                "未断开断路器即进行作业，存在触电风险。正确做法：先断开断路器并验电。", 100, true);
            var vNoLockout = CreateViolation("v_no_lockout", "未挂牌上锁",
                "作业前必须挂牌并上锁，防止他人误合闸。", 15, false);
            var vNoVerify = CreateViolation("v_no_verify", "未验电",
                "断电后必须使用验电笔逐点验电，确认无电后方可作业。", 10, false);
            var vWrongStep = CreateViolation("v_wrong_step", "操作顺序错误",
                "未按标准作业顺序执行，请按左侧步骤列表逐项完成。", 10, false);
            var vMissingCheck = CreateViolation("v_missing_check", "未核对设备编号",
                "作业前须核对设备编号与工单一致，防止误操作相邻柜体。", 5, false);

            // ---------- 步骤 ----------
            var s1 = CreateStep("step_01", "核对设备编号",
                "拿起工单，用射线点击柜门上的设备铭牌，核对编号与工单一致。",
                "已确认作业对象", false, false, vMissingCheck.violationId);
            s1.requiresWorkOrder = true;             // 不拿工单点铭牌 = 未核对设备编号
            EditorUtility.SetDirty(s1);

            var s2 = CreateStep("step_02", "断开断路器",
                "拉开柜内主断路器，确认指示灯熄灭。",
                "电源已断开", false, false, vWrongStep.violationId);

            var s3 = CreateStep("step_03", "挂牌上锁",
                "从工具架抓取「禁止合闸」挂牌挂到柜门挂钩，再把挂锁扣入锁孔。",
                "已挂牌上锁，他人无法误合闸", true, false, vWrongStep.violationId);

            var s4 = CreateStep("step_04", "逐点验电",
                "抓起验电笔，依次触碰 3 个测试点，确认全部无电。",
                "验电完成，确认无电", true, true, vNoLockout.violationId);
            s4.requiredVerifyPoints = 3;             // 三相逐点验电，三个点都要验
            EditorUtility.SetDirty(s4);

            var s5 = CreateStep("step_05", "设备检查与作业",
                "打开柜门，检查内部接线与元件状态，完成工单所列检查项。",
                "作业完成", true, true, vNoVerify.violationId);

            var s6 = CreateStep("step_06", "复电",
                "摘牌 → 解锁 → 合闸 → 确认指示灯恢复，向监护人汇报。",
                "已完成复电，作业结束", false, false, vWrongStep.violationId);

            // ---------- 流程 ----------
            var procedure = ScriptableObject.CreateInstance<TrainingProcedure>();
            procedure.procedureId = "procedure_loto_01";
            procedure.title = "配电柜停送电安全操作";
            procedure.objective = "在断电、挂牌上锁、验电三项安全措施完成后，完成设备检查并安全复电。";
            procedure.steps = new List<TrainingStep> { s1, s2, s3, s4, s5, s6 };
            procedure.parTimeSeconds = 180f;
            procedure.timePenaltyScore = 2;
            procedure.passScore = 60;

            AssetDatabase.CreateAsset(procedure, SampleDir + "/Procedure_配电柜停送电.asset");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = procedure;
            EditorGUIUtility.PingObject(procedure);
            Debug.Log($"[VRTraining] 示例资产已生成：{SampleDir}（5 条违规 / 6 个步骤 / 1 套流程）\n" +
                      "下一步：新建空物体 TrainingSystem，挂 TrainingSession，把 procedure 和 5 条违规拖进去。");
        }

        // ---------- 工具方法 ----------

        private static ViolationDefinition CreateViolation(string id, string name, string desc, int penalty, bool instantFail)
        {
            var v = ScriptableObject.CreateInstance<ViolationDefinition>();
            v.violationId = id;
            v.displayName = name;
            v.description = desc;
            v.penalty = penalty;
            v.instantFail = instantFail;
            AssetDatabase.CreateAsset(v, $"{SampleDir}/Violation_{name}.asset");
            return v;
        }

        private static TrainingStep CreateStep(string id, string name, string instruction, string hint,
            bool requiresPowerOff, bool requiresLockout, string missingPrereqViolationId)
        {
            var s = ScriptableObject.CreateInstance<TrainingStep>();
            s.stepId = id;
            s.displayName = name;
            s.instruction = instruction;
            s.completeHint = hint;
            s.requiresPowerOff = requiresPowerOff;
            s.requiresLockout = requiresLockout;
            s.missingPrereqViolationId = missingPrereqViolationId;
            AssetDatabase.CreateAsset(s, $"{SampleDir}/Step_{id}_{name}.asset");
            return s;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = System.IO.Path.GetFileName(path);

            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
