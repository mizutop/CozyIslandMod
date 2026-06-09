using System;
using System.Collections.Generic;
using System.Linq;
using ES3Internal;
using HarmonyLib;
using InteractSystem;
using MelonLoader;
using Mirror;
using UnityEngine;

//  ███╗   ███╗██╗███████╗██╗   ██╗ ██████╗ ███████╗
//  ████╗ ████║██║╚══███╔╝██║   ██║██╔═══██╗██╔════╝
//  ██╔████╔██║██║  ███╔╝ ██║   ██║██║   ██║█████╗
//  ██║╚██╔╝██║██║ ███╔╝  ██║   ██║██║   ██║██╔══╝
//  ██║ ╚═╝ ██║██║███████╗╚██████╔╝╚██████╔╝██║
//  ╚═╝     ╚═╝╚═╝╚══════╝ ╚═════╝  ╚═════╝ ╚═╝
//  by Mizuof

[assembly: MelonInfo(typeof(CozyIslandMod.Main), "CozyIslandMod", "1.0.0", "Mizuof")]
[assembly: MelonGame("LazyFish Studio", "CozyIsland")]
[assembly: MelonPriority(-1000)]

namespace CozyIslandMod
{
    public class Main : MelonMod
    {
        // ---------- 模块引用 ----------
        private Patches.LatencyOptimizer _latency;
        private Patches.MovementEnhancer _movement;
        private Patches.FreedomUnlocker _freedom;
        private Patches.ExperienceEnhancer _experience;
        private Patches.NoclipFly _noclip;
        private Patches.InfiniteStats _infStats;
        private Patches.FastMining _fastMining;
        private Patches.AutoFish _autoFish;
        private Patches.AutoQuest _autoQuest;

        private static MelonLogger.Instance _log;

        // ---------- 面板状态 ----------
        private static bool _showPanel;
        private static int _selectedTab;
        private static readonly string[] _tabs = {
            "延迟优化", "移动增强", "自由模式", "物品生成",
            "飞行", "无限属性", "采集加速", "钓鱼/任务"
        };
        // 每个标签页对应的颜色（标题栏点缀色）
        private static readonly Color[] _tabColors = {
            new Color(0.3f, 0.7f, 1f),    // 蓝
            new Color(0.3f, 1f, 0.5f),    // 绿
            new Color(1f, 0.7f, 0.2f),    // 橙
            new Color(1f, 0.5f, 0.8f),    // 粉
            new Color(0.3f, 0.8f, 1f),    // 青
            new Color(1f, 0.4f, 0.4f),    // 红
            new Color(0.8f, 0.6f, 1f),    // 紫
            new Color(0.5f, 1f, 0.8f),    // 翠
        };

        private static Vector2 _scrollPos;
        private static readonly float _panelOpacity = 0.93f;
        private const float PANEL_W = 640f;
        private const float PANEL_H = 500f;

        // ---------- 物品生成器状态 ----------
        private static List<ES3Prefab> _allPrefabs = new List<ES3Prefab>();
        private static List<ES3Prefab> _filteredPrefabs = new List<ES3Prefab>();
        private static string _itemSearch = "";
        private static int _itemCategoryFilter = -1;
        private static int _itemSpawnQty = 1;
        private static Vector2 _itemScrollPos;
        private static bool _prefabsLoaded;
        private static float _lastPrefabRefresh;

        private static string _localPlayerName = "";
        private static bool _localNameSearched;
        private static float _lastSpawnWarningTime;

        private static List<string> _allPlayerNames = new List<string>();
        private static int _selectedPlayerIndex;
        private static float _lastPlayerListRefresh;

        // 缓存 GUI 样式避免每帧 new
        private static GUIStyle _sectionStyle;
        private static GUIStyle _titleStyle;
        private static GUIStyle _tabActiveStyle;
        private static GUIStyle _tabInactiveStyle;
        private static bool _stylesInitialized;

        private static void InitStyles()
        {
            if (_stylesInitialized) return;

            _sectionStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(8, 8, 6, 6),
                margin = new RectOffset(0, 0, 2, 2),
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };

