using System.Reflection;
using HarmonyLib;
using MelonLoader;
using PhysicsBasedCharacterController;
using UnityEngine;

namespace CozyIslandMod.Patches
{
    /// <summary>
    /// 移动增强模块 — 跑速、跳跃、疾跑、攀爬等
    /// </summary>
    public class MovementEnhancer
    {
        private readonly MelonLogger.Instance _log;

        // --- 配置 ---
        private static MelonPreferences_Entry<float> _moveSpeed;
        private static MelonPreferences_Entry<float> _sprintSpeed;
        private static MelonPreferences_Entry<float> _jumpVelocity;
        private static MelonPreferences_Entry<float> _crouchMultiplier;
        private static MelonPreferences_Entry<float> _dampSpeedUp;
        private static MelonPreferences_Entry<float> _gravityMultiplier;
        private static MelonPreferences_Entry<float> _maxStepHeight;

        // --- 缓存 FieldInfo (避免每帧反射查找) ---
        private static FieldInfo _fMoveSpeed;
        private static FieldInfo _fSprintSpeed;
        private static FieldInfo _fJumpVel;
        private static FieldInfo _fCrouchMult;
        private static FieldInfo _fDampUp;
        private static FieldInfo _fGravity;
        private static FieldInfo _fStep;
        private static bool _fieldsResolved;

        public MovementEnhancer(MelonLogger.Instance log)
        {
            _log = log;
            var cat = MelonPreferences.GetCategory("Movement");

            _moveSpeed = cat.CreateEntry("MoveSpeed", 18f,
                "基础移动速度", "默认 14，推荐 18~22");
            _sprintSpeed = cat.CreateEntry("SprintSpeed", 28f,
                "疾跑速度", "默认 20，推荐 25~32");
            _jumpVelocity = cat.CreateEntry("JumpVelocity", 24f,
                "跳跃力度", "默认 20，推荐 22~28");
            _crouchMultiplier = cat.CreateEntry("CrouchMultiplier", 0.4f,
                "蹲下速度倍率", "默认 0.248，推荐 0.4~0.6");
            _dampSpeedUp = cat.CreateEntry("DampSpeedUp", 0.12f,
                "加速响应(越小越快)", "默认 0.2，推荐 0.08~0.15");
            _gravityMultiplier = cat.CreateEntry("GravityMultiplier", 5f,
                "重力倍率", "默认 6，降低=跳更高更飘");
            _maxStepHeight = cat.CreateEntry("MaxStepHeight", 0.9f,
                "最大跨步高度", "默认 0.74，推荐 0.8~1.2");
        }

        public void ApplyPatches(HarmonyLib.Harmony harmony)
        {
            // 核心: 在 CharacterManager Start 后修改移动参数
            harmony.Patch(AccessTools.Method(typeof(CharacterManager), "Start"),
                postfix: new HarmonyMethod(typeof(MovementEnhancer),
                    nameof(Postfix_CharacterManager_Start)));

            // 运行时动态同步移动参数（缓存的 FieldInfo）
            harmony.Patch(AccessTools.Method(typeof(CharacterManager), "MoveWalk"),
                prefix: new HarmonyMethod(typeof(MovementEnhancer),
                    nameof(Prefix_MoveWalk)));

            _log.Msg("[移动] 补丁加载完成");
        }

        /// <summary>
        /// 解析 CharacterManager 字段引用 (只执行一次)
        /// </summary>
        private static void ResolveFields(System.Type charType)
        {
            if (_fieldsResolved) return;

            _fMoveSpeed   = AccessTools.Field(charType, "movementSpeed");
            _fSprintSpeed = AccessTools.Field(charType, "sprintSpeed");
            _fJumpVel     = AccessTools.Field(charType, "jumpVelocity");
            _fCrouchMult  = AccessTools.Field(charType, "crouchSpeedMultiplier");
            _fDampUp      = AccessTools.Field(charType, "dampSpeedUp");
            _fGravity     = AccessTools.Field(charType, "gravityMultiplier");
            _fStep        = AccessTools.Field(charType, "maxStepHeight");

            _fieldsResolved = true;
        }

        // --- Harmony 补丁 ---

        // CharacterManager.Start: 覆盖 public 字段 + 解析 FieldInfo 缓存
        public static void Postfix_CharacterManager_Start(CharacterManager __instance)
        {
            var t = __instance.GetType();
            ResolveFields(t);

            _fMoveSpeed?.SetValue(__instance, _moveSpeed.Value);
            _fSprintSpeed?.SetValue(__instance, _sprintSpeed.Value);
            _fJumpVel?.SetValue(__instance, _jumpVelocity.Value);
            _fCrouchMult?.SetValue(__instance, _crouchMultiplier.Value);
            _fDampUp?.SetValue(__instance, _dampSpeedUp.Value);
            _fGravity?.SetValue(__instance, _gravityMultiplier.Value);
            _fStep?.SetValue(__instance, _maxStepHeight.Value);
        }

        // MoveWalk: 运行时若值变化则动态更新（使用缓存的 FieldInfo）
        public static void Prefix_MoveWalk(CharacterManager __instance)
        {
            // 确保缓存已初始化（如果 Start 未被触发）
            if (!_fieldsResolved)
                ResolveFields(__instance.GetType());

            _fMoveSpeed?.SetValue(__instance, _moveSpeed.Value);
            _fDampUp?.SetValue(__instance, _dampSpeedUp.Value);
        }
    }
}
