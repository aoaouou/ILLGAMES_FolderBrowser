using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ILL_FolderBrowser;

/// <summary>
/// Shared implementation of an in-game subfolder browser for ILLGAMES titles.
/// The game itself only lists cards in UserData/chara/{male,female} root. We:
///   1) hook Il2CppSystem.IO.Directory.GetFiles so character/coordinate folders are
///      scanned recursively (this makes cards inside subfolders visible at all);
///   2) draw a small IMGUI window (toggled by a hotkey) listing the subfolders;
///   3) when a subfolder is chosen, only cards under that folder are kept in the list
///      by filtering the results returned to the game.
/// </summary>
internal static class FolderBrowserCore
{
    /// <summary>
    /// Logical design resolution. Window rects live in this space because GUI.matrix scales
    /// everything by Screen/1080; using raw Screen pixels would double-apply the scale and
    /// push the window partially off-screen on resolutions above 1080p.
    /// </summary>
    private const float DesignW = 1920f;
    private const float DesignH = 1080f;

    /// <summary>
    /// Keep the window inside the logical area derived from the current screen and the same
    /// scale factor used by the HiDPI matrix, so it can never end up off-screen.
    /// </summary>
    private static Rect ClampToLogicalArea(Rect r)
    {
        var scale = Math.Max(Screen.width / 1920f, Screen.height / 1080f);
        if (scale <= 0f || float.IsNaN(scale) || float.IsInfinity(scale)) scale = 1f;

        var logicalW = Screen.width / scale;
        var logicalH = Screen.height / scale;
        const float margin = 4f;

        if (r.width > logicalW - margin * 2) r.width = Math.Max(200f, logicalW - margin * 2);
        if (r.height > logicalH - margin * 2) r.height = Math.Max(150f, logicalH - margin * 2);
        r.x = Mathf.Clamp(r.x, margin, Math.Max(margin, logicalW - r.width - margin));
        r.y = Mathf.Clamp(r.y, margin, Math.Max(margin, logicalH - r.height - margin));
        return r;
    }

    private static Rect DefaultRect()
    {
        // Centered on screen, intentionally narrow (folder names are short and the list is
        // vertical). Rects live in the same logical space as the HiDPI matrix used below:
        // the addressable area is (Screen.width/scale) x (Screen.height/scale).
        const float w = 400f, h = 560f;

        var scale = Math.Max(Screen.width / 1920f, Screen.height / 1080f);
        if (scale <= 0f || float.IsNaN(scale) || float.IsInfinity(scale)) scale = 1f;

        var logicalW = Screen.width / scale;
        var logicalH = Screen.height / scale;

        var ww = Math.Min(w, Math.Max(200f, logicalW - 30f));
        var hh = Math.Min(h, Math.Max(200f, logicalH - 30f));
        var x = Math.Max(8f, (logicalW - ww) * 0.5f);
        var y = Math.Max(8f, (logicalH - hh) * 0.5f);
        return new Rect(x, y, ww, hh);
    }

    /// <summary>Convert the logical rect to real screen pixels, clamped on-screen.</summary>
    private static Rect ToScreen(Rect logical)
    {
        var scale = Math.Max(Screen.width / DesignW, Screen.height / DesignH);
        if (scale <= 0f || float.IsNaN(scale)) scale = 1f;

        var r = new Rect(logical.x * scale, logical.y * scale, logical.width * scale, logical.height * scale);

        const float margin = 6f;
        if (r.width > Screen.width - margin * 2) r.width = Screen.width - margin * 2;
        if (r.height > Screen.height - margin * 2) r.height = Screen.height - margin * 2;
        r.x = Mathf.Clamp(r.x, margin, Math.Max(margin, Screen.width - r.width - margin));
        r.y = Mathf.Clamp(r.y, margin, Math.Max(margin, Screen.height - r.height - margin));
        return r;
    }

    /// <summary>Convert a real screen-pixel rect back to logical units.</summary>
    private static Rect ToLogical(Rect screen)
    {
        var scale = Math.Max(Screen.width / DesignW, Screen.height / DesignH);
        if (scale <= 0f || float.IsNaN(scale)) scale = 1f;
        return new Rect(screen.x / scale, screen.y / scale, screen.width / scale, screen.height / scale);
    }

