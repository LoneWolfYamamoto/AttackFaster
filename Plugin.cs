// AttackFaster 1.1.0 - Attack Faster with Any Weapon.
//
// Plays the attack motions of the main player faster, for all 14 weapons, each with its own speed (1 to 5; the defaults are 1.5
// for melee weapons and 1.3 for the bow and the bowguns). Reloading gets the weapon's speed too, unless that is
// switched off. Charging and morphing have settings of their own and keep the game's speed unless they are changed. Moving,
// evading, guarding, items, slinger and clutch claw are never changed.
// The bow and the bowguns shoot, charge and reload with the upper body alone while the legs aim or walk: then only the upper
// body gets faster.
//
// The files:
//   Plugin.cs     this file: start and stop, what happens every frame, the settings screen, the log
//   Actions.cs    which actions count as attacks (lists of the game's own action names) and the table made from them
//   Config.cs     the settings
//   SpeedHook.cs  the hook on the game's function that sets the motion speed, and how the speed is changed
//   Mem.cs        safe reads
//
// Safety: works only on game build 421810, and only when the function and the code that calls it are found by their bytes
// exactly once. Anything else: one line in the log, nothing is hooked and nothing is changed.
//
// With DualBladesSpeed: while that mod is loaded and on, this mod leaves the dual blades to it.
// With SnsClawInstant and TravelQuick: they lock the speed of a few actions that are not in the lists here.
//
// Note: menu mods read the private field _config (Enabled and the Speed... settings) by name; keep these names.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using ImGuiNET;
using Ui = EmbeddedModMenu.Ui;
using SharpPluginLoader.Core;
using SharpPluginLoader.Core.Configuration;
using SharpPluginLoader.Core.Entities;
using SharpPluginLoader.Core.Memory;

namespace AttackFaster
{
    public class Plugin : IPlugin
    {
        public string Name => "AttackFaster";
        public string Author => "LoneWolfYamamoto";
        private const string Ver = "1.1.0";
        private const uint Build421810 = 0x66D13CB6;   // PE timestamp of game build 421810

        // "set the motion speed" (object, speed), the whole function
        private const string SetterPattern =
            "48 8B 81 70 04 00 00 48 05 38 01 00 00 74 2C F3 0F 11 48 6C 48 8B 81 68 04 00 00 F3 0F 11 88 1C 01 00 00 " +
            "F3 0F 11 88 CC 02 00 00 F3 0F 11 88 7C 04 00 00 F3 0F 11 88 2C 06 00 00 C3";
        // its call in the player update: the product of the factors, the store, the call, the layers for parts of the body, and
        // the factor going back to 1. It shows that the offsets used in SpeedHook.cs are right for this build.
        private const string CallerPattern =
            "F3 41 0F 10 8E 88 E1 00 00 49 8B CE F3 41 0F 59 8E 80 E1 00 00 F3 41 0F 59 8E 8C E1 00 00 F3 0F 59 8F 84 00 00 00 " +
            "F3 41 0F 59 8E F8 B2 00 00 F3 41 0F 11 8E 7C E1 00 00 E8 ? ? ? ? F3 41 0F 10 B6 90 E1 00 00 33 D2 " +
            "F3 41 0F 59 B6 80 E1 00 00 49 8B CE F3 0F 59 B7 EC 01 00 00 F3 41 0F 59 B6 F8 B2 00 00 0F 28 D6 E8 ? ? ? ? " +
            "0F 28 D6 41 8B D5 49 8B CE E8 ? ? ? ? 0F 28 D6 BA 02 00 00 00 49 8B CE E8 ? ? ? ? 0F 28 D6 BA 03 00 00 00 49 8B CE " +
            "E8 ? ? ? ? 41 C7 86 80 E1 00 00 00 00 80 3F";
        private const int CallerCall = 0x38;           // the E8 of the call inside CallerPattern

        private Config _config;
        private readonly SpeedHook _speed = new();
        private SetMotionSpeedFn _hookFn;              // keeps the delegate alive as long as the plugin
        private Hook<SetMotionSpeedFn> _hook;
        private bool _ready;
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private double Now => _clock.Elapsed.TotalSeconds;

