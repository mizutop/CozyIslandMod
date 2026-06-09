using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace CozyIslandMod.Patches
{
    /// <summary>
    /// 自动任务完成模块 — 一键完成当前任务（缓存列表避免每帧反射）
    /// </summary>
    public class AutoQuest
    {
        private readonly MelonLogger.Instance _log;

        private static MelonPreferences_Entry<bool> _showQuestList;

        // 缓存的任务数据
        private static List<string> _cachedEasyQuestNames = new List<string>();
        private static HashSet<string> _cachedFinishedEasyQuests = new HashSet<string>();
        private static List<CachedNetworkQuest> _cachedNetworkQuests = new List<CachedNetworkQuest>();
        private static float _lastQuestRefreshTime;
        private const float QUEST_REFRESH_INTERVAL = 3f;

        // 缓存的反射信息
        private static FieldInfo _activeField;
        private static FieldInfo _finishedField;
        private static bool _fieldCacheReady;

        private struct CachedNetworkQuest
        {
            public string questId;
            public string questName;
            public bool isFinished;
            public bool isActive;
            public CozyNetworkQuest reference; // 保留引用以调用 FinishQuest
        }

        public AutoQuest(MelonLogger.Instance log)
        {
            _log = log;
            var cat = MelonPreferences.GetCategory("Quest");
            if (cat == null)
            {
                cat = MelonPreferences.CreateCategory("Quest", "任务辅助");
                _showQuestList = cat.CreateEntry("ShowQuestList", true,
                    "显示任务列表", "在标签页中显示当前所有任务");
            }

            // 缓存反射字段（标准反射，Harmony AccessTools 不支持 BindingFlags）
            if (!_fieldCacheReady)
            {
                var easyType = typeof(EasyQuest);
                _activeField = easyType.GetField("activeQuests",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                _finishedField = easyType.GetField("finishedQuests",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                _fieldCacheReady = true;
            }
        }

        /// <summary>
        /// 刷新缓存的任务列表（使用新列表替换，避免 foreach 时集合被修改）
        /// </summary>
        private static void RefreshCachedQuests()
        {
            // EasyQuest
            var easyInstance = SingletonMono<EasyQuest>.Instance;
            if (easyInstance != null && _activeField != null)
            {
                var activeSet = _activeField.GetValue(easyInstance) as System.Collections.ICollection;
                var finishedSet = _finishedField?.GetValue(easyInstance) as System.Collections.ICollection;

                if (activeSet != null)
                {
                    _cachedEasyQuestNames = activeSet.Cast<object>().Select(o => o?.ToString() ?? "").ToList();
                    _cachedFinishedEasyQuests = finishedSet != null
                        ? new HashSet<string>(finishedSet.Cast<object>().Select(o => o?.ToString() ?? ""))
                        : new HashSet<string>();
                }
            }

            // CozyNetworkQuest — 创建新列表替换，而非 Clear+Add（防止 OnGUI 重入时枚举崩溃）
            var questMgr = SingletonMono<CozyNetworkQuestMgr>.Instance;
            var newList = new List<CachedNetworkQuest>();
            if (questMgr != null)
            {
                var items = questMgr.GetCozyQuestUIItems();
                if (items != null)
                {
                    foreach (var item in items)
                    {
                        var quest = item as CozyNetworkQuest;
                        if (quest == null) continue;
                        newList.Add(new CachedNetworkQuest
                        {
                            questId = quest.questId,
                            questName = quest.questName,
                            isFinished = quest.isQuestFinish,
                            isActive = quest.isQuestActive,
                            reference = quest
                        });
                    }
                }
            }
            _cachedNetworkQuests = newList;

            _lastQuestRefreshTime = Time.time;
        }

        public static void ForceFinishEasyQuest(string questName)
        {
            EasyQuest.FinishQuest(questName);
        }

        public static void ForceFinishNetworkQuest(CozyNetworkQuest quest)
        {
            if (quest != null)
                quest.FinishQuest();
        }

        // --- GUI （使用缓存数据，不直接反射）---

        public static void DrawTab()
        {
            // 每 3 秒刷新一次缓存
            if (Time.time - _lastQuestRefreshTime > QUEST_REFRESH_INTERVAL)
                RefreshCachedQuests();

            GUILayout.BeginVertical();

            // == EasyQuest 列表 ==
            GUILayout.Label("EasyQuest (简易任务)", GUI.skin.box);
            GUILayout.BeginVertical();

            if (_cachedEasyQuestNames.Count > 0)
            {
                foreach (var name in _cachedEasyQuestNames)
                {
                    bool isFinished = _cachedFinishedEasyQuests.Contains(name);
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(isFinished ? "✓  " : "   ", GUILayout.Width(24));
                    GUILayout.Label(name, GUILayout.Width(200));
                    GUI.enabled = !isFinished;
                    if (GUILayout.Button("完成", GUILayout.Width(60), GUILayout.Height(20)))
                    {
                        ForceFinishEasyQuest(name);
                        RefreshCachedQuests();
                    }
                    GUI.enabled = true;
                    GUILayout.EndHorizontal();
                }
            }
            else
            {
                GUILayout.Label("  没有活跃的 EasyQuest", GUI.skin.label);
            }
            GUILayout.EndVertical();

            GUILayout.Space(6f);

            // == CozyNetworkQuest 列表 ==
            GUILayout.Label("CozyNetworkQuest (网络任务)", GUI.skin.box);
            GUILayout.BeginVertical();

            if (_cachedNetworkQuests.Count > 0)
            {
                foreach (var q in _cachedNetworkQuests)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(q.isFinished ? "✓  " : (q.isActive ? "▶  " : "   "), GUILayout.Width(24));
                    GUILayout.Label(q.questName ?? q.questId ?? "?", GUILayout.Width(200));
                    GUI.enabled = !q.isFinished && q.isActive;
                    if (GUILayout.Button("完成", GUILayout.Width(60), GUILayout.Height(20)))
                    {
                        ForceFinishNetworkQuest(q.reference);
                        RefreshCachedQuests();
                    }
                    GUI.enabled = true;
                    GUILayout.EndHorizontal();
                }
            }
            else
            {
                GUILayout.Label("  没有活跃的网络任务", GUI.skin.label);
            }
            GUILayout.EndVertical();

            GUILayout.EndVertical();
        }
    }
}
