using System.Reflection;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace CozyIslandMod.Patches
{
    /// <summary>
    /// 加速采集模块 — 一次攻击破坏矿/食材
    /// </summary>
    public class FastMining
    {
        private readonly MelonLogger.Instance _log;

        private static MelonPreferences_Entry<bool> _oneHitMine;
        private static MelonPreferences_Entry<bool> _oneHitIngredient;
        private static MelonPreferences_Entry<float> _damageMultiplier;

        private static FieldInfo _damagableMaxHpField;
        private static FieldInfo _damagableHpField;

        public FastMining(MelonLogger.Instance log)
        {
            _log = log;
            var cat = MelonPreferences.GetCategory("Mining");
            if (cat == null)
            {
                cat = MelonPreferences.CreateCategory("Mining", "采集加速");
                _oneHitMine = cat.CreateEntry("OneHitMine", false,
                    "一击挖矿", "一次攻击即可挖掉矿石");
                _oneHitIngredient = cat.CreateEntry("OneHitIngredient", false,
                    "一击切菜", "一次攻击即可切好食材");
                _damageMultiplier = cat.CreateEntry("DamageMultiplier", 1f,
                    "伤害倍率", "对所有可破坏物体的伤害倍率");
            }

            // 缓存 FieldInfo
            _damagableMaxHpField = AccessTools.Field(typeof(Damagable), "maxHp");
            _damagableHpField = AccessTools.Field(typeof(Damagable), "hp");
        }

        public void ApplyPatches(HarmonyLib.Harmony harmony)
        {
            // 拦截所有 Damagable 的 HandleDamage
            harmony.Patch(AccessTools.Method(typeof(Damagable), "HandleDamage", new[] { typeof(DamageInfo) }),
                prefix: new HarmonyMethod(typeof(FastMining),
                    nameof(Prefix_HandleDamage)));

            _log.Msg("[采集] 补丁加载完成");
        }

        // HandleDamage 前缀：修改伤害值或直接秒杀
        public static void Prefix_HandleDamage(Damagable __instance, DamageInfo info)
        {
            if (__instance == null) return;

            // 伤害倍率
            if (_damageMultiplier.Value > 1.01f)
                info.damage = (int)(info.damage * _damageMultiplier.Value);

            // 一击挖矿
            if (_oneHitMine.Value && __instance is CozyMineDamagable)
            {
                // 直接设置 hp = 1，让 HandleDamage 减少到 0
                _damagableHpField?.SetValue(__instance, 1f);
                return;
            }

            // 一击切菜
            if (_oneHitIngredient.Value && __instance is CozyIngredientSliceDamagable)
            {
                _damagableHpField?.SetValue(__instance, 1f);
                return;
            }
        }

        // --- GUI ---

        public static void DrawTab()
        {
            GUILayout.Label("采集加速", GUI.skin.box);
            GUILayout.BeginVertical();

            bool ohMine = _oneHitMine.Value;
            bool newOhMine = GUILayout.Toggle(ohMine, "一击挖矿");
            if (newOhMine != ohMine)
            {
                _oneHitMine.Value = newOhMine;
                MelonPreferences.Save();
            }

            bool ohIng = _oneHitIngredient.Value;
            bool newOhIng = GUILayout.Toggle(ohIng, "一击切菜/采集");
            if (newOhIng != ohIng)
            {
                _oneHitIngredient.Value = newOhIng;
                MelonPreferences.Save();
            }

            // 伤害倍率滑块
            GUILayout.BeginHorizontal();
            GUILayout.Label("伤害倍率", GUILayout.Width(100));
            float dmg = _damageMultiplier.Value;
            float newDmg = GUILayout.HorizontalSlider(dmg, 1f, 100f, GUILayout.Width(200));
            GUILayout.Label($"{newDmg:F1}x", GUILayout.Width(50));
            if (Mathf.Abs(newDmg - dmg) > 0.5f)
            {
                _damageMultiplier.Value = Mathf.Round(newDmg * 10f) / 10f;
                MelonPreferences.Save();
            }
            GUILayout.EndHorizontal();

            GUILayout.EndVertical();
        }
    }
}