        public PluginData Initialize() => new PluginData();

        // ---------- start and stop ----------
        public void OnImGuiFreeRender() => EmbeddedModMenu.EmbeddedMenu.Draw();

        public void OnLoad()
        {
            EmbeddedModMenu.EmbeddedMenu.Attach(this);
            try
            {
                LoadConfig();
                _cfgGuard = new ConfigGuard(BeforeConfigUnload);
                _seen.Update(_config);
                if (_config.WriteLog) OpenLog();
                string off = Install();
                _ready = off == null;
                _state = _ready ? State.Waiting : State.Off;
                string msg = _ready ? $"{Ver} on" : $"{Ver} is OFF, nothing is changed: {off}";
                if (_ready) Log.Info($"[AttackFaster] {msg}"); else Log.Warn($"[AttackFaster] {msg}");
                Write($"AttackFaster {msg}");
                Write("settings: " + Describe());
            }
            catch (Exception e)
            {
                _ready = false;
                _state = State.Off;
                _config ??= new Config();
                try { Log.Error($"[AttackFaster] start failed, nothing is changed: {e.GetType().Name}: {e.Message}"); } catch { }
            }
        }

        // null when the hook is in place, otherwise why not
        private string Install()
        {
            long exe = 0;
            try { exe = Process.GetCurrentProcess().MainModule?.BaseAddress.ToInt64() ?? 0; } catch { }
            uint stamp = 0;
            if (exe != 0 && Mem.TryRead(exe + 0x3C, out int lfanew) && lfanew > 0 && lfanew < 0x1000) Mem.TryRead(exe + lfanew + 8, out stamp);
            if (stamp != Build421810) return $"the game is not version 15.23 (build 421810); its exe has the timestamp 0x{stamp:X8}";

            var callers = PatternScanner.Scan(CallerPattern) ?? new List<nint>();
            if (callers.Count != 1) return $"the hunter's motion speed code was found {callers.Count} times instead of once";
            var setters = PatternScanner.Scan(SetterPattern) ?? new List<nint>();
            if (setters.Count != 1)
                return $"the function that sets the motion speed was found {setters.Count} times instead of once" +
                       (setters.Count == 0 ? " (another mod hooks it, or this DLL was replaced while the game was running: restart the game)" : "");
            long setter = setters[0], call = callers[0] + CallerCall;
            if (!Mem.TryRead(call + 1, out int rel) || call + 5 + rel != setter) return "the hunter's motion speed code calls another function than expected";

            _hookFn = _speed.OnSetMotionSpeed;
            _hook = Hook.Create<SetMotionSpeedFn>(setter, _hookFn);
            _speed.SetOriginal(_hook.Original);
            _speed.Exe = exe;
            Write($"hook on exe+0x{setter - exe:X}, called by the player update at exe+0x{call - exe:X}");
            return _hook.IsEnabled ? null : "the hook could not be switched on";
        }

        // May run on another thread than the game's, but never at the same time as OnUpdate (the loader holds one lock for both).
        // The game writes its own speed again in the next frame, so there is nothing else to put back.
        public void OnUnload()
        {
            EmbeddedModMenu.EmbeddedMenu.Detach();
            _ready = false;
            _speed.Table = null;
            _speed.LogOn = false;
            try { _hook?.Disable(); } catch { }
            try { _cfgGuard?.Dispose(); } catch { }
            try { Summary("unload"); Write("unload: the hook is off"); } catch { }
            CloseLog();
        }

        // ---------- config ----------
        private readonly ConfigSeen _seen = new();
        private double _saveAt = -1;
        private volatile bool _saveBroken;
        private ConfigGuard _cfgGuard;
        private volatile bool _unloading;

