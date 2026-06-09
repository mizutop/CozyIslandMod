using System.Reflection;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace CozyIslandMod.Patches
{
    /// <summary>
    /// 无限属性模块 — 锁定体力不消耗、自动回满
    /// </summary>
    public class InfiniteStats
    {
        private readonly MelonLogger.Instance _log;

        private static MelonPreferences_Entry<bool> _infinitePower;
        private static MelonPreferences_Entry<bool> _autoRefillPower;

        // 缓存的反射字段
        private static FieldInfo _powerField;
        private static bool _fieldCached;

        public InfiniteStats(MelonLogger.Instance log)
        {
            _log = log;
            var cat = MelonPreferences.GetCategory("Infinite");
            if (cat == null)
            {
                cat = MelonPreferences.CreateCategory("Infinite", "无限属性");
                _infinitePower = cat.CreateEntry("InfinitePower", false,
                    "无限体力", "体力消耗时自动补满");
                _autoRefillPower = cat.CreateEntry("AutoRefillPower", false,
                    "自动回体力", "每秒自动回复体力到最大值");
            }

            // 缓存反射字段
            if (!_fieldCached)
            {
                _powerField = AccessTools.Field(typeof(PCDPlayerPowerComp), "power");
                _fieldCached = true;
            }
        }

        public void ApplyPatches(HarmonyLib.Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(PCDPlayerPowerComp), "ConsumePower"),
                prefix: new HarmonyMethod(typeof(InfiniteStats),
                    nameof(Prefix_ConsumePower)));

            harmony.Patch(AccessTools.Method(typeof(PCDPlayerPowerComp), "AddPower"),
                postfix: new HarmonyMethod(typeof(InfiniteStats),
                    nameof(Postfix_AddPower)));

            _log.Msg("[无限] 补丁加载完成");
        }

        // 消耗体力时跳过
        public static bool Prefix_ConsumePower(PCDPlayerPowerComp __instance, int value)
        {
            if (!_infinitePower.Value) return true;

            // 跳过消耗，通过后置补丁确保体力始终满值
            return false;
        }

        // 增加体力后置：始终设置为最大值
        public static void Postfix_AddPower(PCDPlayerPowerComp __instance)
        {
            if (!_infinitePower.Value) return;

            _powerField?.SetValue(__instance, __instance.maxPower);
        }

        // 每帧检查自动回满
        private static float _lastRefillTime;

        public static void OnUpdate()
        {
            if (!_autoRefillPower.Value) return;

            if (Time.time - _lastRefillTime < 1f) return;
            _lastRefillTime = Time.time;

            var player = PlayerIdentifier.Player;
            if (player == null) return;

            var powerComp = player.GetComponent<PCDPlayerPowerComp>();
            if (powerComp == null || powerComp.power >= powerComp.maxPower) return;

            _powerField?.SetValue(powerComp, powerComp.maxPower);
        }

        // --- GUI ---

        public static void DrawTab()
        {
            GUILayout.BeginVertical();

            bool inf = _infinitePower.Value;
            bool newInf = GUILayout.Toggle(inf, "无限体力 (消耗不掉)");
            if (newInf != inf)
            {
                _infinitePower.Value = newInf;
                MelonPreferences.Save();
            }

            bool refill = _autoRefillPower.Value;
            bool newRefill = GUILayout.Toggle(refill, "自动回复体力 (每秒回满)");
            if (newRefill != refill)
            {
                _autoRefillPower.Value = newRefill;
                MelonPreferences.Save();
            }

            GUILayout.Space(4f);
            var player = PlayerIdentifier.Player;
            if (player != null)
            {
                var powerComp = player.GetComponent<PCDPlayerPowerComp>();
                if (powerComp != null)
                    GUILayout.Label($"当前体力: {powerComp.power} / {powerComp.maxPower}", GUI.skin.label);
            }

            GUILayout.EndVertical();
        }
    }
}
