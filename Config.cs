// Config.cs - Attack Faster with Any Weapon: the settings (AttackFaster.json, next to the DLL).
using System;
using System.Collections.Generic;
using SharpPluginLoader.Core.Configuration;

namespace AttackFaster
{
    public class Config : IConfig
    {
        public const float MinSpeed = 1f, MaxSpeed = 5f;

        public string Name { get; set; } = "AttackFaster";
        // SharpPluginLoader's config-format field. This is not the mod version.
        public string Version { get; set; } = "1";
        public bool Enabled { get; set; } = true;

        // Speed of the attack motions per weapon: 1 = the game's own speed, up to 5.
        public float SpeedGreatSword { get; set; } = 1.5f;
        public float SpeedLongSword { get; set; } = 1.5f;
        public float SpeedSwordAndShield { get; set; } = 1.5f;
        public float SpeedDualBlades { get; set; } = 1.5f;
        public float SpeedHammer { get; set; } = 1.5f;
        public float SpeedHuntingHorn { get; set; } = 1.5f;
        public float SpeedLance { get; set; } = 1.5f;
        public float SpeedGunlance { get; set; } = 1.5f;
        public float SpeedSwitchAxe { get; set; } = 1.5f;
        public float SpeedChargeBlade { get; set; } = 1.5f;
        public float SpeedInsectGlaive { get; set; } = 1.5f;
        public float SpeedLightBowgun { get; set; } = 1.3f;
        public float SpeedHeavyBowgun { get; set; } = 1.3f;
        public float SpeedBow { get; set; } = 1.3f;

        // true = attacks that draw the weapon and plain jump attacks get the weapon's speed too. false = they keep the game's own
        // speed. Special jump attacks, most sliding attacks and the long sword's first spirit slash do not depend on this.
        public bool DrawAttacks { get; set; } = true;

        // true = reloading gets the weapon's speed too. false = it has only the speed of ReloadSpeed below.
        public bool Reloads { get; set; } = true;

        // Other motions, for every weapon that has them (1 = the game's own speed). ReloadSpeed is the least speed of reloading: with
        // Reloads on, the faster one of the two counts.
        public float ChargeSpeed { get; set; } = 1f;
        public float ReloadSpeed { get; set; } = 1f;
        public float MorphSpeed { get; set; } = 1f;

        // The speed of single actions, for example { "LongSword:FINISH_ATTACK": 1.0, "SwordAndShield:70": 2.0 }.
        // It comes before all the settings above. With WriteLog on, the log shows the name and number of every action.
        // A number means an action of the whole body. The actions the log calls "upper body" have numbers of their own: write their name.
        public Dictionary<string, float> ActionSpeeds { get; set; } = new();

        // Language of the settings screen: "en" or "ja".
        public string Language { get; set; } = "en";
        // true = the mod writes its own log to AttackFaster\logs.
        public bool WriteLog { get; set; } = false;

        public static float Clamp(float v) => float.IsNaN(v) ? MinSpeed : Math.Min(MaxSpeed, Math.Max(MinSpeed, v));

        // by the game's weapon number
        public float GetSpeed(int weapon) => Clamp(weapon switch
        {
            0 => SpeedGreatSword, 1 => SpeedSwordAndShield, 2 => SpeedDualBlades, 3 => SpeedLongSword, 4 => SpeedHammer,
            5 => SpeedHuntingHorn, 6 => SpeedLance, 7 => SpeedGunlance, 8 => SpeedSwitchAxe, 9 => SpeedChargeBlade,
            10 => SpeedInsectGlaive, 11 => SpeedBow, 12 => SpeedHeavyBowgun, 13 => SpeedLightBowgun, _ => 1f,
        });

        public float GetReloadSpeed(int weapon) => Reloads ? Math.Max(GetSpeed(weapon), Clamp(ReloadSpeed)) : Clamp(ReloadSpeed);

        public void SetSpeed(int weapon, float v)
        {
            v = Clamp(v);
            switch (weapon)
            {
                case 0: SpeedGreatSword = v; break;
                case 1: SpeedSwordAndShield = v; break;
                case 2: SpeedDualBlades = v; break;
                case 3: SpeedLongSword = v; break;
                case 4: SpeedHammer = v; break;
                case 5: SpeedHuntingHorn = v; break;
                case 6: SpeedLance = v; break;
                case 7: SpeedGunlance = v; break;
                case 8: SpeedSwitchAxe = v; break;
                case 9: SpeedChargeBlade = v; break;
                case 10: SpeedInsectGlaive = v; break;
                case 11: SpeedBow = v; break;
                case 12: SpeedHeavyBowgun = v; break;
                case 13: SpeedLightBowgun = v; break;
            }
        }

        // values out of range become the nearest allowed value (also in the saved file)
        public void ClampAll()
        {
            for (int i = 0; i < Weapons.Count; i++) SetSpeed(i, GetSpeed(i));
            ChargeSpeed = Clamp(ChargeSpeed);
            ReloadSpeed = Clamp(ReloadSpeed);
            MorphSpeed = Clamp(MorphSpeed);
            ActionSpeeds ??= new Dictionary<string, float>();
            foreach (var k in new List<string>(ActionSpeeds.Keys)) ActionSpeeds[k] = Clamp(ActionSpeeds[k]);
            Language = Japanese ? "ja" : "en";
        }

        internal bool Japanese => string.Equals(Language, "ja", StringComparison.OrdinalIgnoreCase);
    }

    // What the settings were when they were last looked at. The settings screen and menu mods change the config object from
    // outside; the plugin compares once per frame and then rebuilds its table and saves the file.
    internal sealed class ConfigSeen
    {
        private readonly float[] _v = new float[Weapons.Count + 3];
        private int _flags = -1;

        // true when something changed since the last call
        public bool Update(Config c)
        {
            bool changed = false;
            for (int i = 0; i < _v.Length; i++)
            {
                float now = i < Weapons.Count ? c.GetSpeed(i)
                    : Config.Clamp(i == Weapons.Count ? c.ChargeSpeed : i == Weapons.Count + 1 ? c.ReloadSpeed : c.MorphSpeed);
                if (_v[i] != now) { _v[i] = now; changed = true; }
            }
            int flags = (c.Enabled ? 1 : 0) | (c.DrawAttacks ? 2 : 0) | (c.Japanese ? 4 : 0) | (c.WriteLog ? 8 : 0) | (c.Reloads ? 16 : 0);
            if (_flags != flags) { _flags = flags; changed = true; }
            return changed;
        }
    }
}
