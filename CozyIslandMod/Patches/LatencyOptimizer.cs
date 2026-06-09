using System.Reflection;
using HarmonyLib;
using MelonLoader;
using Mirror;
using UnityEngine;

namespace CozyIslandMod.Patches
{
    /// <summary>
    /// 延迟优化模块 — 提高同步频率、禁用延迟弹窗、优化存档
    /// </summary>
    public class LatencyOptimizer
    {
        private readonly MelonLogger.Instance _log;

        // --- 配置项 ---
        private static MelonPreferences_Entry<float> _syncInterval;
        private static MelonPreferences_Entry<float> _maxSyncInterval;
        private static MelonPreferences_Entry<bool> _disableLagPopup;
        private static MelonPreferences_Entry<float> _badPingThreshold;
        private static MelonPreferences_Entry<bool> _disableAutoSaveNotify;

        public LatencyOptimizer(MelonLogger.Instance log)
        {
            _log = log;
            var cat = MelonPreferences.GetCategory("Latency");

            _syncInterval = cat.CreateEntry("SyncInterval", 0.016f,
                "状态同步间隔(秒)", "越小越流畅，建议 0.016 (60fps) 或 0.033 (30fps)");
            _maxSyncInterval = cat.CreateEntry("MaxSyncInterval", 0.5f,
                "强制同步间隔(秒)", "客户端断连超过此时间强制全量同步");
            _disableLagPopup = cat.CreateEntry("DisableLagPopup", true,
                "禁用延迟过高提示", "不再弹出\"网络延迟\"红色警告");
            _badPingThreshold = cat.CreateEntry("BadPingThreshold", 500f,
                "视为高延迟的阈值(ms)", "超过此值才判定为卡顿，默认 500ms");
            _disableAutoSaveNotify = cat.CreateEntry("DisableAutoSaveNotify", true,
                "禁用自动存档通知", "跳过\"自动存档成功OwO\"提示");
        }

        public void ApplyPatches(HarmonyLib.Harmony harmony)
        {
            // 同步间隔由 Main.cs OnUpdate 延迟初始化设置，避免继承 Awake 的警告

            // 1. 修改 NetworkDelayMonitor — 跳过延迟提示
            harmony.Patch(AccessTools.Method(typeof(NetworkDelayMonitor), "Update"),
                prefix: new HarmonyMethod(typeof(LatencyOptimizer),
                    nameof(Prefix_NetworkDelay_Update)));

            _log.Msg("[延迟] 补丁加载完成 (同步间隔由反射初始化)");
        }

        // --- Harmony 补丁 ---

        // NetworkDelayMonitor.Update: 跳过延迟提示
        public static bool Prefix_NetworkDelay_Update(NetworkDelayMonitor __instance)
        {
            if (!_disableLagPopup.Value)
                return true;

            // 标记为已提示过，阻止红色警告 UI 弹出
            var hintField = AccessTools.Field(typeof(NetworkDelayMonitor), "hasShownHint");
            hintField?.SetValue(__instance, true);

            // 仍然显示延迟数值，但不弹警告
            var monitorObjField = AccessTools.Field(typeof(NetworkDelayMonitor), "monitorObject");
            var monitorObj = monitorObjField?.GetValue(__instance) as GameObject;
            if (monitorObj != null)
            {
                var textMesh = monitorObj.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                if (textMesh != null)
                {
                    int ping = (int)(NetworkTime.rtt * 1000.0);
                    string color = ping < 100 ? "green" : (ping < _badPingThreshold.Value ? "yellow" : "red");
                    textMesh.SetText($"<color={color}>网络延迟: {ping}ms</color>", true);
                }

                // 将网络延迟 UI 移到右上角，避免与 FPS 重叠
                var rt = monitorObj.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(1f, 1f);
                    rt.anchorMax = new Vector2(1f, 1f);
                    rt.pivot = new Vector2(1f, 1f);
                    rt.anchoredPosition = new Vector2(-10f, -10f);
                }
            }
            return false; // 跳过原始 Update，不再检查高延迟弹窗
        }
    }
}
