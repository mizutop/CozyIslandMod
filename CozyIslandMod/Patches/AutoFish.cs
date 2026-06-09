using System;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace CozyIslandMod.Patches
{
    /// <summary>
    /// 自动钓鱼模块 — 鱼上钩自动收杆
    /// </summary>
    public class AutoFish
    {
        private readonly MelonLogger.Instance _log;

        private static MelonPreferences_Entry<bool> _autoReel;

        // 缓存反射引用（标准反射，Harmony AccessTools 不支持 BindingFlags）
        private static FieldInfo _smField;
        private static PropertyInfo _currentStateProp;
        private static FieldInfo _clickField;
        private static bool _fieldCacheReady;

        // 缓存的钓鱼浮标
        private static CozyFishingBobber _cachedBobber;
        private static float _lastBobberSearchTime;
        private const float BOBBER_SEARCH_INTERVAL = 2f;

        public AutoFish(MelonLogger.Instance log)
        {
            _log = log;
            var cat = MelonPreferences.GetCategory("Fishing");
            if (cat == null)
            {
                cat = MelonPreferences.CreateCategory("Fishing", "自动钓鱼");
                _autoReel = cat.CreateEntry("AutoReel", false,
                    "自动收杆", "鱼上钩后自动收杆");
            }

            // 一次性缓存反射
            if (!_fieldCacheReady)
            {
                var t = typeof(CozyFishingBobber);
                _smField = t.GetField("sm", BindingFlags.NonPublic | BindingFlags.Instance);
                _clickField = t.GetField("fishingClickCallback", BindingFlags.NonPublic | BindingFlags.Instance);
                _fieldCacheReady = true;
            }
        }

        public void ApplyPatches(HarmonyLib.Harmony harmony)
        {
            try
            {
                var t = typeof(CozyFishingBobber);
                var onBiteEnter = t.GetMethod("OnBiteEnter",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                if (onBiteEnter != null)
                {
                    harmony.Patch(onBiteEnter,
                        postfix: new HarmonyMethod(typeof(AutoFish),
                            nameof(Postfix_OnBiteEnter)));
                }

                _log.Msg("[钓鱼] 补丁加载完成");
            }
            catch (Exception e)
            {
                _log.Warning($"[钓鱼] 补丁加载失败: {e.Message}");
            }
        }

        // 鱼咬钩后自动收杆
        public static void Postfix_OnBiteEnter(CozyFishingBobber __instance)
        {
            if (!_autoReel.Value) return;

            var callback = _clickField?.GetValue(__instance) as Action;
            callback?.Invoke();
        }

        // 每帧检测（备用轮询路径）
        public static void OnUpdate()
        {
            if (!_autoReel.Value) return;

            if (_cachedBobber == null || !_cachedBobber.gameObject.activeInHierarchy)
            {
                if (Time.time - _lastBobberSearchTime < BOBBER_SEARCH_INTERVAL)
                    return;
                _lastBobberSearchTime = Time.time;

                _cachedBobber = null;
                var bobbers = Resources.FindObjectsOfTypeAll<CozyFishingBobber>();
                foreach (var b in bobbers)
                {
                    if (b.gameObject.activeInHierarchy)
                    {
                        _cachedBobber = b;
                        break;
                    }
                }
                if (_cachedBobber == null) return;
            }

            if (Time.time - _lastBobberSearchTime < BOBBER_SEARCH_INTERVAL)
                return;

            var sm = _smField?.GetValue(_cachedBobber);
            if (sm == null) return;

            if (_currentStateProp == null)
                _currentStateProp = sm.GetType().GetProperty("CurrentState",
                    BindingFlags.Public | BindingFlags.Instance);
            if (_currentStateProp == null) return;

            int state = (int)_currentStateProp.GetValue(sm);
            if (state == 2)
            {
                var cb = _clickField?.GetValue(_cachedBobber) as Action;
                cb?.Invoke();
            }
        }

        // --- GUI ---

        public static void DrawTab()
        {
            bool reel = _autoReel.Value;
            bool newReel = GUILayout.Toggle(reel, "自动收杆 (鱼上钩立即收线)");
            if (newReel != reel)
            {
                _autoReel.Value = newReel;
                MelonPreferences.Save();
            }
            GUILayout.Space(4f);
            GUILayout.Label("抛竿后自动等待鱼上钩，上钩后自动收杆");
        }
    }
}
