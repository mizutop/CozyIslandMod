using System.Collections.Generic;
using HarmonyLib;
using InteractSystem;
using MelonLoader;
using UnityEngine;

namespace CozyIslandMod.Patches
{
    /// <summary>
    /// 自由模式 — 解除各种锁定、跳过条件检查、无视版本检测
    /// </summary>
    public class FreedomUnlocker
    {
        private readonly MelonLogger.Instance _log;

        // --- 配置 ---
        private static MelonPreferences_Entry<bool> _unlockMovement;
        private static MelonPreferences_Entry<bool> _unlockInteraction;
        private static MelonPreferences_Entry<bool> _unlockAttack;
        private static MelonPreferences_Entry<bool> _unlockAllActions;
        private static MelonPreferences_Entry<bool> _skipVersionCheck;
        private static MelonPreferences_Entry<bool> _skipPickConditions;
        private static MelonPreferences_Entry<bool> _skipInteractConditions;

        public FreedomUnlocker(MelonLogger.Instance log)
        {
            _log = log;
            var cat = MelonPreferences.GetCategory("Freedom");

            _unlockMovement = cat.CreateEntry("UnlockMovement", true,
                "解锁移动限制", "被任务/Buff 锁定时仍可移动");
            _unlockInteraction = cat.CreateEntry("UnlockInteraction", true,
                "解锁交互限制", "被锁定时仍可交互/拾取");
            _unlockAttack = cat.CreateEntry("UnlockAttack", true,
                "解锁攻击限制", "被锁定时仍可攻击");
            _unlockAllActions = cat.CreateEntry("UnlockAllActions", true,
                "解除全局动作锁定", "跳过 PCDActLocker 全部检查");
            _skipVersionCheck = cat.CreateEntry("SkipVersionCheck", true,
                "跳过版本检测", "允许不同版本号联机");
            _skipPickConditions = cat.CreateEntry("SkipPickConditions", false,
                "跳过拾取条件", "无视物品拾取条件直接拿取");
            _skipInteractConditions = cat.CreateEntry("SkipInteractConditions", false,
                "跳过交互条件", "无视交互条件直接触发");
        }

        public void ApplyPatches(HarmonyLib.Harmony harmony)
        {
            // 1. PCDActLocker.CheckHasLocker: 根据配置跳过锁定检查
            harmony.Patch(AccessTools.Method(typeof(PCDActLocker), "CheckHasLocker"),
                prefix: new HarmonyMethod(typeof(FreedomUnlocker),
                    nameof(Prefix_CheckHasLocker)));

            // 2. PCDPlayerActionManager.LockAllPlayerActions: 跳过锁定
            harmony.Patch(AccessTools.Method(typeof(PCDPlayerActionManager),
                "LockAllPlayerActions", new[] { typeof(Transform), typeof(Component), typeof(bool) }),
                prefix: new HarmonyMethod(typeof(FreedomUnlocker),
                    nameof(Prefix_LockAllPlayerActions)));

            // 3. CozyConnectionMgr.OnSceneInitAsClient: 跳过版本检查
            harmony.Patch(AccessTools.Method(typeof(CozyConnectionMgr), "OnSceneInitAsClient"),
                prefix: new HarmonyMethod(typeof(FreedomUnlocker),
                    nameof(Prefix_OnSceneInitAsClient)));

            // 4. IPickable.CheckPickCond: 跳过拾取条件 (通过 PCDInteractHandler 的 HandlePick)
            // 实际上 CheckPickCond 是接口方法，找实现类
            // 更安全的方式是补丁 PCDInteractHandler.HandlePick
            if (_skipPickConditions.Value)
            {
                harmony.Patch(AccessTools.Method(typeof(PCDInteractHandler), "HandlePick"),
                    prefix: new HarmonyMethod(typeof(FreedomUnlocker),
                        nameof(Prefix_HandlePick)));
            }

            // 5. ITriggerInteractable.CheckInteractCond: 跳过交互条件
            if (_skipInteractConditions.Value)
            {
                harmony.Patch(AccessTools.Method(typeof(PCDInteractHandler), "HandleInteractTrigger"),
                    prefix: new HarmonyMethod(typeof(FreedomUnlocker),
                        nameof(Prefix_HandleInteractTrigger)));
            }

            _log.Msg("[自由] 补丁加载完成");
        }

        // --- Harmony 补丁 ---

        // PCDActLocker.CheckHasLocker: 根据配置跳过
        public static bool Prefix_CheckHasLocker(PCDActLocker __instance, List<Component> list, ref bool __result)
        {
            if (list == __instance.movementLockers && _unlockMovement.Value)
            {
                __result = false;
                return false;
            }
            if (list == __instance.interactionLockers && _unlockInteraction.Value)
            {
                __result = false;
                return false;
            }
            if (list == __instance.attackLockers && _unlockAttack.Value)
            {
                __result = false;
                return false;
            }
            if (list == __instance.dropLockers && _unlockAllActions.Value)
            {
                __result = false;
                return false;
            }
            return true; // 未匹配则走原逻辑
        }

        // LockAllPlayerActions: 如果解除全部锁定则直接跳过
        public static bool Prefix_LockAllPlayerActions(Transform player, Component component, bool isLock)
        {
            if (_unlockAllActions.Value && isLock)
            {
                // 跳过锁定操作，不解锁操作仍放行
                return false;
            }
            return true;
        }

        // OnSceneInitAsClient: 跳过版本 BuildId 检查
        public static bool Prefix_OnSceneInitAsClient(CozyConnectionMgr __instance)
        {
            if (!_skipVersionCheck.Value)
                return true;

            // 直接调用 OnSceneInitAsClientImpl, 跳过版本匹配逻辑
            AccessTools.Method(typeof(CozyConnectionMgr), "OnSceneInitAsClientImpl")
                ?.Invoke(__instance, null);
            return false;
        }

        // HandlePick: 跳过 CheckPickCond
        public static bool Prefix_HandlePick(PCDInteractHandler __instance, IPickable pickable)
        {
            if (!_skipPickConditions.Value)
                return true;

            var interactorField = AccessTools.Field(typeof(PCDInteractHandler), "interactor");
            var interactor = interactorField?.GetValue(__instance) as InteractComp;
            if (interactor == null)
                return true;

            IPlaceable placeable = pickable as IPlaceable;
            if (placeable?.attachedPlace != null)
            {
                placeable.RemovedFrom(interactor);
                return false;
            }
            interactor.GetComponent<IPicker>().Pick(pickable);
            return false;
        }

        // HandleInteractTrigger: 跳过 CheckInteractCond
        public static bool Prefix_HandleInteractTrigger(PCDInteractHandler __instance, ITriggerInteractable item)
        {
            if (!_skipInteractConditions.Value)
                return true;

            var interactorField = AccessTools.Field(typeof(PCDInteractHandler), "interactor");
            var interactor = interactorField?.GetValue(__instance) as InteractComp;
            if (interactor != null)
                item.OnInteract(interactor);
            return false;
        }
    }
}