            _tabActiveStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(4, 4, 4, 4)
            };

            _tabInactiveStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(4, 4, 4, 4)
            };

            _stylesInitialized = true;
        }

        // ================================================================
        //  生命周期
        // ================================================================

        public override void OnInitializeMelon()
        {
            LoggerInstance.Msg("=== CozyIslandMod 加载中 ===");
            _log = LoggerInstance;

            MelonPreferences.CreateCategory("Latency", "延迟优化");
            MelonPreferences.CreateCategory("Movement", "移动增强");
            MelonPreferences.CreateCategory("Freedom", "自由模式");
            MelonPreferences.CreateCategory("Experience", "体验优化");

            _latency = new Patches.LatencyOptimizer(LoggerInstance);
            _movement = new Patches.MovementEnhancer(LoggerInstance);
            _freedom = new Patches.FreedomUnlocker(LoggerInstance);
            _experience = new Patches.ExperienceEnhancer(LoggerInstance);
            _noclip = new Patches.NoclipFly(LoggerInstance);
            _infStats = new Patches.InfiniteStats(LoggerInstance);
            _fastMining = new Patches.FastMining(LoggerInstance);
            _autoFish = new Patches.AutoFish(LoggerInstance);
            _autoQuest = new Patches.AutoQuest(LoggerInstance);

            _latency.ApplyPatches(HarmonyInstance);
            _noclip.ApplyPatches(HarmonyInstance);
            _infStats.ApplyPatches(HarmonyInstance);
            _fastMining.ApplyPatches(HarmonyInstance);
            _autoFish.ApplyPatches(HarmonyInstance);
            _movement.ApplyPatches(HarmonyInstance);
            _freedom.ApplyPatches(HarmonyInstance);
            _experience.ApplyPatches(HarmonyInstance);

            LoggerInstance.Msg("=== CozyIslandMod 加载完成 ===");
            LoggerInstance.Msg("F9 面板 | F6 飞行 | F7 传送");
        }

        public override void OnApplicationQuit()
        {
            Patches.NoclipFly.OnDisable();
            MelonPreferences.Save();
        }

        public override void OnUpdate()
        {
            if (Input.GetKeyDown(KeyCode.F9))
                _showPanel = !_showPanel;
            if (Input.GetKeyDown(KeyCode.F6))
                Patches.NoclipFly.Toggle();
            if (Input.GetKeyDown(KeyCode.F7))
                Patches.TeleportHelper.TeleportForward(20f);

            Patches.NoclipFly.OnUpdate();
            Patches.InfiniteStats.OnUpdate();
            Patches.AutoFish.OnUpdate();

            if (!_fieldsInited && Time.time > 3f)
            {
                _fieldsInited = true;
                TrySetSyncIntervals();
            }

            if (!_localNameSearched || _localPlayerName == "")
            {
                var player = PlayerIdentifier.Player;
                if (player != null)
                {
                    _localNameSearched = true;
                    var pim = player.GetComponent<PCDPlayerInteractionManager>();
                    _localPlayerName = pim != null ? pim.playerName : player.name;
                }
            }

            if (Time.time - _lastPlayerListRefresh > 2f)
            {
                _lastPlayerListRefresh = Time.time;
                var dict = SingletonMono<PlayerDictionary>.Instance?.playerDict;
                if (dict != null)
                {
                    _allPlayerNames = dict.Keys.Where(k => dict[k] != null).ToList();
                    if (_selectedPlayerIndex >= _allPlayerNames.Count)
                        _selectedPlayerIndex = 0;
                }
            }

            if (_showPanel && Time.time - _lastPrefabRefresh > 10f)
            {
                _lastPrefabRefresh = Time.time;
                RefreshPrefabList();
            }
        }

        private static bool _fieldsInited;
        private static void TrySetSyncIntervals()
        {
            var sync = NetworkSingleton<UnifiedPlayerStateSync>.Instance;
            if (sync == null) return;

            var fields = AccessTools.GetDeclaredFields(typeof(UnifiedPlayerStateSync));
            bool foundSync = false, foundMax = false;
            foreach (var f in fields)
            {
                if (f.Name == "playerStateSyncInterval")
                {
                    f.SetValue(sync, MelonPreferences.GetEntryValue<float>("Latency", "SyncInterval"));
                    foundSync = true;
                }
                if (f.Name == "maxSyncInterval")
                {
                    f.SetValue(sync, MelonPreferences.GetEntryValue<float>("Latency", "MaxSyncInterval"));
                    foundMax = true;
                }
            }
            if (!foundSync || !foundMax)
                _log?.Warning("[延迟] 未找到 UnifiedPlayerStateSync 的同步间隔字段");
        }

        private static void RefreshPrefabList()
        {
            try
            {
                var mgr = ES3ReferenceMgrBase.Current;
                if (mgr == null) return;

                var prefField = AccessTools.Field(typeof(ES3ReferenceMgrBase), "prefabs");
                if (prefField == null) return;

                var list = prefField.GetValue(mgr) as List<ES3Prefab>;
                if (list == null) return;

                _allPrefabs = list.Where(p => p != null && p.gameObject != null).Distinct().ToList();
                _prefabsLoaded = true;
                ApplyItemFilter();
            }
            catch (Exception e)
            {
                _log.Error("刷新物品列表失败: " + e.Message);
            }
        }

        private static void ApplyItemFilter()
        {
            var query = _allPrefabs.AsEnumerable();

            if (!string.IsNullOrEmpty(_itemSearch))
            {
                var search = _itemSearch.ToLower();
                query = query.Where(p =>
                {
                    var name = p.gameObject.name.ToLower();
                    var comp = p.GetComponent<CozyBackpackItem>();
                    return name.Contains(search) || (comp != null && comp.itemName.ToLower().Contains(search));
                });
            }

            if (_itemCategoryFilter >= 0)
            {
                var cat = (CozyBackpackItemCategory)_itemCategoryFilter;
                query = query.Where(p => p.GetComponent<CozyBackpackItem>()?.category == cat);
            }

            _filteredPrefabs = query.ToList();
        }

        // ================================================================
        //  主 GUI 面板
        // ================================================================

        public override void OnGUI()
        {
            // 按需初始化样式（必须在 OnGUI 内，GUI.skin 仅在此可用）
            InitStyles();

            Patches.ExperienceEnhancer.OnGUI();
            Patches.NoclipFly.DrawStatus();

            if (!_showPanel) return;

            float px = Screen.width / 2f - PANEL_W / 2f;
            float py = Screen.height / 2f - PANEL_H / 2f;

            // 背景遮罩
            var prevColor = GUI.color;
            var prevBg = GUI.backgroundColor;

            GUI.color = new Color(0.08f, 0.08f, 0.1f, _panelOpacity);
            GUI.Box(new Rect(px - 4, py - 4, PANEL_W + 8, PANEL_H + 8), "");
            GUI.color = prevColor;

            GUILayout.BeginArea(new Rect(px, py, PANEL_W, PANEL_H));

            // ---- 标题栏 ----
            Color accent = _tabColors[_selectedTab];
            GUI.color = accent;
            GUILayout.Label("", GUI.skin.box, GUILayout.Height(3));
            GUI.color = prevColor;

            GUILayout.BeginHorizontal();
            GUILayout.Label("CozyIslandMod v1.0", _titleStyle ?? GUI.skin.label, GUILayout.Width(180));
            GUILayout.Label("by Mizuof", GUILayout.Width(70));
            GUILayout.FlexibleSpace();
            GUI.backgroundColor = new Color(0.6f, 0.2f, 0.2f);
            if (GUILayout.Button("F9 关闭", GUILayout.Width(80), GUILayout.Height(22)))
                _showPanel = false;
            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);

            // ---- 标签栏 ----
            GUILayout.BeginHorizontal();
            for (int i = 0; i < _tabs.Length; i++)
            {
                bool isActive = _selectedTab == i;
                var style = isActive ? (_tabActiveStyle ?? GUI.skin.box) : (_tabInactiveStyle ?? GUI.skin.button);
                if (isActive)
                {
                    var c = _tabColors[i];
                    GUI.backgroundColor = new Color(c.r * 0.4f, c.g * 0.4f, c.b * 0.4f, 0.8f);
                }
                else
                {
                    GUI.backgroundColor = new Color(0.2f, 0.2f, 0.22f, 0.6f);
                }

                if (GUILayout.Button(_tabs[i], style, GUILayout.Height(24)))
                    _selectedTab = i;

                GUI.backgroundColor = prevBg;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);

            // ---- 内容区 ----
            _scrollPos = GUILayout.BeginScrollView(_scrollPos, false, true,
                GUILayout.Width(PANEL_W - 12), GUILayout.Height(PANEL_H - 80));

            switch (_selectedTab)
            {
                case 0: DrawLatencyTab(); break;
                case 1: DrawMovementTab(); break;
                case 2: DrawFreedomTab(); break;
                case 3: DrawItemSpawnerTab(PANEL_W - 28); break;
                case 4: DrawFlightTab(PANEL_W - 28); break;
                case 5: Patches.InfiniteStats.DrawTab(); break;
                case 6: Patches.FastMining.DrawTab(); break;
                case 7: DrawFishQuestTab(PANEL_W - 28); break;
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // ================================================================
        //  标签页内容
        // ================================================================

        private static void DrawLatencyTab()
        {
            DrawSection("同步频率", 0);
            Slider("Latency", "SyncInterval", "状态同步间隔", 0.008f, 0.1f, "F3",
                   v => string.Format("{0:F3}s ({1:F0}FPS)", v, 1f / v));
            Slider("Latency", "MaxSyncInterval", "强制全量同步间隔", 0.1f, 3f, "F1", null);
            EndSection();

            DrawSection("延迟判定", 0);
            Toggle("Latency", "DisableLagPopup", "禁用网络延迟弹窗");
            Slider("Latency", "BadPingThreshold", "判定为高延迟的 Ping 值", 50f, 1000f, "F0",
                   v => string.Format("{0:F0}ms", v));
            EndSection();

            DrawSection("存档", 0);
            Toggle("Latency", "DisableAutoSaveNotify", "禁用自动存档提示");
            EndSection();
        }

        private static void DrawMovementTab()
        {
            DrawSection("移动", 1);
            Slider("Movement", "MoveSpeed", "基础速度", 5f, 50f, "F1", null);
            Slider("Movement", "SprintSpeed", "疾跑速度", 5f, 60f, "F1", null);
            Slider("Movement", "DampSpeedUp", "加速响应 (越小越快)", 0.02f, 0.5f, "F3", null);
            Slider("Movement", "CrouchMultiplier", "蹲下速度倍率", 0.1f, 1f, "F2", null);
            EndSection();

            DrawSection("跳跃与重力", 1);
            Slider("Movement", "JumpVelocity", "跳跃力度", 5f, 50f, "F1", null);
            Slider("Movement", "GravityMultiplier", "重力倍率 (越低飘得越高)", 1f, 15f, "F1", null);
            EndSection();

            DrawSection("地形适应", 1);
            Slider("Movement", "MaxStepHeight", "最大跨步高度", 0.2f, 2.5f, "F2", null);
            EndSection();
        }

        private static void DrawFreedomTab()
        {
            DrawSection("动作锁定解除 (游戏中实时生效)", 2);
            Toggle("Freedom", "UnlockMovement", "解锁移动限制");
            Toggle("Freedom", "UnlockInteraction", "解锁交互限制");
            Toggle("Freedom", "UnlockAttack", "解锁攻击限制");
            Toggle("Freedom", "UnlockAllActions", "解除全局动作锁定");
            EndSection();

            DrawSection("联机相关", 2);
            Toggle("Freedom", "SkipVersionCheck", "跳过版本检测 (可不同版本联机)");
            EndSection();

            DrawSection("慎用 — 可能破坏游戏平衡", 2);
            Toggle("Freedom", "SkipPickConditions", "跳过拾取条件 (任何物品都能拿)");
            Toggle("Freedom", "SkipInteractConditions", "跳过交互条件 (任何物体都能交互)");
            EndSection();
        }

        private static void DrawItemSpawnerTab(float cw)
        {
            if (!_prefabsLoaded)
            {
                GUILayout.Space(20);
                GUILayout.Label("  点击加载物品列表以开始", GUI.skin.label);
                GUILayout.Space(8f);
                if (GUILayout.Button("加载物品列表", GUILayout.Height(34)))
                    RefreshPrefabList();
                return;
            }

            // 目标玩家
            GUILayout.BeginHorizontal();
            GUILayout.Label("目标玩家", GUILayout.Width(70));
            if (_allPlayerNames.Count > 0)
            {
                string[] names = _allPlayerNames.ToArray();
                int newIdx = GUILayout.SelectionGrid(_selectedPlayerIndex, names,
                    Mathf.Min(names.Length, 4), GUILayout.Height(22));
                if (newIdx >= 0 && newIdx < names.Length)
                    _selectedPlayerIndex = newIdx;
                string target = _allPlayerNames[_selectedPlayerIndex];
                GUILayout.Label(target == _localPlayerName ? "(自己)" : "(他人)", GUILayout.Width(50));
            }
            else
            {
                GUILayout.Label("暂无在线玩家");
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);

            // 搜索 + 分类
            GUILayout.BeginHorizontal();
            GUILayout.Label("搜索", GUILayout.Width(40));
            string newSearch = GUILayout.TextField(_itemSearch, GUILayout.Width(cw * 0.3f));
            if (newSearch != _itemSearch) { _itemSearch = newSearch; ApplyItemFilter(); }

            GUILayout.Space(6f);
            GUILayout.Label("分类", GUILayout.Width(40));
            string[] cats = { "全部", "W", "T", "F", "C", "Y" };
            int newCat = GUILayout.SelectionGrid(_itemCategoryFilter + 1, cats, 6, GUILayout.Height(22));
            if (newCat != _itemCategoryFilter + 1) { _itemCategoryFilter = newCat - 1; ApplyItemFilter(); }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);

            // 数量 + 刷新
            GUILayout.BeginHorizontal();
            GUILayout.Label("生成数量", GUILayout.Width(65));
            string qtyTxt = GUILayout.TextField(_itemSpawnQty.ToString(), GUILayout.Width(50));
            if (int.TryParse(qtyTxt, out int parsed) && parsed >= 1)
                _itemSpawnQty = Mathf.Clamp(parsed, 1, 99);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("刷新列表", GUILayout.Width(80)))
                RefreshPrefabList();
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);

            // 物品列表
            float listH = 180f;
            _itemScrollPos = GUILayout.BeginScrollView(_itemScrollPos, GUI.skin.box,
                GUILayout.Height(listH));

            if (_filteredPrefabs.Count == 0)
            {
                GUILayout.Label("  没有匹配的物品");
            }
            else
            {
                bool alt = false;
                foreach (var prefab in _filteredPrefabs)
                {
                    DrawItemRow(prefab, cw - 20, alt);
                    alt = !alt;
                }
            }
            GUILayout.EndScrollView();
        }

        private static void DrawItemRow(ES3Prefab prefab, float rw, bool alt)
        {
            var go = prefab.gameObject;
            var item = go.GetComponent<CozyBackpackItem>();
            var cat = item != null ? item.category : (CozyBackpackItemCategory)(-1);

            string catIcon, itemName;
            Color catColor;
            bool stackable;
            if (item != null)
            {
                itemName = item.itemName;
                stackable = item.isStackable;
                switch (cat)
                {
                    case CozyBackpackItemCategory.Widget: catIcon = "W"; catColor = new Color(0.4f, 0.7f, 1f); break;
                    case CozyBackpackItemCategory.Tool: catIcon = "T"; catColor = new Color(1f, 0.6f, 0.2f); break;
                    case CozyBackpackItemCategory.Furniture: catIcon = "F"; catColor = new Color(0.5f, 1f, 0.5f); break;
                    case CozyBackpackItemCategory.Cloth: catIcon = "C"; catColor = new Color(1f, 0.4f, 0.8f); break;
                    case CozyBackpackItemCategory.Toy: catIcon = "Y"; catColor = new Color(1f, 0.9f, 0.3f); break;
                    default: catIcon = "?"; catColor = Color.gray; break;
                }
            }
            else
            {
                catIcon = "?"; itemName = go.name; catColor = Color.gray; stackable = false;
            }

            GUILayout.BeginHorizontal();

            // 分类标签
            var old = GUI.color;
            GUI.color = catColor;
            GUILayout.Label(catIcon, GUI.skin.box, GUILayout.Width(22), GUILayout.Height(20));
            GUI.color = old;

            GUILayout.Label(itemName, GUILayout.Width(rw * 0.38f));
            GUILayout.Label(stackable ? "堆叠" : "", GUILayout.Width(36));
            GUILayout.FlexibleSpace();

            if (GUILayout.Button("出手", GUILayout.Width(52), GUILayout.Height(20)))
                SpawnItemToHand(prefab);
            if (GUILayout.Button("入包", GUILayout.Width(52), GUILayout.Height(20)))
                SpawnItemToBackpack(prefab);

            GUILayout.EndHorizontal();
        }

        // ======================== 物品生成逻辑 ========================

        private static string GetTargetPlayerName()
        {
            return _selectedPlayerIndex >= 0 && _selectedPlayerIndex < _allPlayerNames.Count
                ? _allPlayerNames[_selectedPlayerIndex] : _localPlayerName;
        }

        private static void SpawnItemToHand(ES3Prefab prefab)
        {
            string target = GetTargetPlayerName();
            var tr = PlayerDictionary.TryGetPlayer(target, false);
            if (tr == null)
            {
                if (Time.time - _lastSpawnWarningTime > 30f)
                {
                    _lastSpawnWarningTime = Time.time;
                    _log.Warning($"找不到目标玩家 \"{target}\"");
                }
                return;
            }

            bool self = target == _localPlayerName;
            try
            {
                var handler = self ? tr.GetComponent<IPCDInteractHandler>()?.MainHandler : null;
                for (int i = 0; i < _itemSpawnQty; i++)
                {
                    var pos = tr.position + tr.forward * 1.5f + Vector3.up * 1f;
                    if (_itemSpawnQty > 1) pos += UnityEngine.Random.insideUnitSphere * 0.5f;

                    var spawned = SpawnMgr.SpawnGameObject(prefab.gameObject, pos, Quaternion.identity, null, false);
                    var pickable = spawned.GetComponent<PickableObject>();
                    if (pickable != null && self && handler != null && i == 0)
                        handler.HandlePick(pickable);
                }
                _log.Msg($"[生成] 在 {(self ? "自己" : target)} 处生成 {_itemSpawnQty} 个 {prefab.gameObject.name}");
            }
            catch (Exception e) { _log.Error("生成物品失败: " + e.Message); }
        }

        private static void SpawnItemToBackpack(ES3Prefab prefab)
        {
            string target = GetTargetPlayerName();
            var bpItem = prefab.GetComponent<CozyBackpackItem>();
            if (bpItem == null) { _log.Warning("该物品没有 CozyBackpackItem 组件"); return; }

            try
            {
                for (int i = 0; i < _itemSpawnQty; i++)
                {
                    var spawned = SpawnMgr.SpawnGameObject(prefab.gameObject,
                        new Vector3(0f, -1000f, 0f), Quaternion.identity, null, false);
                    var temp = spawned.GetComponent<CozyBackpackItem>();
                    if (temp != null)
                        CozyBackpackMgr.PutItemIntoBackpack(target, temp, true);
                    else
                        UnityEngine.Object.Destroy(spawned);
                }
                _log.Msg($"[生成] 已将 {_itemSpawnQty} 个 {prefab.gameObject.name} 放入 {target} 的背包");
            }
            catch (Exception e) { _log.Error("生成物品到背包失败: " + e.Message); }
        }

        // ======================== 飞行标签 ========================

        private static void DrawFlightTab(float cw)
        {
            DrawSection("飞行控制", 4);
            bool flying = Patches.NoclipFly.IsFlying;
            bool newFly = GUILayout.Toggle(flying, "飞行模式 [F6]", GUILayout.Height(26));
            if (newFly != flying) Patches.NoclipFly.Toggle();

            GUILayout.Label(flying
                ? "WASD 水平移动 | Space 上升 | Alt 下降 | Shift 加速 | Ctrl 减速"
                : "按 F6 或勾选上方开关开启飞行模式");
            EndSection();

            DrawSection("飞行速度", 4);
            GUILayout.BeginHorizontal();
            GUILayout.Label("速度", GUILayout.Width(50));
            float speed = Patches.NoclipFly.FlySpeed;
            float newSpd = GUILayout.HorizontalSlider(speed, 1f, 50f, GUILayout.Width(200));
            GUILayout.Label($"{newSpd:F1}", GUILayout.Width(50));
            if (Mathf.Abs(newSpd - speed) > 0.5f)
                Patches.NoclipFly.FlySpeed = Mathf.Round(newSpd * 10f) / 10f;
            GUILayout.EndHorizontal();
            EndSection();

            DrawSection("快速传送 [F7]", 4);
            Patches.TeleportHelper.DrawTeleportTab(cw);
            EndSection();
        }

        // ======================== 钓鱼/任务标签 ========================

        private static void DrawFishQuestTab(float cw)
        {
            DrawSection("自动钓鱼", 7);
            Patches.AutoFish.DrawTab();
            EndSection();

            GUILayout.Space(6f);

            DrawSection("任务辅助", 7);
            Patches.AutoQuest.DrawTab();
            EndSection();
        }

        // ================================================================
        //  美化 UI 控件
        // ================================================================

        private static Color _sectionAccent;

        private static void DrawSection(string title, int tabIndex)
        {
            _sectionAccent = _tabColors[tabIndex];
            var old = GUI.color;
            // 左侧色条
            GUI.color = _sectionAccent;
            GUILayout.Label("", GUILayout.Height(2));
            GUI.color = old;

            // 标题
            GUI.color = _sectionAccent;
            GUILayout.Label("  " + title, _sectionStyle ?? GUI.skin.box);
            GUI.color = old;

            GUILayout.BeginVertical();
        }

        private static void EndSection()
        {
            GUILayout.EndVertical();
            GUILayout.Space(6f);
        }

        private static void Toggle(string cat, string entry, string label)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Space(12);
            bool val = MelonPreferences.GetEntryValue<bool>(cat, entry);
            bool newVal = GUILayout.Toggle(val, label);
            if (newVal != val)
            {
                MelonPreferences.SetEntryValue(cat, entry, newVal);
                MelonPreferences.Save();
            }
            GUILayout.EndHorizontal();
        }

        private static void Slider(string cat, string entry, string label,
                                    float min, float max, string format,
                                    Func<float, string> displayFormatter)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Space(12);
            GUILayout.Label(label, GUILayout.Width(170));
            float val = MelonPreferences.GetEntryValue<float>(cat, entry);
            float newVal = GUILayout.HorizontalSlider(val, min, max, GUILayout.Width(180));
            string display = displayFormatter != null
                ? displayFormatter(newVal)
                : string.Format("{0:" + format + "}", newVal);
            GUILayout.Label(display, GUILayout.Width(90));
            float threshold = format == "F3" ? 0.001f : (format == "F2" ? 0.01f : 0.1f);
            if (Mathf.Abs(newVal - val) > threshold)
            {
                float rounded = format == "F3" ? Mathf.Round(newVal * 1000f) / 1000f
                    : (format == "F2" ? Mathf.Round(newVal * 100f) / 100f
                        : Mathf.Round(newVal * 10f) / 10f);
                MelonPreferences.SetEntryValue(cat, entry, rounded);
                MelonPreferences.Save();
            }
            GUILayout.EndHorizontal();
        }
    }
}