    private static ManualLogSource _log;
    private static ConfigEntry<bool> _enabled;
    private static ConfigEntry<KeyboardShortcut> _hotkey;
    private static string _gameRoot;

    private static readonly List<string> _roots = new();

    /// <summary>Currently selected subfolder per category ("" = whole root).</summary>
    private static readonly Dictionary<string, string> _selected = new();

    private static bool _windowOpen;
    private static Rect _winRect;
    private static Vector2 _scroll;
    private static string _activeCategory = "chara/female";

    private static readonly string[] Categories =
    {
        "chara/female",
        "chara/male",
        "coordinate/female",
        "coordinate/male",
    };

    internal static void Init(Harmony harmony, ConfigFile config, ManualLogSource log, string gameRoot, BasePlugin plugin)
    {
        _log = log;
        _gameRoot = gameRoot;
        _enabled = config.Bind("General", "Enabled", true, "Enable the subfolder browser.");
        _hotkey = config.Bind("General", "Toggle window hotkey",
            new KeyboardShortcut(KeyCode.R, KeyCode.LeftControl),
            "Press anywhere to show/hide the folder window.");

        foreach (var c in Categories)
            _selected[c] = "";

        if (!_enabled.Value) return;

        harmony.PatchAll(typeof(Hooks));

        // Attach to the plugin's own GameObject, exactly like ILL_CharaFilter does.
        // A standalone `new GameObject` can be destroyed/inactive across scene changes.
        if (!ClassInjector.IsTypeRegisteredInIl2Cpp(typeof(BrowserBehaviour)))
            ClassInjector.RegisterTypeInIl2Cpp(typeof(BrowserBehaviour));

        var behaviour = plugin.AddComponent<BrowserBehaviour>();
        behaviour.Log = log;
        behaviour.enabled = true;

        log.LogInfo("ILL_FolderBrowser ready (component attached to plugin).");
    }

    #region folder enumeration

    private static string RootAbs(string category) =>
        Path.Combine(_gameRoot, "UserData", category.Replace('/', Path.DirectorySeparatorChar));

