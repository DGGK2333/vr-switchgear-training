using System.Collections;
using System.Text;
using UnityEngine;

namespace VRTraining.Tests
{
    /// <summary>
    /// 无头显自检：按标准顺序走完 6 步，再故意带电操作验证即时判死。
    /// 由 MCP / 编辑器脚本临时挂上运行，结果以 [TEST] 前缀打到 Console。
    /// </summary>
    public class DemoWalkthrough : MonoBehaviour
    {
        public int passed;
        public int failed;
        public TrainingReport lastReport;

        private TrainingSession session;
        private readonly StringBuilder log = new StringBuilder();
        private Vector3 homeTagPos;
        private Vector3 homeOrderPos;
        private Quaternion closedDoorRot;

        private IEnumerator Start()
        {
            session = FindObjectOfType<TrainingSession>();
            if (session == null)
            {
                Debug.LogError("[TEST] 场景里没有 TrainingSession");
                yield break;
            }

            // 记录初始现场（用于复位断言）
            var tagGo = GameObject.Find("SafetyTag");
            homeTagPos = tagGo != null ? tagGo.transform.position : Vector3.zero;
            var orderGo = GameObject.Find("WorkOrder");
            homeOrderPos = orderGo != null ? orderGo.transform.position : Vector3.zero;
            var pivotGo = GameObject.Find("DoorPivot");
            closedDoorRot = pivotGo != null ? pivotGo.transform.localRotation : Quaternion.identity;

            session.Finished += OnFinished;
            yield return new WaitForSeconds(0.4f);

            Check("autoStart 已开始训练", session.IsRunning);
            Check("起始步骤 = step_01", session.CurrentStep != null && session.CurrentStep.stepId == "step_01");

            // 1 核对编号：空手点铭牌 → 未核对设备编号
            Fire("NamePlate");
            yield return new WaitForSeconds(0.1f);
            Check("没拿工单点铭牌不推进", Idx() == 0);
            Check("没拿工单记 1 次违规", session.ViolationCount == 1);

            Fire("NamePlate");
            yield return new WaitForSeconds(0.1f);
            Check("1.2 秒内重复误触只记一次", session.ViolationCount == 1);

            Fire("WorkOrder");
            yield return new WaitForSeconds(0.1f);
            Check("工单已拿起", session.IsWorkOrderHeld);

            Fire("NamePlate");
            yield return new WaitForSeconds(0.1f);
            Check("拿工单后点铭牌进入 step_02", Idx() == 1);
            yield return new WaitForSeconds(0.3f);
            Check("进入 step_02 柜门自动打开",
                Quaternion.Angle(GameObject.Find("DoorPivot").transform.localRotation, Quaternion.identity) > 90f);

            // 顺序错误：未断电就挂牌（此时还停在 step_02，插入挂牌应记违规且不推进）
            Socket(true);
            yield return new WaitForSeconds(0.1f);
            Check("未断电挂牌不推进步骤", Idx() == 1);
            Check("未断电挂牌再记 1 次违规（累计 2）", session.ViolationCount == 2);
            Check("插槽插入后状态为上锁", session.IsLockedOut);

            // 摘牌 → 解锁
            Socket(false);
            yield return new WaitForSeconds(0.1f);
            Check("摘牌后解锁", !session.IsLockedOut);

            // 2 断电
            Fire("Breaker_Lever");
            yield return new WaitForSeconds(0.1f);
            Check("拉杆后断电", session.IsPowerOff);
            Check("断电完成 step_02", Idx() == 2);

            // 3 挂牌上锁（这次顺序正确）
            Socket(true);
            yield return new WaitForSeconds(0.1f);
            Check("挂牌完成 step_03", Idx() == 3);

            // 4 三相逐点验电
            Fire("TestPoint_1");
            yield return new WaitForSeconds(0.1f);
            Check("验 1 点不推进", Idx() == 3);
            Fire("TestPoint_1");
            yield return new WaitForSeconds(0.1f);
            Check("重复验同一点不重复计数", Idx() == 3);
            Fire("TestPoint_2");
            yield return new WaitForSeconds(0.1f);
            Check("验 2 点不推进", Idx() == 3);
            Fire("TestPoint_3");
            yield return new WaitForSeconds(0.1f);
            Check("验满 3 点完成 step_04", Idx() == 4);

            // 5 检查作业
            Fire("InspectionTarget");
            yield return new WaitForSeconds(0.1f);
            Check("检查作业完成 step_05", Idx() == 5);

            // 6 复电
            Fire("RecloseButton");
            yield return new WaitForSeconds(0.2f);
            Check("复电后训练结束", !session.IsRunning);
            Check("结算报告已产生", lastReport != null);
            Check("违规扣分累计 15（-5 未核对 + -10 顺序错误）", lastReport != null && lastReport.violationPenalty == 15);
            Check("分数 = 100 - 违规扣分 - 超时扣分",
                lastReport != null &&
                lastReport.finalScore == Mathf.Max(0, 100 - lastReport.violationPenalty - lastReport.timePenalty));
            Check("评级与及格线一致", lastReport != null && lastReport.passed == (lastReport.finalScore >= 60));
            Check("结算面板已弹出", PanelAlpha() > 0.9f);

            // 重开 → 现场应复位 → 带电操作即时判死
            var rayForSelect = GameObject.Find("Right Controller").GetComponent<UnityEngine.XR.Interaction.Toolkit.XRRayInteractor>();
            var tagGrab = GameObject.Find("SafetyTag").GetComponent<UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable>();
            rayForSelect.interactionManager.SelectEnter(
                (UnityEngine.XR.Interaction.Toolkit.IXRSelectInteractor)rayForSelect,
                (UnityEngine.XR.Interaction.Toolkit.IXRSelectInteractable)tagGrab);
            yield return new WaitForSeconds(0.1f);
            Check("模拟上一局手里还抓着挂牌", rayForSelect.hasSelection);

            session.Restart();
            yield return new WaitForSeconds(0.3f);
            Check("重开后回到 step_01", session.IsRunning && Idx() == 0);
            Check("重开后已释放所有选中", !rayForSelect.hasSelection);
            Check("重开后没有误记违规", session.ViolationCount == 0);

            var tagNow = GameObject.Find("SafetyTag").transform;
            Check("重开后挂牌回到工具架", Vector3.Distance(tagNow.position, homeTagPos) < 0.15f);
            Check("重开后工单回到工具架",
                Vector3.Distance(GameObject.Find("WorkOrder").transform.position, homeOrderPos) < 0.15f);
            Check("重开后工单持有状态已清空", !session.IsWorkOrderHeld);
            // 门的闭合姿态就是场景里的初始姿态（identity）
            Check("重开后柜门已关闭",
                Quaternion.Angle(GameObject.Find("DoorPivot").transform.localRotation, Quaternion.identity) < 3f);
            Check("重开后插槽已清空",
                GameObject.Find("TagHook").GetComponent<UnityEngine.XR.Interaction.Toolkit.XRSocketInteractor>()
                    .interactablesSelected.Count == 0);

            // 用户实测到的场景：牌子真插在挂钩里（插槽自己选中），然后重开
            yield return new WaitForSeconds(0.7f);   // 等复位压位窗口结束，否则测试自己放上去的牌子会被拽回货架
            var hookGo = GameObject.Find("TagHook");
            var socketReal = hookGo.GetComponent<UnityEngine.XR.Interaction.Toolkit.XRSocketInteractor>();
            GameObject.Find("SafetyTag").transform.position = hookGo.transform.position + hookGo.transform.forward * 0.01f;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(0.5f);
            Check("牌子被插槽吸住", socketReal.interactablesSelected.Count > 0);

            session.Restart();
            yield return new WaitForSeconds(0.4f);
            Check("重开后插槽已踢空", socketReal.interactablesSelected.Count == 0);
            Check("重开后挂牌不在挂钩上",
                Vector3.Distance(GameObject.Find("SafetyTag").transform.position, hookGo.transform.position) > 0.3f);
            Check("重开后没有因插槽误记 -10", session.ViolationCount == 0);
            Check("重开后挂牌仍在工具架",
                Vector3.Distance(GameObject.Find("SafetyTag").transform.position, homeTagPos) < 0.2f);

            Fire("Busbar_1");
            yield return new WaitForSeconds(0.2f);
            Check("带电触碰铜排 → 立即结束", !session.IsRunning);
            Check("带电操作记为严重违规", lastReport != null && lastReport.rating == "不合格（严重违规）");

            session.Finished -= OnFinished;

            var head = $"===== WALKTHROUGH  pass={passed} fail={failed} =====";
            if (failed == 0) Debug.Log(head + "\n" + log);
            else Debug.LogError(head + "\n" + log);
        }