        private void LoadConfig()
        {
            try { _config = ConfigManager.GetConfig<Config>(this) ?? throw new InvalidDataException("empty"); }
            catch (Exception e)
            {
                _config = new Config();
                _saveBroken = true;
                Log.Warn($"[AttackFaster] could not read AttackFaster.json: the defaults are used and the file is NOT overwritten: {e.Message}");
                return;
            }
            var bad = new List<string>();
            foreach (var _ in SpeedTable.Overrides(_config.ActionSpeeds, bad)) { }
            if (bad.Count > 0) Log.Warn($"[AttackFaster] ActionSpeeds: ignored {string.Join(", ", bad)} (write \"Weapon:ACTION\" or \"Weapon:number\", for example \"LongSword:FINISH_ATTACK\")");
            _config.ClampAll();
            SaveConfig();   // writes the file with every setting
        }

        private void SaveConfig()
        {
            if (_saveBroken) return;
            try { ConfigManager.SaveConfig<Config>(this); }
            catch (Exception e) { Error("saving AttackFaster.json", e); }
        }

        // SharpPluginLoader saves the cached config typed as IConfig when it unloads the plugin (Name and Version only). It
        // disposes the plugin's IDisposable fields first, so this guard saves the full file and takes it out of the cache.
        private sealed class ConfigGuard : IDisposable
        {
            private Action _a;
            public ConfigGuard(Action a) { _a = a; }
            public void Dispose() { var a = _a; _a = null; try { a?.Invoke(); } catch { } }
        }

        private void BeforeConfigUnload()
        {
            if (_unloading) return;
            _unloading = true;
            SaveConfig();
            try
            {
                var f = typeof(ConfigManager).GetField("Configs", BindingFlags.NonPublic | BindingFlags.Static);
                if (f?.GetValue(null) is IDictionary d && d.Contains(Author + ":" + Name)) d.Remove(Author + ":" + Name);
            }
            catch { }
        }

        // ---------- every frame (the game thread) ----------
        private enum State { Off, Waiting, Disabled, DualBladesLeft, On }
        private volatile State _state = State.Off;     // shown on the settings screen
        private volatile int _weaponNow = -1;          // shown on the settings screen

        private ActionNames _names, _upperNames;
        private readonly long[] _listNow = new long[ActionNames.MaxCount];
        private double _readAgainAt, _readUpperAgainAt, _otherModAt;
        private string _lastWhy, _lastUpperWhy;
        private bool _dualBladesSpeedOn;
        private bool _tableStale = true;
        private volatile bool _weaponChanged, _questEnded;
        private int _faultsSeen;
        private readonly HashSet<string> _notesWritten = new();

        public void OnUpdate(float deltaTime)
        {
            EmbeddedModMenu.EmbeddedMenu.Update();
            try
            {
                if (_config == null || _unloading) return;
                WatchSettings();
                if (!_ready) return;
                _speed.Beat();
                long player = 0;
                try { player = Player.MainPlayer?.Instance ?? 0; } catch { player = 0; }
                Tick(player);
                if (_w != null) WriteActions();
                if (_questEnded) { _questEnded = false; Summary("quest end"); }
            }
            catch (Exception e)
            {
                _speed.Table = null;   // the game's own speed until the next frame without an error
                _tableStale = true;
                Error("OnUpdate", e);
            }
        }

        private void WatchSettings()
        {
            double now = Now;
            if (_seen.Update(_config))
            {
                _tableStale = true;
                _saveAt = now + 1.5;   // once the last change is 1.5 s old
                if (_config.WriteLog && _w == null) OpenLog();
                Write("settings: " + Describe());
                if (!_config.WriteLog && _w != null) { Summary("log off"); CloseLog(); }
                _speed.LogOn = _w != null;
            }
            if (_saveAt >= 0 && now >= _saveAt) { _saveAt = -1; SaveConfig(); }
        }

