using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace CozyIslandMod.Patches
{
    /// <summary>
    /// 瞬间传送模块 — 坐标传送 + 传送到其他玩家
    /// </summary>
    public class TeleportHelper
    {
        private readonly MelonLogger.Instance _log;

        // 存储上一次传送坐标（用于配置界面输入）
        private static string _tpX = "0";
        private static string _tpY = "0";
        private static string _tpZ = "0";
        private static Vector3 _savedPos;

        public TeleportHelper(MelonLogger.Instance log)
        {
            _log = log;
        }

        /// <summary>
        /// 传送到指定坐标
        /// </summary>
        public static bool TeleportToPosition(Vector3 position)
        {
            var player = PlayerIdentifier.Player;
            if (player == null) return false;

            CozyPlayerTeleportHelper.TeleportPlayerTo(player.gameObject, position);
            _savedPos = position;
            return true;
        }

        /// <summary>
        /// 传送到指定玩家位置
        /// </summary>
        public static bool TeleportToPlayer(string targetPlayerName)
        {
            var targetTr = PlayerDictionary.TryGetPlayer(targetPlayerName, false);
            if (targetTr == null) return false;

            var player = PlayerIdentifier.Player;
            if (player == null) return false;

            // 传送到目标玩家面前
            Vector3 pos = targetTr.position + targetTr.forward * 2f + Vector3.up * 1f;
            CozyPlayerTeleportHelper.TeleportPlayerTo(player.gameObject, pos);
            _savedPos = targetTr.position;
            return true;
        }

        /// <summary>
        /// 传送到当前相机注视的位置（向前 n 米）
        /// </summary>
        public static bool TeleportForward(float distance = 20f)
        {
            var player = PlayerIdentifier.Player;
            if (player == null) return false;

            Camera cam = Camera.main;
            if (cam == null) return false;

            Vector3 target = player.position + cam.transform.forward * distance;
            // 如果目标在地面以下，保持 Y
            target.y = Mathf.Max(target.y, 0.5f);

            CozyPlayerTeleportHelper.TeleportPlayerTo(player.gameObject, target);
            _savedPos = target;
            return true;
        }

        // --- GUI 界面 ---

        public static string TpX { get => _tpX; set => _tpX = value; }
        public static string TpY { get => _tpY; set => _tpY = value; }
        public static string TpZ { get => _tpZ; set => _tpZ = value; }
        public static Vector3 LastSavedPos => _savedPos;

        public static void DrawTeleportTab(float contentWidth)
        {
            GUILayout.Label("坐标传送", GUI.skin.box);
            GUILayout.BeginVertical();
            GUILayout.BeginHorizontal();
            GUILayout.Label("X:", GUILayout.Width(20));
            _tpX = GUILayout.TextField(_tpX, GUILayout.Width(80));
            GUILayout.Label("Y:", GUILayout.Width(20));
            _tpY = GUILayout.TextField(_tpY, GUILayout.Width(80));
            GUILayout.Label("Z:", GUILayout.Width(20));
            _tpZ = GUILayout.TextField(_tpZ, GUILayout.Width(80));
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("传送到坐标", GUILayout.Height(26), GUILayout.Width(120)))
            {
                if (float.TryParse(_tpX, out float x) &&
                    float.TryParse(_tpY, out float y) &&
                    float.TryParse(_tpZ, out float z))
                {
                    TeleportToPosition(new Vector3(x, y, z));
                }
            }
            if (GUILayout.Button("向前传送 20m", GUILayout.Height(26), GUILayout.Width(120)))
            {
                TeleportForward(20f);
            }
            if (GUILayout.Button("保存当前位置", GUILayout.Height(26), GUILayout.Width(120)))
            {
                var player = PlayerIdentifier.Player;
                if (player != null)
                {
                    _savedPos = player.position;
                    _tpX = _savedPos.x.ToString("F1");
                    _tpY = _savedPos.y.ToString("F1");
                    _tpZ = _savedPos.z.ToString("F1");
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(8f);

            GUILayout.Label("玩家传送", GUI.skin.box);
            GUILayout.BeginVertical();
            var dict = SingletonMono<PlayerDictionary>.Instance?.playerDict;
            if (dict != null && dict.Count > 0)
            {
                foreach (var kv in dict)
                {
                    if (kv.Value == null || kv.Key == "") continue;
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(kv.Key, GUILayout.Width(150));
                    if (GUILayout.Button("传送过去", GUILayout.Width(80), GUILayout.Height(20)))
                    {
                        TeleportToPlayer(kv.Key);
                    }
                    GUILayout.EndHorizontal();
                }
            }
            else
            {
                GUILayout.Label("暂无在线玩家", GUI.skin.label);
            }
            GUILayout.EndVertical();
        }
    }
}
