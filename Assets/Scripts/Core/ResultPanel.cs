using UnityEngine;
using UnityEngine.UI;

namespace VRTraining
{
    /// <summary>
    /// 结算面板：完成率、耗时、违规明细、评级 + 重新开始按钮。
    /// 训练结束时自动显示；用 CanvasGroup 淡入淡出，所以面板物体始终 active，
    /// 挂在面板本身或 Canvas 上都行（不会再出现「自己把自己关掉、收不到事件」的坑）。
    /// 键盘 R 也可以重开，录屏时不用去找按钮。
    /// </summary>
    public class ResultPanel : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] private TrainingSession session;

        [Header("UI")]
        [Tooltip("留空 = 用本物体作为面板根。指向子 Panel 时也能正确显隐")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text titleLabel;
        [SerializeField] private Text scoreLabel;
        [SerializeField] private Text ratingLabel;
        [SerializeField] private Text durationLabel;
        [SerializeField] private Text violationListLabel;
        [SerializeField] private Button restartButton;

        [Header("选项")]
        [Tooltip("训练结束后自动弹出面板")]
        [SerializeField] private bool showOnFinished = true;

        [Tooltip("允许按 R 键重新开始")]
        [SerializeField] private bool enableKeyboardRestart = true;

        private CanvasGroup group;
        private bool visible;

        private void Awake()
        {
            if (session == null) session = FindObjectOfType<TrainingSession>();
            if (restartButton != null) restartButton.onClick.AddListener(OnRestartClicked);

            var target = panelRoot != null ? panelRoot : gameObject;

            group = target.GetComponent<CanvasGroup>();
            if (group == null) group = target.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            visible = false;

            if (panelRoot != null && panelRoot != gameObject)
            {
                // 面板做成独立物体时，确保它是 active，只靠 alpha 控制显隐
                panelRoot.SetActive(true);
            }
        }

        private void OnEnable()
        {
            if (session == null) return;
            session.Finished += OnFinished;
            session.Started += OnStarted;
        }

        private void OnDisable()
        {
            if (session == null) return;
            session.Finished -= OnFinished;
            session.Started -= OnStarted;
        }

        private void Update()
        {
            if (enableKeyboardRestart && visible && Input.GetKeyDown(KeyCode.R))
                OnRestartClicked();
        }

        private void OnStarted(TrainingSession s)
        {
            Hide();
        }

        private void OnFinished(TrainingReport report)
        {
            if (report == null) return;
            Apply(report);
            if (showOnFinished) Show();
        }

        /// <summary>把结算数据填进 UI，public 便于外部（Editor 预览、录屏）直接调用</summary>
        public void Apply(TrainingReport report)
        {
            if (titleLabel != null)
                titleLabel.text = $"{report.procedureTitle} · 训练结算";

            if (scoreLabel != null)
            {
                scoreLabel.text = $"{report.finalScore} 分";
                scoreLabel.color = report.passed
                    ? new Color(0.55f, 0.92f, 0.60f)
                    : new Color(1f, 0.45f, 0.40f);
            }

            if (ratingLabel != null)
            {
                ratingLabel.text = report.rating;
                ratingLabel.color = scoreLabel != null ? scoreLabel.color : Color.white;
            }

            if (durationLabel != null)
                durationLabel.text =
                    $"用时 {report.DurationText}　违规 {report.violations.Count} 次　" +
                    $"违规扣分 -{report.violationPenalty}　超时扣分 -{report.timePenalty}";

            if (violationListLabel != null)
                violationListLabel.text = report.BuildViolationText();
        }

        public void Show()
        {
            visible = true;
            if (group == null) return;
            group.alpha = 1f;
            group.blocksRaycasts = true;
            group.interactable = true;
        }

        public void Hide()
        {
            visible = false;
            if (group == null) return;
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        private void OnRestartClicked()
        {
            Hide();
            if (session != null) session.Restart();
        }
    }
}
