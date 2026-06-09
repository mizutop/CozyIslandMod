using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace CozyIslandMod.Patches
{
    /// <summary>
    /// 体验优化模块 — 交互距离、自动存档通知、UI 增强等
    /// </summary>
    public class ExperienceEnhancer
    {
        private readonly MelonLogger.Instance _log;

        // --- 配置 ---
        private static MelonPreferences_Entry<float> _raycastDistance;
        private static MelonPreferences_Entry<bool> _hideAutoSaveNotify;
        private static MelonPreferences_Entry<bool> _showFPS;
        private static MelonPreferences_Entry<bool> _hideNetworkHintUI;

        public ExperienceEnhancer(MelonLogger.Instance log)
        {
            _log = log;
            var cat = MelonPreferences.GetCategory("Experience");

            _raycastDistance = cat.CreateEntry("RaycastDistance", 100f,
                "交互射线距离", "默认较短，改成 100 可长距离交互");
            _hideAutoSaveNotify = cat.CreateEntry("HideAutoSaveNotify", true,
                "隐藏自动存档提示", "不再显示\"自动存档成功OwO\"");
            _showFPS = cat.CreateEntry("ShowFPS", false,
                "显示 FPS", "在屏幕左上角显示帧率");
            _hideNetworkHintUI = cat.CreateEntry("HideNetworkHintUI", true,
                "隐藏网络提示UI", "不显示\"网络连接不佳\"等提示");
        }

        public void ApplyPatches(HarmonyLib.Harmony harmony)
        {
            // 1. ScreenRaycast.maxDistance: 加长交互射线
            harmony.Patch(AccessTools.Method(typeof(ScreenRaycast), "Awake"),
                postfix: new HarmonyMethod(typeof(ExperienceEnhancer),
                    nameof(Postfix_ScreenRaycast_Awake)));

            // 2. 隐藏自动存档通知: 补丁 EasyNotification.ShowNotification
            if (_hideAutoSaveNotify.Value)
            {
                harmony.Patch(AccessTools.Method(typeof(EasyNotification), "ShowNotification",
                        new[] { typeof(string) }),
                    prefix: new HarmonyMethod(typeof(ExperienceEnhancer),
                        nameof(Prefix_ShowNotification)));
            }

            // 3. 隐藏网络提示UI: 修改 CozyConnectionMgr 的 SetNetworkHintUIActive
            if (_hideNetworkHintUI.Value)
            {
                harmony.Patch(AccessTools.Method(typeof(CozyConnectionMgr), "SetNetworkHintUIActive"),
                    prefix: new HarmonyMethod(typeof(ExperienceEnhancer),
                        nameof(Prefix_SetNetworkHintUIActive)));
            }

            _log.Msg("[体验] 补丁加载完成");
        }

        // --- Harmony 补丁 ---

        // ScreenRaycast.Awake: 设置射线距离
        public static void Postfix_ScreenRaycast_Awake(ScreenRaycast __instance)
        {
            __instance.maxDistance = _raycastDistance.Value;
        }

        // EasyNotification.ShowNotification: 过滤自动存档提示
        public static bool Prefix_ShowNotification(string message)
        {
            if (_hideAutoSaveNotify.Value &&
                (message.Contains("自动存档") || message.Contains("存档成功") || message.Contains("存档失败")))
            {
                return false; // 跳过
            }
            return true;
        }

        // CozyConnectionMgr.SetNetworkHintUIActive: 直接跳过
        public static bool Prefix_SetNetworkHintUIActive(bool isActive)
        {
            if (_hideNetworkHintUI.Value)
                return false; // 跳过所有网络提示
            return true;
        }

        // FPS 显示 (通过 GUI 直接渲染，左上角)
        public static void OnGUI()
        {
            if (!_showFPS.Value) return;

            float fps = 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f);
            string color = fps >= 60f ? "green" : (fps >= 30f ? "yellow" : "red");
            GUI.Label(new Rect(10, 10, 150, 30),
                $"<color={color}>FPS: {fps:F1}</color>");
        }
    }
}