        private void Tick(long player)
        {
            double now = Now;
            if (_speed.RestoreLeftOver()) Write("the game stopped setting the hunter's speed (cutscene): its own value was put back");
            if (_speed.Faults != _faultsSeen)
            {
                _faultsSeen = _speed.Faults;
                Error("the speed hook", new InvalidOperationException(_speed.Fault));
                if (_speed.Stopped)
                {
                    _speed.Table = null;
                    _ready = false;
                    _state = State.Off;
                    Log.Warn("[AttackFaster] stopped until the game is restarted because of repeated errors; everything plays at the game's own speed");
                    return;
                }
            }

            if (player != _speed.Player)
            {
                _speed.Table = null;
                _speed.SetPlayer(player);
                Forget();
            }
            if (player == 0) { _state = State.Waiting; _weaponNow = -1; return; }

            CheckActionList(player, now);
            CheckUpperList(player, now);
            if (now >= _otherModAt)
            {
                _otherModAt = now + 1.0;
                bool on = DualBladesSpeedOn();
                if (on != _dualBladesSpeedOn)
                {
                    _dualBladesSpeedOn = on;
                    _tableStale = true;
                    string s = on ? "DualBladesSpeed is on: the dual blades are left to it" : "DualBladesSpeed is off: the dual blades are sped up by this mod";
                    Write(s);
                    if (_notesWritten.Add(s)) Log.Info("[AttackFaster] " + s);
                }
            }

            _weaponNow = _names?.Weapon ?? -1;
            State state = !_config.Enabled ? State.Disabled
                        : _names == null ? State.Waiting
                        : _names.Weapon == Weapons.DualBlades && _dualBladesSpeedOn ? State.DualBladesLeft
                        : State.On;
            if (state != State.On) _speed.Table = null;
            else if (_tableStale || _speed.Table == null)
            {
                var notes = _w != null ? new List<string>() : null;
                _speed.Table = SpeedTable.Build(_names, _config, notes, _upperNames);
                _speed.UpperTable = _upperNames == null ? null : SpeedTable.Build(_upperNames, _config, notes, _names);
                _tableStale = false;
                if (notes != null) foreach (var n in notes) Write(n);
            }
            if (state != _state) Write($"state: {_state} -> {state}{(_names != null ? $" ({Weapons.All[_names.Weapon].Key})" : "")}");
            _state = state;
        }

        private void Forget()
        {
            _names = _upperNames = null;
            _speed.Names = _speed.UpperNames = null;
            _tableStale = true;
            _readAgainAt = _readUpperAgainAt = 0;
        }

        // Reads the names of the weapon's actions when the list of the player is a new one. The list is compared as a whole
        // every frame (one read), so a table is never used with another weapon's actions.
        private void CheckActionList(long player, double now)
        {
            long list = 0; int count = 0;
            bool ok = Mem.TryRead(player + SpeedHook.ActionList, out list) && Mem.Plausible(list) &&
                      Mem.TryRead(player + SpeedHook.ActionCount, out count) && count >= ActionNames.MinCount && count <= ActionNames.MaxCount &&
                      Mem.TryReadPointers(list, _listNow, count);
            bool same = ok && !_weaponChanged && _names != null && _names.List == list && _names.Actions.Length == count &&
                        _names.Actions.AsSpan().SequenceEqual(_listNow.AsSpan(0, count));
            if (same) return;
            if (_names != null || _weaponChanged)
            {
                _weaponChanged = false;
                _speed.Table = null;
                if (_names != null) Summary($"weapon {Weapons.All[_names.Weapon].Key} put away");
                Forget();
            }
            if (!ok || now < _readAgainAt) return;
            _readAgainAt = now + 0.5;
            _names = ActionNames.From(list, _listNow.AsSpan(0, count).ToArray(), ReadNames(count), out string why);
            _speed.Names = _names;
            if (_names != null) { _lastWhy = null; return; }
            if (why == _lastWhy) return;
            _lastWhy = why;
            Note($"the weapon's action list is not as expected, so nothing is sped up: {why}");
        }

