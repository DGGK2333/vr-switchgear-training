using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace VRTraining.EditorTools
{
    /// <summary>
    /// 资产校验：在 Project 窗口选中一个 TrainingProcedure，执行菜单命令。
    /// 上线前跑一遍，能挡掉绝大部分「配置写错导致流程卡死」的低级问题。
    /// </summary>
    public static class TrainingProcedureValidator
    {
        [MenuItem("VR Training/校验选中的 Procedure", priority = 2)]
        public static void ValidateSelected()
        {
            var procedure = Selection.activeObject as TrainingProcedure;
            if (procedure == null)
            {
                EditorUtility.DisplayDialog("VR Training", "请先在 Project 窗口选中一个 TrainingProcedure 资产。", "好");
                return;
            }

            var errors = new List<string>();
            var warnings = new List<string>();

            if (procedure.steps == null || procedure.steps.Count == 0)
                errors.Add("步骤列表为空。");

            var seen = new HashSet<string>();
            for (int i = 0; i < procedure.steps.Count; i++)
            {
                var step = procedure.steps[i];
                string where = $"第 {i + 1} 步";

                if (step == null)
                {
                    errors.Add($"{where}：引用为空（Missing）。");
                    continue;
                }

                where = $"第 {i + 1} 步（{step.name}）";

                if (string.IsNullOrWhiteSpace(step.stepId))
                    errors.Add($"{where}：stepId 为空。");
                else if (!seen.Add(step.stepId))
                    errors.Add($"{where}：stepId 重复「{step.stepId}」。");

                if (string.IsNullOrWhiteSpace(step.displayName))
                    warnings.Add($"{where}：displayName 为空，HUD 会显示空白。");

                if (string.IsNullOrWhiteSpace(step.instruction))
                    warnings.Add($"{where}：instruction 为空，学员看不到指引。");

                if ((step.requiresPowerOff || step.requiresLockout) &&
                    string.IsNullOrWhiteSpace(step.missingPrereqViolationId))
                    warnings.Add($"{where}：有前置条件但没配缺失违规 ID，违规不会被记录。");
            }

            if (procedure.parTimeSeconds <= 0f)
                warnings.Add("parTimeSeconds <= 0，超时扣分不会生效。");

            if (procedure.passScore <= 0 || procedure.passScore > 100)
                warnings.Add("passScore 建议在 1-100 之间。");

            string message = BuildMessage(procedure, errors, warnings);
            if (errors.Count > 0)
            {
                Debug.LogError("[VRTraining] 校验未通过：\n" + message);
                EditorUtility.DisplayDialog("校验未通过", message, "好");
            }
            else if (warnings.Count > 0)
            {
                Debug.LogWarning("[VRTraining] 校验通过（有警告）：\n" + message);
                EditorUtility.DisplayDialog("校验通过（有警告）", message, "好");
            }
            else
            {
                Debug.Log("[VRTraining] 校验通过：\n" + message);
                EditorUtility.DisplayDialog("校验通过", message, "好");
            }
        }

        private static string BuildMessage(TrainingProcedure p, List<string> errors, List<string> warnings)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("流程：").Append(p.title)
              .Append("\n步骤数：").Append(p.steps != null ? p.steps.Count : 0)
              .Append("　标准时长：").Append(p.parTimeSeconds).Append(" 秒")
              .Append("　及格分：").Append(p.passScore).Append('\n');

            if (errors.Count > 0)
            {
                sb.Append("\n【错误】\n");
                foreach (var e in errors) sb.Append("· ").Append(e).Append('\n');
            }

            if (warnings.Count > 0)
            {
                sb.Append("\n【警告】\n");
                foreach (var w in warnings) sb.Append("· ").Append(w).Append('\n');
            }

            return sb.ToString();
        }
    }
}
