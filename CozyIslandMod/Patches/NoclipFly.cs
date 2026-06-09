using HarmonyLib;
using MelonLoader;
using PhysicsBasedCharacterController;
using UnityEngine;

namespace CozyIslandMod.Patches
{
    /// <summary>
    /// 飞行/穿墙模块 — F6 切换，WASD+Space+Alt 自由移动
    /// </summary>
    public class NoclipFly
    {
        private readonly MelonLogger.Instance _log;

        // --- 飞行状态 ---
        private static bool _isFlying;
        private static float _flySpeed = 12f;
        private static float _fastMultiplier = 3f;

        // 备份的物理状态（用于恢复）
        private static bool _savedKinematic;
        private static bool _savedGravity;
        private static RigidbodyConstraints _savedConstraints;
        private static bool _savedColliderEnabled;
        private static float _savedDrag;
        private static bool _hasSavedState; // 是否有有效的保存状态

        // 缓存的组件引用
        private static Rigidbody _cachedRb;
        private static Collider _cachedCollider;

        // UI 用
        private static float _lastToggleTime;

        public NoclipFly(MelonLogger.Instance log)
        {
            _log = log;
        }

        public static bool IsFlying => _isFlying;

        public static float FlySpeed
        {
            get => _flySpeed;
            set => _flySpeed = Mathf.Clamp(value, 1f, 100f);
        }

        public void ApplyPatches(HarmonyLib.Harmony harmony)
        {
            // 跳过 CharacterManager 的移动控制（飞行时）
            harmony.Patch(AccessTools.Method(typeof(CharacterManager), "Update"),
                prefix: new HarmonyMethod(typeof(NoclipFly),
                    nameof(Prefix_CharMgrUpdate)));

            _log.Msg("[飞行] 补丁加载完成 — F6 切换飞行/穿墙模式");
        }

        // --- 切换飞行 ---

        public static void Toggle()
        {
            if (_isFlying)
                DisableFly();
            else
                EnableFly();

            _lastToggleTime = Time.time;
        }

        /// <summary>
        /// 安全退出：退出游戏时确保恢复物理
        /// </summary>
        public static void OnDisable()
        {
            if (_isFlying)
            {
                // 退出时不恢复碰撞器（防止碰撞检测残留警告）
                if (_cachedRb != null)
                {
                    _cachedRb.useGravity = true;
                    _cachedRb.velocity = Vector3.zero;
                }
                _isFlying = false;
                _cachedRb = null;
                _cachedCollider = null;
                _hasSavedState = false;
            }
        }

        private static void EnableFly()
        {
            var playerTr = PlayerIdentifier.Player;
            if (playerTr == null) return;

            var go = playerTr.gameObject;
            _cachedRb = go.GetComponent<Rigidbody>();
            _cachedCollider = go.GetComponent<Collider>();

            if (_cachedRb == null) return;

            // 保存原始物理状态
            _savedKinematic = _cachedRb.isKinematic;
            _savedGravity = _cachedRb.useGravity;
            _savedConstraints = _cachedRb.constraints;
            _savedDrag = _cachedRb.drag;
            _savedColliderEnabled = _cachedCollider != null && _cachedCollider.enabled;
            _hasSavedState = true;

            // 设置为飞行模式
            _cachedRb.isKinematic = false;
            _cachedRb.useGravity = false;
            _cachedRb.drag = 0f;
            _cachedRb.constraints = RigidbodyConstraints.FreezeRotation;

            if (_cachedCollider != null)
                _cachedCollider.enabled = false;

            _isFlying = true;
        }

        private static void DisableFly()
        {
            if (_cachedRb != null && _hasSavedState)
            {
                _cachedRb.isKinematic = _savedKinematic;
                _cachedRb.useGravity = _savedGravity;
                _cachedRb.constraints = _savedConstraints;
                _cachedRb.drag = _savedDrag;
                _cachedRb.velocity = Vector3.zero;
            }

            if (_cachedCollider != null && _hasSavedState)
                _cachedCollider.enabled = _savedColliderEnabled;

            _isFlying = false;
            _cachedRb = null;
            _cachedCollider = null;
            _hasSavedState = false;
        }

        // --- 每帧飞行移动 ---

        public static void OnUpdate()
        {
            if (!_isFlying) return;

            var playerTr = PlayerIdentifier.Player;
            if (playerTr == null || _cachedRb == null)
            {
                // 重生后重新获取并维持飞行
                if (!TryReacquireAfterRespawn())
                {
                    // 无法获取玩家对象时退出飞行
                    _isFlying = false;
                    _hasSavedState = false;
                }
                return;
            }

            Camera cam = Camera.main;
            if (cam == null) return;

            // 基于相机方向计算水平移动
            Vector3 forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
            if (forward == Vector3.zero) forward = cam.transform.forward;

            float speed = _flySpeed;
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                speed *= _fastMultiplier;
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                speed *= 0.3f;

            Vector3 moveDir = Vector3.zero;
            if (Input.GetKey(KeyCode.W)) moveDir += forward;
            if (Input.GetKey(KeyCode.S)) moveDir -= forward;
            if (Input.GetKey(KeyCode.A)) moveDir -= right;
            if (Input.GetKey(KeyCode.D)) moveDir += right;
            if (Input.GetKey(KeyCode.Space)) moveDir += Vector3.up;
            if (Input.GetKey(KeyCode.LeftAlt)) moveDir -= Vector3.up;

            if (moveDir != Vector3.zero)
            {
                moveDir.Normalize();
                _cachedRb.MovePosition(playerTr.position + moveDir * speed * Time.deltaTime);

                Vector3 lookDir = new Vector3(moveDir.x, 0f, moveDir.z);
                if (lookDir != Vector3.zero)
                    playerTr.rotation = Quaternion.LookRotation(lookDir, Vector3.up);
            }
            else
            {
                _cachedRb.velocity = Vector3.zero;
            }

            // 保持水平朝向与相机一致
            playerTr.eulerAngles = new Vector3(0f, cam.transform.eulerAngles.y, 0f);
        }

        private static bool TryReacquireAfterRespawn()
        {
            var playerTr = PlayerIdentifier.Player;
            if (playerTr == null) return false;

            _cachedRb = playerTr.GetComponent<Rigidbody>();
            _cachedCollider = playerTr.GetComponent<Collider>();

            if (_cachedRb == null) return false;

            // 保持飞行状态（不保存新状态，禁用时仍用原来的备份恢复？）
            // 重生后原始备份已无效，标记无可用备份
            _hasSavedState = false;
            _cachedRb.useGravity = false;
            _cachedRb.drag = 0f;

            if (_cachedCollider != null)
                _cachedCollider.enabled = false;

            return true;
        }

        // --- Harmony 补丁 ---

        public static bool Prefix_CharMgrUpdate()
        {
            return !_isFlying;
        }

        // --- GUI 状态显示 ---

        public static void DrawStatus()
        {
            if (!_isFlying) return;

            float alpha = Mathf.Clamp01(1f - (Time.time - _lastToggleTime) / 3f);
            Color old = GUI.color;
            GUI.color = new Color(0.3f, 0.8f, 1f, alpha);
            GUI.Label(new Rect(Screen.width / 2f - 80f, Screen.height - 50f, 160f, 30f),
                "飞行模式 [F6]", GUI.skin.box);
            GUI.color = old;
        }
    }
}