        // The same for the actions of the upper body. They are only used together with the list above, and only when both belong
        // to the same weapon. When something is wrong here, the whole body's actions stay sped up.
        private void CheckUpperList(long player, double now)
        {
            if (_names == null) return;
            long list = 0; int count = 0;
            bool ok = Mem.TryRead(player + SpeedHook.UpperList, out list) && Mem.Plausible(list) &&
                      Mem.TryRead(player + SpeedHook.UpperCount, out count) && count >= ActionNames.UpperMinCount && count <= ActionNames.UpperMaxCount &&
                      Mem.TryReadPointers(list, _listNow, count);
            if (ok && _upperNames != null && _upperNames.List == list && _upperNames.Actions.Length == count &&
                _upperNames.Actions.AsSpan().SequenceEqual(_listNow.AsSpan(0, count))) return;
            if (_upperNames != null)
            {
                _upperNames = _speed.UpperNames = null;
                _speed.UpperTable = null;
                _tableStale = true;
                _readUpperAgainAt = 0;
            }
            if (!ok || now < _readUpperAgainAt) return;
            _readUpperAgainAt = now + 0.5;
            var names = ActionNames.From(list, _listNow.AsSpan(0, count).ToArray(), ReadNames(count), out string why, upper: true);
            if (names != null && names.Weapon != _names.Weapon) why = $"it belongs to weapon {names.Weapon}, the other list to weapon {_names.Weapon}";
            if (why == null) _lastUpperWhy = null;
            else
            {
                if (why != _lastUpperWhy) Note($"the list of the upper body's actions is not as expected, so shots while aiming or walking are not sped up: {why}");
                _lastUpperWhy = why;
                return;
            }
            _upperNames = _speed.UpperNames = names;
            _tableStale = true;
        }

        // the names of the actions in _listNow; null = not readable
        private string[] ReadNames(int count)
        {
            var full = new string[count];
            for (int i = 0; i < count; i++)
                if (Mem.Plausible(_listNow[i]) && Mem.TryRead(_listNow[i] + 0x20, out long text)) full[i] = Mem.TryReadName(text);
            return full;
        }

        private void Note(string s)
        {
            Write(s);
            if (_notesWritten.Add(s) && _notesWritten.Count < 10) Log.Warn("[AttackFaster] " + s);
        }

        // DualBladesSpeed (by the same author) is found by its name; its switch is the property Enabled of its field _config. When
        // the switch cannot be read, the dual blades are left to it.
        private static bool DualBladesSpeedOn()
        {
            IPlugin other;
            try { other = IPlugin.GetInstance("DualBladesSpeed"); } catch { return false; }
            if (other == null) return false;
            try
            {
                var config = other.GetType().GetField("_config", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)?.GetValue(other);
                return config?.GetType().GetProperty("Enabled")?.GetValue(config) is not bool on || on;
            }
            catch { return true; }
        }

        public void OnWeaponChange(Player player, WeaponType weaponType, int weaponId)
        {
            try
            {
                if (player == null || player.Instance != _speed.Player) return;
                _speed.Table = null;
                _weaponChanged = true;
            }
            catch (Exception e) { Error("OnWeaponChange", e); }
        }

        public void OnQuestLeave(int questId)
        {
            _questEnded = true;   // written by the next OnUpdate, the only reader of the hook's record
        }

        // ---------- settings screen (drawn inside the loader's menu or a menu mod; the render thread) ----------
        // in the game's own order; the numbers are the game's weapon numbers
        private static readonly (int weapon, string en, string ja)[] Rows =
        {
            (0, "Great Sword", "大剣"), (3, "Long Sword", "太刀"), (1, "Sword & Shield", "片手剣"), (2, "Dual Blades", "双剣"),
            (4, "Hammer", "ハンマー"), (5, "Hunting Horn", "狩猟笛"), (6, "Lance", "ランス"), (7, "Gunlance", "ガンランス"),
            (8, "Switch Axe", "スラッシュアックス"), (9, "Charge Blade", "チャージアックス"), (10, "Insect Glaive", "操虫棍"),
            (13, "Light Bowgun", "ライトボウガン"), (12, "Heavy Bowgun", "ヘビィボウガン"), (11, "Bow", "弓"),
        };

        private string T(string en, string ja) => _config.Japanese ? ja : en;