    internal static IEnumerable<string> Subfolders(string category)
    {
        var root = RootAbs(category);
        if (!Directory.Exists(root)) return Array.Empty<string>();
        try
        {
            return Directory.GetDirectories(root, "*", SearchOption.AllDirectories)
                .Select(d => d.Substring(root.Length).TrimStart('\\', '/'))
                .Where(s => s.Length > 0)
                .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch { return Array.Empty<string>(); }
    }

    /// <summary>Absolute selected folder for a category, or null when whole root.</summary>
    private static string SelectedAbs(string category)
    {
        if (!_selected.TryGetValue(category, out var rel) || string.IsNullOrEmpty(rel)) return null;
        return Path.Combine(RootAbs(category), rel.Replace('/', Path.DirectorySeparatorChar));
    }

    #endregion

    #region hooks

    private static class Hooks
    {
        /// <summary>
        /// Make the game scan card folders recursively, and drop entries that are not
        /// inside the currently selected subfolder.
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Il2CppSystem.IO.Directory), nameof(Il2CppSystem.IO.Directory.GetFiles),
            new[] { typeof(string), typeof(string) })]
        private static bool GetFiles(string __0, string __1, ref Il2CppStringArray __result)
        {
            if (_enabled == null || !_enabled.Value) return true;

            var category = MatchCategory(__0);
            if (category == null) return true;

            // Only take over when a specific subfolder is selected. With no selection we
            // keep the vanilla behavior (root only), which avoids listing thousands of cards
            // on every startup scan and keeps the game responsive.
            var sel = SelectedAbs(category);
            if (sel == null)
            {
                _log?.LogDebug($"[GetFiles] pass-through {category}");
                return true;
            }

            try
            {
                var all = Directory.GetFiles(__0, __1, SearchOption.AllDirectories);
                var prefix1 = sel + Path.DirectorySeparatorChar;
                var prefix2 = sel + "/";
                all = all.Where(f => f.StartsWith(prefix1, StringComparison.OrdinalIgnoreCase)
                                     || f.StartsWith(prefix2, StringComparison.OrdinalIgnoreCase))
                         .ToArray();
                _log?.LogDebug($"[GetFiles] filtered {category} -> {all.Length} files in {sel}");
                __result = all;
                return false;
            }
            catch (Exception e)
            {
                _log?.LogWarning("[GetFiles] failed, falling back: " + e);
                return true;
            }
        }

        /// <summary>Map an absolute scanned path to one of our categories.</summary>
        private static string MatchCategory(string path)
        {
            try
            {
                var full = Path.GetFullPath(path).Replace('\\', '/').TrimEnd('/');
                foreach (var c in Categories)
                {
                    var abs = Path.GetFullPath(RootAbs(c)).Replace('\\', '/').TrimEnd('/');
                    if (string.Equals(full, abs, StringComparison.OrdinalIgnoreCase))
                        return c;
                }
            }
            catch { }
            return null;
        }
    }

    #endregion

    #region ui

    internal class BrowserBehaviour : MonoBehaviour
    {
        public BrowserBehaviour(IntPtr ptr) : base(ptr) { }

        // Instance fields: static state is unreliable across the IL2CPP/managed boundary.
        internal ManualLogSource Log;

        private void OnEnable() => Log?.LogInfo("[UI] behaviour enabled");
        private void OnDisable() => Log?.LogInfo("[UI] behaviour disabled");
        private void OnDestroy() => Log?.LogInfo("[UI] behaviour destroyed");

        private void Update()
        {
            try
            {
                if (_enabled == null || !_enabled.Value)
                {
                    if (Time.frameCount % 300 == 0) Log?.LogDebug("[UI] update running, disabled");
                    return;
                }
                if (_hotkey == null) return;
                if (_hotkey.Value.IsDown())
                {
                    _windowOpen = !_windowOpen;
                    Log?.LogInfo($"[UI] hotkey pressed -> open={_windowOpen}");
                    if (_windowOpen && _winRect.width < 10)
                        _winRect = DefaultRect();
                }
            }
            catch (Exception e) { Log?.LogError("[UI] update error: " + e); }
        }

        private void OnGUI()
        {
            if (!_windowOpen) return;
            try
            {
                // Mirrors ILL_CharaFilter's FilterUI.OnGUI exactly, including the HiDPI matrix
                // and Input axis reset, so placement matches the reference plugin.
                if (_winRect.width < 10f)
                {
                    var def = DefaultRect();
                    Log?.LogInfo($"[UI] DefaultRect -> {def.x:F0},{def.y:F0} {def.width:F0}x{def.height:F0}");
                    _winRect = def;
                }

                var prevSkin = GUI.skin;
                var prevMatrix = GUI.matrix;

                var scale = Math.Max(Screen.width / 1920f, Screen.height / 1080f);
                if (scale <= 0f || float.IsNaN(scale) || float.IsInfinity(scale)) scale = 1f;
                GUI.matrix *= Matrix4x4.Scale(new Vector3(scale, scale, 1f));

                var before = _winRect;
                // IMPORTANT: GUILayout.Window here returns the *content* rect in some IL2CPP
                // builds, not the window rect. Storing it back shrinks the window a little each
                // frame until it collapses to a tiny box. Use a throwaway variable instead, and
                // keep our own size; only the resize grip changes it.
                var contentRect = GUILayout.Window(0x46554C44, _winRect,
                    (GUI.WindowFunction)(id => DrawWindow(id)), "角色文件夹 / Card folders",
                    GUILayout.MinWidth(220f), GUILayout.MinHeight(260f));
                // Adopt the returned position (needed for dragging) but never the size: some
                // IL2CPP builds return the content rect, which would shrink the window every
                // frame until it collapses. Guard against absurd values too.
                if (Mathf.Abs(contentRect.x - _winRect.x) < 4000f && Mathf.Abs(contentRect.y - _winRect.y) < 4000f)
                {
                    _winRect.x = contentRect.x;
                    _winRect.y = contentRect.y;
                }
                if (Time.frameCount % 180 == 0)
                    Log?.LogInfo($"[UI] before={before.width:F0}x{before.height:F0} content={contentRect.width:F0}x{contentRect.height:F0} kept={_winRect.width:F0}x{_winRect.height:F0} scale={scale:F2}");

                if (_winRect.Contains(Event.current.mousePosition))
                    Input.ResetInputAxes();

                GUI.matrix = prevMatrix;
                GUI.skin = prevSkin;
            }
            catch (Exception e) { Log?.LogError("[UI] ongui error: " + e); }
        }

        private static void DrawWindow(int id)
        {
            // Category tabs wrapped into rows sized to the current window width.
            var avail = _winRect.width - 24f;
            var perRow = Math.Max(1, Mathf.FloorToInt(avail / 150f));
            var i = 0;
            foreach (var c in Categories)
            {
                if (i % perRow == 0) GUILayout.BeginHorizontal();
                var parts = c.Split('/');
                var label = (parts[0] == "chara" ? "角色 Chara " : "服装 Coord ") + (parts[1] == "female" ? "女 Female" : "男 Male");
                var on = _activeCategory == c;
                if (GUILayout.Toggle(on, label, GUI.skin.button) && !on)
                {
                    _activeCategory = c;
                    _scroll = Vector2.zero;
                }
                i++;
                if (i % perRow == 0 || i == Categories.Length) GUILayout.EndHorizontal();
            }

            var cur = _selected.TryGetValue(_activeCategory, out var r) ? r : "";
            GUILayout.Label("当前 / Current: " + (string.IsNullOrEmpty(cur) ? "(全部 / all)" : cur));

            // Scroll area leaves room for the button row and the resize grip below it.
            var scrollH = Mathf.Max(80f, _winRect.height - 190f);
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(scrollH));
            if (GUILayout.Button("(全部 / all)"))
            {
                _selected[_activeCategory] = "";
                Refresh();
            }
            var subs = Subfolders(_activeCategory).ToList();
            if (subs.Count == 0)
                GUILayout.Label("(无子文件夹 / none)");
            foreach (var d in subs)
            {
                var depth = d.Count(ch => ch == '/' || ch == '\\');
                var name = d.Split('\\', '/').Last();
                var prefix = (cur == d ? "▶ " : new string(' ', Math.Min(depth, 4) * 2));
                if (GUILayout.Button(prefix + name, GUILayout.ExpandWidth(true)))
                {
                    _selected[_activeCategory] = d;
                    Refresh();
                }
            }
            GUILayout.EndScrollView();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("打开 / Open")) OpenFolder();
            if (GUILayout.Button("刷新 / Refresh")) Refresh();
            GUILayout.EndHorizontal();

            // Resize grip in the true bottom-right corner, clear of the buttons above it.
            const float gripSize = 26f;
            var grip = new Rect(_winRect.width - gripSize - 2f, _winRect.height - gripSize - 2f,
                gripSize, gripSize);
            var oldColor = GUI.color;
            GUI.color = _resizing ? Color.yellow : new Color(1f, 1f, 1f, 0.85f);
            GUI.Box(grip, "◢");
            GUI.color = oldColor;

            var ev = Event.current;
            if (ev.type == EventType.MouseDown && grip.Contains(ev.mousePosition))
            {
                _resizing = true;
                ev.Use();
            }
            else if (ev.type == EventType.MouseDrag && _resizing)
            {
                _winRect.width = Mathf.Clamp(_winRect.width + ev.delta.x, 240f, 1200f);
                _winRect.height = Mathf.Clamp(_winRect.height + ev.delta.y, 300f, 1200f);
                ev.Use();
            }
            else if (ev.type == EventType.MouseUp && _resizing)
            {
                _resizing = false;
                ev.Use();
            }
            else if (ev.type == EventType.MouseUp)
            {
                _resizing = false;
            }

            GUI.DragWindow(new Rect(0f, 0f, Mathf.Max(0f, _winRect.width - 30f), 20f));
        }

        private static bool _resizing;

        private static void OpenFolder()
        {
            try
            {
                var p = SelectedAbs(_activeCategory) ?? RootAbs(_activeCategory);
                System.Diagnostics.Process.Start("explorer.exe", $"\"{p}\"");
            }
            catch (Exception e) { _log?.LogWarning("open failed: " + e.Message); }
        }

        /// <summary>Force the game to rebuild its card lists using the new filter.</summary>
        private static void Refresh()
        {
            // The game rescans on list open; nothing else needed here.
            _log?.LogDebug("folder selection changed -> " + _activeCategory);
        }
    }

    #endregion
}
