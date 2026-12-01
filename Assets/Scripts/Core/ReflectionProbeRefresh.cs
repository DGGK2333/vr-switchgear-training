using UnityEngine;

namespace VRTraining
{
    /// <summary>
    /// 实时反射探针的开机刷新：Realtime + ViaScripting 模式下 Unity 不会自己渲染，
    /// 需要显式 RenderProbe。开场渲染一次，随后每隔一段时间补一次，避免每帧开销。
    /// 静态物件都进了探针的包围盒，画面里是柜体/墙面的真实反射，不是死黑。
    /// </summary>
    [RequireComponent(typeof(ReflectionProbe))]
    public class ReflectionProbeRefresh : MonoBehaviour
    {
        [Tooltip("开场后多久再补刷一次（秒）。场景是静态的，刷一次够用，留一点冗余。")]
        [SerializeField] private float refreshInterval = 2.5f;

        [SerializeField] private int maxRefreshes = 4;

        private ReflectionProbe probe;
        private int done;

        private void Awake()
        {
            probe = GetComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        }

        private void Start()
        {
            Render();
            InvokeRepeating(nameof(Render), refreshInterval, refreshInterval);
        }

        private void Render()
        {
            if (probe == null) return;
            if (probe.RenderProbe() != -1) done++;
            if (done >= maxRefreshes) CancelInvoke(nameof(Render));
        }
    }
}