        private int Idx()
        {
            var f = typeof(TrainingSession).GetProperty("CurrentIndex");
            return (int)f.GetValue(session, null);
        }

        private float PanelAlpha()
        {
            var p = GameObject.Find("Panel");
            var g = p != null ? p.GetComponent<CanvasGroup>() : null;
            return g != null ? g.alpha : 0f;
        }

        private void Fire(string name)
        {
            var go = GameObject.Find(name);
            var act = go != null ? go.GetComponent<XRSelectAction>() : null;
            if (act == null)
            {
                Fail($"找不到 {name} 的 XRSelectAction");
                return;
            }
            act.SimulateSelect();
        }

        private void Socket(bool enter)
        {
            var hook = GameObject.Find("TagHook");
            var sock = hook != null ? hook.GetComponent<XRSocketAction>() : null;
            if (sock == null)
            {
                Fail("找不到 TagHook 的 XRSocketAction");
                return;
            }

            if (enter) sock.SimulateEnter(GameObject.Find("SafetyTag"));
            else sock.SimulateExit();
        }

        private void OnFinished(TrainingReport report) => lastReport = report;

        private void Check(string label, bool ok)
        {
            if (ok) passed++;
            else failed++;
            log.Append(ok ? "  PASS  " : "  FAIL  ").Append(label).AppendLine();
            if (ok) Debug.Log($"[TEST] PASS {label}");
            else Debug.LogWarning($"[TEST] FAIL {label}");
        }

        private void Fail(string msg) => Check(msg, false);
    }
}
