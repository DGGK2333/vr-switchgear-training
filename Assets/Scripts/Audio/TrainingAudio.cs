using System;
using System.Collections.Generic;
using UnityEngine;

namespace VRTraining
{
    /// <summary>音效点位。新增音效只在这里加一项，编辑器和运行时都从这份枚举取。</summary>
    public enum SfxCue
    {
        BreakerOff,     // 拉闸：闷响 + 金属咔哒 + 电弧
        BreakerOn,      // 合闸：金属咔哒，无闷响
        DoorOpen,       // 柜门铰链吱呀
        DoorClose,      // 关门 + 门锁咔哒
        TagHang,        // 挂牌入钩：金属碰响
        TagTake,        // 摘牌
        VerifyBeep,     // 万用表验电蜂鸣
        StepComplete,   // 步骤完成提示音
        Violation,      // 违规提示
        Fail,           // 严重违规警报
        Click,          // 通用按钮点击
        Restart,        // 重新开始
        Finish,         // 训练结束
        Ambient         // 车间底噪（循环）
    }

    /// <summary>
    /// 音频导演：唯一一个订阅 TrainingSession 事件、按点位播放音效的组件。
    ///
    /// 设计要点：
    /// - 交互组件不持有 clip 引用，只调 <see cref="Play"/>，换音效不用碰代码。
    /// - 固定大小 AudioSource 池，不做 Instantiate / Destroy，VR 里不掉帧。
    /// - 事件音用 3D（spatialBlend），流程提示音混一点 2D，戴着头显也听得清。
    /// - 组件缺失时 Play() 静默返回，不会把 demo 拖崩。
    /// </summary>
    public class TrainingAudio : MonoBehaviour
    {
        [Serializable]
        public class ClipEntry
        {
            public SfxCue cue;
            public AudioClip clip;
            [Range(0f, 2f)] public float volume = 1f;
            [Tooltip("0 = 纯 2D（始终等响），1 = 纯 3D（按距离衰减）")]
            [Range(0f, 1f)] public float spatialBlend = 0.85f;
        }

        [Header("引用")]
        [SerializeField] private TrainingSession session;

        [Tooltip("声音的空间原点（一般是柜体）。3D 音效没有有效位置时退回到这里")]
        [SerializeField] private Transform spatialAnchor;

        [Header("音效表")]
        [SerializeField] private List<ClipEntry> bank = new List<ClipEntry>();

        [Header("混音")]
        [Range(0f, 1f)] [SerializeField] private float masterVolume = 0.85f;
        [Range(0f, 1f)] [SerializeField] private float ambientVolume = 0.55f;
        [SerializeField] private int poolSize = 8;

        public static TrainingAudio Instance { get; private set; }

        private AudioSource[] pool;
        private int next;
        private AudioSource ambient;

        private void Awake()
        {
            Instance = this;
            if (session == null) session = FindObjectOfType<TrainingSession>();
            if (spatialAnchor == null)
            {
                var cabinet = GameObject.Find("DistributionCabinet");
                if (cabinet != null) spatialAnchor = cabinet.transform;
            }

            pool = new AudioSource[Mathf.Max(2, poolSize)];
            for (int i = 0; i < pool.Length; i++)
            {
                var go = new GameObject($"SFX_{i}");
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = 0.4f;
                src.maxDistance = 12f;
                src.dopplerLevel = 0f;
                src.spread = 25f;
                pool[i] = src;
            }
        }

        private void Start()
        {
            StartAmbient();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            if (session == null) return;
            session.Started += OnStarted;
            session.PowerChanged += OnPowerChanged;
            session.LockoutChanged += OnLockoutChanged;
            session.StepCompleted += OnStepCompleted;
            session.ViolationRaised += OnViolationRaised;
            session.VerifiedPointsChanged += OnVerifiedPointsChanged;
            session.Finished += OnFinished;
        }

        private void OnDisable()
        {
            if (session == null) return;
            session.Started -= OnStarted;
            session.PowerChanged -= OnPowerChanged;
            session.LockoutChanged -= OnLockoutChanged;
            session.StepCompleted -= OnStepCompleted;
            session.ViolationRaised -= OnViolationRaised;
            session.VerifiedPointsChanged -= OnVerifiedPointsChanged;
            session.Finished -= OnFinished;
        }

        // ==================== 事件 → 音效 ====================

        private void OnStarted(TrainingSession s)
        {
            Play(SfxCue.Restart, Anchor(), 0.55f);
        }

        private void OnPowerChanged(bool powerOff)
        {
            Play(powerOff ? SfxCue.BreakerOff : SfxCue.BreakerOn, Anchor(), 1f);
            XRHaptics.PulseHands(powerOff ? 0.55f : 0.35f, 0.09f);
        }