        public void OnImGuiRender()
        {
            var c = _config;
            if (c == null || _unloading) return;
            try { DrawSettings(c); }
            catch (Exception e) { Error("the settings screen", e); }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void DrawSettings(Config c)
        {
            ImGui.PushID("AttackFaster");
            try { DrawRows(c); }
            finally { ImGui.PopID(); }
        }

        private static readonly Config Defaults = new();
        private static readonly int[] Melee = { 0, 3, 1, 2, 4, 5, 6, 7, 8, 9, 10 }, Ranged = { 13, 12, 11 };

        // no Begin, Push or table calls in here, so nothing is left open when a line throws
        private void DrawRows(Config c)
        {
            bool ja = c.Japanese;
            if (!Ui.InMenu)
            {
                bool on = c.Enabled;
                if (Ui.Check("enabled", Ui.Enabled(ja), ref on)) c.Enabled = on;
            }
            Ui.Note(StateText());
            if (_saveBroken) Ui.Warn(T("The settings file could not be read, so changes are lost when you close the game.",
                                       "設定ファイルが読めなかったので、変えた所はゲームを閉じるまでです。"));
            ImGui.Spacing();

            // the two sliders set all weapons of their kind at once
            DrawKind(c, "melee", T("Melee weapons", "近接武器"), Melee);
            DrawKind(c, "ranged", T("Bow and Bowguns", "弓とボウガン"), Ranged);
            bool draw = c.DrawAttacks;
            if (Ui.Check("draw", T("Draw and jump attacks", "抜刀とジャンプの攻撃も"), ref draw,
                         T("Attacks that draw the weapon and plain jump attacks get faster too.", "武器を抜く攻撃と、ふつうのジャンプ攻撃も速くします。"))) c.DrawAttacks = draw;
            bool reloads = c.Reloads;
            if (Ui.Check("reloads", T("Reloading", "リロードも"), ref reloads,
                         T("Reloading gets the weapon's speed too: the bowguns, the bow's coatings, the Gunlance, and the phials of the Switch Axe and the Charge Blade." +
                           " When off, the minimum reload speed under Advanced counts.",
                           "リロードも武器の速さにします。ボウガン、弓のビン、ガンランス、スラッシュアックスとチャージアックスのビンに効きます。" +
                           "オフにすると、「くわしい設定」の最低の速さになります。"))) c.Reloads = reloads;

            ImGui.Spacing();
            if (Ui.Fold("each", T("Each weapon", "武器ごとの速さ")))
            {
                foreach (var (weapon, en, name) in Rows)
                {
                    float v = c.GetSpeed(weapon);
                    if (Slider("w" + weapon, T(en, name), ref v, Defaults.GetSpeed(weapon))) c.SetSpeed(weapon, v);
                }
            }
            if (Ui.Fold("advanced", Ui.Advanced(ja)))
            {
                float s = Config.Clamp(c.ChargeSpeed);
                if (Slider("charge", T("Charging", "溜め"), ref s, Defaults.ChargeSpeed, T("Holding a charge, with every weapon that has one.", "溜めの構えの速さです。溜めのある武器すべてに効きます。"))) c.ChargeSpeed = s;
                s = Config.Clamp(c.ReloadSpeed);
                if (Slider("reload", T("Minimum reload speed", "リロードの最低の速さ"), ref s, Defaults.ReloadSpeed, T("Reloading is never slower than this. It counts when the weapon's speed is lower, or when Reloading above is off.", "武器の速さがこれより遅いときや、「リロードも」がオフのときの速さです。"))) c.ReloadSpeed = s;
                s = Config.Clamp(c.MorphSpeed);
                if (Slider("morph", T("Morphing", "変形"), ref s, Defaults.MorphSpeed, T("The Switch Axe changing form without an attack.", "スラッシュアックスの、攻撃をともなわない変形です。"))) c.MorphSpeed = s;
                bool log = c.WriteLog;
                if (Ui.Check("log", Ui.LogLabel(ja), ref log, Ui.LogHelp(ja))) c.WriteLog = log;
            }
            ImGui.Spacing();
            if (Ui.Reset(ja))
            {
                for (int i = 0; i < Weapons.Count; i++) c.SetSpeed(i, Defaults.GetSpeed(i));
                c.DrawAttacks = Defaults.DrawAttacks;
                c.Reloads = Defaults.Reloads;
                c.ChargeSpeed = Defaults.ChargeSpeed;
                c.ReloadSpeed = Defaults.ReloadSpeed;
                c.MorphSpeed = Defaults.MorphSpeed;
            }
        }

        // one slider for several weapons. When their speeds differ it says so, and changes nothing until the player moves it
        private void DrawKind(Config c, string id, string label, int[] weapons)
        {
            float v = c.GetSpeed(weapons[0]);
            bool same = true;
            foreach (int w in weapons) same &= c.GetSpeed(w) == v;
            if (!same) v += 0.0001f;   // so that entering exactly the first weapon's speed counts as a change too
            string help = T("Sets all of them at once. x1 is the game's own speed.", "まとめて変えます。1 倍はゲームのままの速さです。");
            if (Slider(id, label, ref v, Defaults.GetSpeed(weapons[0]), help, same ? null : T("different", "ばらばら")))
                foreach (int w in weapons) c.SetSpeed(w, v);
        }

        // a slider from x1 to x5 in steps of 0.05
        private bool Slider(string id, string label, ref float v, float normal, string help = null, string text = null)
        {
            string n = normal.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            if (!Ui.Slider(id, label, ref v, Config.MinSpeed, Config.MaxSpeed, text ?? T("x%.3g", "%.3g 倍"), Ui.Default(_config.Japanese, T("x" + n, n + " 倍")), help)) return false;
            v = Config.Clamp(MathF.Round(v * 20f) / 20f);
            return true;
        }

        private string StateText()
        {
            switch (_state)
            {
                case State.On:
                    int w = _weaponNow;
                    foreach (var (weapon, en, name) in Rows)
                        if (weapon == w) return T($"You hold the {en}: x{_config.GetSpeed(w):0.##}.", $"いまの武器は{name}：{_config.GetSpeed(w):0.##} 倍。");
                    return T("Working.", "働いています。");
                case State.Waiting: return T("Waiting for your hunter.", "ハンターが出るのを待っています。");
                case State.Disabled: return T("Off. Everything plays at the game's own speed.", "切ってあります。すべてゲームのままの速さです。");
                case State.DualBladesLeft: return T("Your Dual Blades are left to the mod Dual Blades Speed, which is on.", "双剣は、入っている MOD「双剣の攻撃を速く」に任せています。");
                default: return T("Stopped, nothing is changed. SharpPluginLoader's log says why.", "止まっていて、何も変えていません。わけは SharpPluginLoader の記録に出ています。");
            }
        }

        // ---------- log ----------
        private volatile StreamWriter _w;
        private readonly object _logLock = new();
        private int _errors;
        private bool _logFailed;

        private void OpenLog()
        {
            if (_logFailed) return;
            try
            {
                var exe = Process.GetCurrentProcess().MainModule?.FileName;
                var root = exe != null ? Path.GetDirectoryName(exe) : Environment.CurrentDirectory;
                var dir = Path.Combine(root, "nativePC", "plugins", "CSharp", "AttackFaster", "logs");
                Directory.CreateDirectory(dir);
                var fs = new FileStream(Path.Combine(dir, $"AttackFaster_{DateTime.Now:yyyy-MM-dd_HHmmss}.log"), FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                _w = new StreamWriter(fs, new UTF8Encoding(false)) { AutoFlush = true };
                _speed.LogOn = true;
                Write($"AttackFaster {Ver} log");
            }
            catch (Exception e) { _w = null; _logFailed = true; Log.Warn($"[AttackFaster] could not open its own log file: {e.Message}"); }
        }

        private void CloseLog()
        {
            lock (_logLock) { try { _w?.Dispose(); } catch { } _w = null; }
        }

        private void Write(string s)
        {
            if (_w == null) return;
            lock (_logLock) { try { _w?.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {s}"); } catch { } }
        }

        // unexpected errors: the first ones are written, then they are only counted
        private void Error(string where, Exception e)
        {
            int n = System.Threading.Interlocked.Increment(ref _errors);
            if (n <= 20) Write($"ERROR in {where}: {e.GetType().Name}: {e.Message}\n{e.StackTrace}");
            try
            {
                if (n <= 3) Log.Error($"[AttackFaster] error in {where}: {e.GetType().Name}: {e.Message}");
                else if (n == 4) Log.Error("[AttackFaster] more errors; they are not written until the game is restarted");
            }
            catch { }
        }

        private string Describe()
        {
            var sb = new StringBuilder($"Enabled {_config.Enabled};");
            foreach (var (weapon, _, _) in Rows) sb.Append($" {Weapons.All[weapon].Key} x{_config.GetSpeed(weapon):0.##}");
            sb.Append($"; DrawAttacks {_config.DrawAttacks}, reloads {_config.Reloads}, charge x{_config.ChargeSpeed:0.##}, reload at least x{_config.ReloadSpeed:0.##}, morph x{_config.MorphSpeed:0.##}, " +
                      $"single actions {_config.ActionSpeeds?.Count ?? 0}");
            return sb.ToString();
        }

        // totals since the start, for the summary: [0] actions at the game's speed, [1] sped-up actions, [2] and [3] the same for
        // the upper body
        private readonly long[] _sumActions = new long[4], _sumFrames = new long[4], _sumSlow = new long[4], _sumOther = new long[4];
        private readonly double[] _sumMotion = new double[4], _sumSpeedSeconds = new double[4];

        // one line per action the hunter did: the proof of what was changed and what was not
        private void WriteActions()
        {
            while (_speed.Take(out var p))
            {
                int k = (p.Multiplier != 1f ? 1 : 0) + (p.Upper ? 2 : 0);
                _sumActions[k]++;
                _sumFrames[k] += p.Frames;
                _sumSlow[k] += p.SlowFrames;
                _sumOther[k] += p.OtherSpeedFrames;
                _sumMotion[k] += p.Motion;
                _sumSpeedSeconds[k] += p.SpeedSeconds;
                string name = p.Set == SpeedHook.WeaponActionSet && p.Names != null ? $"{Weapons.All[p.Names.Weapon].Key}:{p.Names.NameOf(p.Id)}" : "";
                Write($"{(p.Multiplier != 1f ? "FASTER" : "normal")} {(p.Upper ? "upper body " : "")}{p.Set}:{p.Id} {name} x{p.Multiplier:0.##}  {p.Frames} frames {p.Seconds:0.00} s  " +
                      $"game speed {p.GameMin:0.###}..{p.GameMax:0.###}  written {p.WrittenMin:0.###}..{p.WrittenMax:0.###}" +
                      (p.SlowFrames > 0 ? $"  slow frames (hit-stop) {p.SlowFrames}" : "") +
                      (p.OtherSpeedFrames > 0 ? $"  another speed was used on {p.OtherSpeedFrames} frames" : "") +
                      (p.MotionFrames > 0 && p.SpeedSeconds > 0 ? $"  motion {p.Motion:0.#} frames, {p.Motion / p.SpeedSeconds:0.#} per second at speed 1" : "") +
                      (p.Clock > 0 ? $"  waits between shots shorter by {p.Clock:0.00} s" : "") +
                      (p.Upper && name.Length > 0 ? "  (in ActionSpeeds: by name only)" : ""));
            }
        }

        private void Summary(string why)
        {
            if (_w == null) return;
            WriteActions();
            string Rate(int k) => _sumSpeedSeconds[k] > 0 ? $"{_sumMotion[k] / _sumSpeedSeconds[k]:0.0}" : "-";
            Write($"SUMMARY ({why}), since the start: speed set by the game for the hunter {_speed.Calls} times, {_speed.Changed} of them multiplied, {_speed.ChangedUpper} for the upper body only; " +
                  $"calls with another value {_speed.Others}; left-over speeds put back {_speed.Restores}; errors {_errors}; " +
                  $"hook thread {_speed.HookThread}, update thread {Environment.CurrentManagedThreadId}");
            foreach (int k in new[] { 1, 0, 3, 2 })
                Write($"    {(k % 2 == 1 ? "sped-up" : "normal ")} actions{(k > 1 ? " of the upper body" : "")} {_sumActions[k]}, frames {_sumFrames[k]}, slow frames (hit-stop) {_sumSlow[k]}, frames with another mod's speed {_sumOther[k]}, " +
                      $"motion frames per second at speed 1: {Rate(k)}");
            Write("    (when the rates are about the same, the sped-up motions really ran at the written speed)" +
                  (_speed.Lost > 0 ? $"; {_speed.Lost} actions are missing in this log" : ""));
        }
    }
}