        private void OnLockoutChanged(bool locked)
        {
            Play(locked ? SfxCue.TagHang : SfxCue.TagTake, Anchor(), 0.9f);
            XRHaptics.PulseHands(0.30f, 0.05f);
        }

        private void OnStepCompleted(TrainingStep step, int index)
        {
            Play(SfxCue.StepComplete, Anchor(), 0.75f);
        }

        private void OnVerifiedPointsChanged(int done, int total)
        {
            Play(SfxCue.VerifyBeep, Anchor(), 0.85f);
        }

        private void OnViolationRaised(ViolationDefinition def, TrainingStep step)
        {
            Play(def != null && def.instantFail ? SfxCue.Fail : SfxCue.Violation, Anchor(), 1f);
            if (def != null && def.instantFail) XRHaptics.PulseHands(0.8f, 0.35f);
        }

        private void OnFinished(TrainingReport report)
        {
            Play(SfxCue.Finish, Anchor(), 0.8f);
        }

        // ==================== 播放 ====================

        /// <summary>全局播放入口。交互组件、门、按钮都走这里。</summary>
        public static void Play(SfxCue cue, Vector3 position, float volumeScale = 1f)
        {
            if (Instance != null) Instance.PlayInternal(cue, position, volumeScale);
        }

        public static void Play(SfxCue cue, float volumeScale = 1f)
        {
            if (Instance != null) Instance.PlayInternal(cue, Instance.Anchor(), volumeScale);
        }

        private Vector3 Anchor()
        {
            return spatialAnchor != null ? spatialAnchor.position : transform.position;
        }

        private void PlayInternal(SfxCue cue, Vector3 position, float volumeScale)
        {
            var entry = Find(cue);
            if (entry == null || entry.clip == null || pool == null) return;

            var src = pool[next];
            next = (next + 1) % pool.Length;

            src.transform.position = position;
            src.spatialBlend = entry.spatialBlend;
            src.pitch = 1f;
            src.PlayOneShot(entry.clip, Mathf.Clamp01(entry.volume * masterVolume * volumeScale));
        }

        private ClipEntry Find(SfxCue cue)
        {
            for (int i = 0; i < bank.Count; i++)
                if (bank[i] != null && bank[i].cue == cue && bank[i].clip != null) return bank[i];
            return null;
        }

        private void StartAmbient()
        {
            var entry = Find(SfxCue.Ambient);
            if (entry == null || entry.clip == null) return;

            var go = new GameObject("AmbientHum");
            go.transform.SetParent(transform, false);
            go.transform.position = Anchor();

            ambient = go.AddComponent<AudioSource>();
            ambient.clip = entry.clip;
            ambient.loop = true;
            ambient.playOnAwake = false;
            ambient.spatialBlend = 0.15f;          // 底噪以 2D 为主，任何角度都在
            ambient.volume = Mathf.Clamp01(ambientVolume * masterVolume);
            ambient.dopplerLevel = 0f;
            ambient.Play();
        }

        /// <summary>运行时可调总音量（录屏/演示用）</summary>
        public void SetMasterVolume(float v)
        {
            masterVolume = Mathf.Clamp01(v);
            if (ambient != null) ambient.volume = Mathf.Clamp01(ambientVolume * masterVolume);
        }

        /// <summary>装配用（Editor 构建脚本调用）</summary>
        public void Configure(TrainingSession s, Transform anchor, IDictionary<SfxCue, AudioClip> clips,
            float master = 0.85f, float ambientLevel = 0.55f)
        {
            session = s;
            spatialAnchor = anchor;
            masterVolume = master;
            ambientVolume = ambientLevel;

            bank.Clear();
            if (clips == null) return;

            foreach (var kv in clips)
            {
                if (kv.Value == null) continue;
                bank.Add(new ClipEntry
                {
                    cue = kv.Key,
                    clip = kv.Value,
                    // 流程提示音混 2D 一点，事件音走 3D
                    spatialBlend = IsNotification(kv.Key) ? 0.25f : 0.9f,
                    volume = kv.Key == SfxCue.Ambient ? 1f : 1f
                });
            }
        }

        private static bool IsNotification(SfxCue cue)
        {
            switch (cue)
            {
                case SfxCue.StepComplete:
                case SfxCue.VerifyBeep:
                case SfxCue.Violation:
                case SfxCue.Fail:
                case SfxCue.Finish:
                case SfxCue.Restart:
                case SfxCue.Ambient:
                    return true;
                default:
                    return false;
            }
        }
    }
}
