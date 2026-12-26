// Actions.cs - Attack Faster with Any Weapon: which actions are sped up.
//
// The game keeps one list of weapon actions per weapon. Every action has an internal name such as "WP_01::COMBO_ATTACK1".
// The lists below hold the names (without "WP_nn::") of the actions this mod knows; an action that is not listed always
// plays at the game's own speed: moving, evading, guarding, sharpening, items, slinger, clutch claw and mounting.
//   Attack  the weapon's speed
//   Draw    attacks that draw the weapon, and the plain jump attack with its landing: the weapon's speed, only while
//           DrawAttacks is on
//   Charge  charging poses (ChargeSpeed). The great sword charges on a timer, so a faster pose does not make it charge faster.
//   Reload  reloading: the weapon's speed, only while Reloads is on; at least ReloadSpeed
//   Morph   changing the weapon's form without an attack (MorphSpeed)
// Sword and shield: the clutch claw uppercut (CLAW_UPPER_*) is not listed; SnsClawInstant looks after its speed.
//
// A second list per weapon holds the actions of the upper body alone, with names such as "WP_13_BUST::SHOOT". They play while
// the legs go on aiming or walking. Only the bow and the bowguns shoot, charge and reload that way (Weapons.Upper below). The
// lists of the other weapons have nothing but sheathing, slinger, clutch claw and the orders to the kinsect.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace AttackFaster
{
    internal enum Group : byte { None, Attack, Draw, Charge, Reload, Morph }

    // The names of one weapon. The key is the weapon's name in the config (Speed + key, and "key:ACTION" in ActionSpeeds).
    internal sealed class WeaponActions : Dictionary<Group, string>
    {
        public readonly string Key;
        private Dictionary<string, Group> _byName;
        public WeaponActions(string key) { Key = key; }

        public Dictionary<string, Group> ByName
        {
            get
            {
                if (_byName != null) return _byName;
                var d = new Dictionary<string, Group>(StringComparer.Ordinal);
                foreach (var (group, names) in this)
                    foreach (var name in names.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                        d.Add(name, group);
                return _byName = d;
            }
        }
    }

    internal static class Weapons
    {
        // the index is the game's weapon number, the nn of "WP_nn"
        public static readonly WeaponActions[] All =
        {
            // 0 Great Sword
            new WeaponActions("GreatSword")
            {
                [Group.Attack] =
                    "VSLASH SSLASH SSLASH_2 DODGE_SSLASH USLASH USLASH_2 STRIKE STRIKE_2 KICK STRONG_VSLASH " +
                    "STRONG_SSLASH ROTATION_SLASH ROTATION_SLASH_TO_WP_OFF SPIRIT_VSLASH SPIRIT_TACKLE " +
                    "SPIRIT_TACKLE_2 SPIRIT_SSLASH DODGE_TO_VSLASH AIR_SLASH SLIDING_SLASH SLIDING_SLASH2 " +
                    "LAND_AIR_CHARGE LAND_SLIDING_ATTACK LAND_SLIDING_ATTACK2 ASKILL_UTSUSEMI_ATTACK " +
                    "SLINGER_COMBO_VSLASH SLINGER_COMBO_SSLASH SLINGER_COMBO_SPIRIT_SSLASH SLINGER_COMBO_USLASH " +
                    "SLINGER_COMBO_VSLASH2 SLINGER_COMBO_SSLASH2 SLINGER_COMBO_USLASH2 SLINGER_COMBO_VSLASH_FRONT " +
                    "SLINGER_COMBO_SSLASH_FRONT SLINGER_COMBO_SPIRIT_SSLASH_FRONT SLINGER_COMBO_USLASH_FRONT " +
                    "SLINGER_COMBO_VSLASH2_FRONT SLINGER_COMBO_SSLASH2_FRONT SLINGER_COMBO_USLASH2_FRONT " +
                    "SLINGER_COMBO_VSLASH_LEFT SLINGER_COMBO_SSLASH_LEFT SLINGER_COMBO_SPIRIT_SSLASH_LEFT " +
                    "SLINGER_COMBO_USLASH_LEFT SLINGER_COMBO_VSLASH2_LEFT SLINGER_COMBO_SSLASH2_LEFT " +
                    "SLINGER_COMBO_USLASH2_LEFT SLINGER_COMBO_VSLASH_RIGHT SLINGER_COMBO_SSLASH_RIGHT " +
                    "SLINGER_COMBO_SPIRIT_SSLASH_RIGHT SLINGER_COMBO_USLASH_RIGHT SLINGER_COMBO_VSLASH2_RIGHT " +
                    "SLINGER_COMBO_SSLASH2_RIGHT SLINGER_COMBO_USLASH2_RIGHT SPIRIT_VSLASH_FINISH_1_EX " +
                    "SPIRIT_VSLASH_FINISH_2_EX SPIRIT_VSLASH_FINISH_3_EX",
                [Group.Draw] =
                    "WALK_ON CLIMB_ON LANDING_JUMP_ATTACK",
                [Group.Charge] =
                    "JUMP_ON JUMP_SP_ON IDLE_TO_CHARGE CHARGE STRONG_CHARGE SLIDING_TO_JUMP_CHARGE CHARGE_TURN " +
                    "STRONG_CHARGE_TURN SIDE_CHARGE SIDE_CHARGE_FROM_SPIRIT",
            },
            // 1 Sword & Shield
            new WeaponActions("SwordAndShield")
            {
                [Group.Attack] =
                    "COMBO_ATTACK1 COMBO_ATTACK2 COMBO_ATTACK3 GUARD_SLASH UPPER_SLASH SLIDE_SLASH HIGH_UPPER_SLASH " +
                    "SPIN_SLASH TURN_SLASH TURN_SLASH2 SHIELD_ATTACK SHIELD_ATTACK2 SHIELD_ATTACK3 TACKLE " +
                    "CHARGE_SLASH GLIDE_SLASH EM_STEP_SLASH_START EM_STEP_SHIELD_ATTACK EM_STEP_SHIELD_ATTACK_LAND " +
                    "SHORYUKEN_SLASH SHORYUKEN_SLASH_AIM_CANCEL STRIKE DASH_JUMP_ATTACK DASH_JUMP_ATTACK_NEUTRAL " +
                    "RUSH0_SHIELD_BASH RUSH0_SHIELD_BASH_JUST RUSH3_SHIELD_UPPER RUSH3_SHIELD_UPPER_JUST " +
                    "RUSH4_CONST_STAB RUSH4_CONST_STAB_JUST RUSH5_CONST_STAB_EM_STICK RUSH5_CONST_STAB_EM_STICK_JUST " +
                    "RUSH5_CONST_STAB_LAND RUSH5_CONST_STAB_LAND_JUST",
                [Group.Draw] =
                    "WALK_ON SLOPE_DOWN_ON JUMP_ON JUMP_SP_ON CLIMB_ON CLIMB_SP_ON LANDING_JUMP_ATTACK",
            },
            // 2 Dual Blades
            new WeaponActions("DualBlades")
            {
                [Group.Attack] =
                    "SWEEP_LEVER AIR_SPIN AIR_SPIN_V SPIN_FINISH TWICE_SLASH TWICE_SLASH_REVERSE WHEEL UPPER " +
                    "KIJIN_UPPER KIJIN_ATTACK1 KIJIN_ATTACK_LEVER_L KIJIN_ATTACK_LEVER_R KIJIN_ATTACK2 KIJIN_ATTACK3 " +
                    "L_TWICE R_TWICE L_SPIN R_SPIN KIJIN_L_SPIN KIJIN_R_SPIN L_TWICE_SPIN R_TWICE_SPIN KIJIN_CHAIN " +
                    "SIX_SLASH RANBU KIJIN_FINISH KIJIN_RUSH RUSH JTWICE_SLASH_LAND SPIN_FINISH_LAND " +
                    "KIJIN_SPIN_FINISH_LAND EM_CONST_SPIN EM_CONST_SPIN_FINISH EM_CONST_SPIN_FINISH_LAND " +
                    "EM_CONST_KIJIN_SPIN_FINISH_LAND COMBO_CLAW_EM_STICK_ATTACK",
                [Group.Draw] =
                    "WALK_ON SLOPE_DOWN_ON JUMP_ON JUMP_SP_ON CLIMB_ON CLIMB_SP_ON LANDING_JUMP_ATTACK",
            },
            // 3 Long Sword (SP_ON and WALK_SP_ON are its first spirit slash)
            new WeaponActions("LongSword")
            {
                [Group.Attack] =
                    "SP_ON WALK_SP_ON KIJIN_SLASH2 KIJIN_SLASH3 KIJIN_SPIN_SLASH KIJIN_STEP_SLASH KIJIN_STRIKE KIJIN_UPPER " +
                    "KIJIN_JUMP_SLASH KIJIN_JUMP_TWIN_SLASH KIJIN_JUMP_TRIPLE_SLASH KIJIN_JUMP_SLASH_LANDING " +
                    "KIJIN_JUMP_TWIN_SLASH_LANDING KIJIN_JUMP_TRIPLE_SLASH_LANDING STRIKE UPPER VSLASH " +
                    "MOVE_LEFT_SLASH MOVE_RIGHT_SLASH SLASH_BACK STEP_SLASH BACK_STEP_ATTACK FINISH_ATTACK " +
                    "FINISH_ATTACK_EX FINISH_STEP_JUMP FINISH_AIR_ATTACK FINISH_LAND SLIDING_ON SLIDING_SP_ON " +
                    "SLIDING_SP_ON_LAND SLIDING_SP_ON_ADD SLIDING_SP_ON_ADD_LAND IAIGIRI_V IAIGIRI_H " +
                    "KIJIN1_COMBO_SHOT_F KIJIN1_COMBO_SHOT_L KIJIN1_COMBO_SHOT_R KIJIN2_COMBO_SHOT_F " +
                    "KIJIN2_COMBO_SHOT_L KIJIN2_COMBO_SHOT_R KIJIN3_COMBO_SHOT_F KIJIN3_COMBO_SHOT_L " +
                    "KIJIN3_COMBO_SHOT_R",
                [Group.Draw] =
                    "WALK_ON SLOPE_DOWN_ON JUMP_ON JUMP_SP_ON CLIMB_ON CLIMB_SP_ON LANDING_JUMP_ATTACK",
            },
            // 4 Hammer
            new WeaponActions("Hammer")
            {
                [Group.Attack] =
                    "RAISE VSWING1 WALK_WP_ON2 VSWING2 SSWING BOUNCE_START BOUNCE_ATK1 BOUNCE_ATK2 BOUNCE_ATK3 " +
                    "BOUNCE_FINISH UPPER CATTACK1 CATTACK2 CATTACK3 SPIN CATTACK1_ADD SPIN_ATTACK1 SPIN_ATTACK2 " +
                    "SPIN_ATTACK3 JCATTACK1 JCATTACK2 JCATTACK3 CJUMP_NON_CHARGE CJUMP_SLIDING LAND_CJUMP_ATTACK1 " +
                    "LAND_CJUMP_ATTACK2 LAND_CJUMP_ATTACK3 SLIDING_JUMP_ATTACK SLIDING_JUMP_ATTACK_LANDING_C1 " +
                    "SLIDING_JUMP_ATTACK_LANDING_C2 SLIDING_JUMP_ATTACK_LANDING_C3 CATTACK1_BUFF_ADD CATTACK2_BUFF " +
                    "FESTA7",
                [Group.Draw] =
                    "WALK_ON JUMP_ON JUMP_SP_ON CLIMB_ON CLIMB_SP_ON LANDING_JUMP_ATTACK",
                [Group.Charge] =
                    "CIDLE CRUN CRUN_END CRUN_TURN",
            },
            // 5 Hunting Horn
            new WeaponActions("HuntingHorn")
            {
                [Group.Attack] =
                    "LEFT_ATTACK RIGHT_ATTACK W_TONE_ATTACK BACK_ATTACK HILT_ATTACK STRIKE FRONT_ATTACK " +
                    "EX_TONE_ATTACK PLAY_FRONT_BEGIN PLAY_FRONT_BEGIN_MEGA_CRASH PLAY_SIDE_BEGIN " +
                    "PLAY_SIDE_BEGIN_BACK_ATTACK PLAY_BACK_BEGIN PLAY_BACK_BEGIN_HILT PLAY_BEGIN_LEVER_FRONT " +
                    "PLAY_BEGIN_LEVER_BACK PLAY_BEGIN_LEVER_LEFT PLAY_BEGIN_LEVER_RIGHT PLAY_BEGIN_AIR " +
                    "LINK_PLAY_BEGIN_LEVER_BACK PLAY_W_NEUTRAL_FROM_SIDE PLAY_W_NEUTRAL_FROM_FB PLAY_W_BACK " +
                    "PLAY_W_LEFT PLAY_W_RIGHT PLAY_W_FRONT PLAY3_W_NEUTRAL PLAY3_W_BACK PLAY3_W_LEFT PLAY3_W_RIGHT " +
                    "PLAY3_W_FRONT PLAY3_LINK_W_BACK PLAY3_LINK_W_LEFT PLAY3_LINK_W_RIGHT PLAY3_LINK_W_FRONT JUMP_ATK",
                [Group.Draw] =
                    "WALK_ON SLOPE_DOWN_ON JUMP_ON JUMP_SP_ON CLIMB_ON CLIMB_SP_ON SLIDING_ON LANDING_JUMP_ATTACK",
            },
            // 6 Lance
            new WeaponActions("Lance")
            {
                [Group.Attack] =
                    "STAB1 STAB2 STAB3 STAB_COUNTER STAB_UP1 STAB_UP2 STAB_UP3 STAB_UP_COUNTER FULL_SWING1 " +
                    "FULL_SWING2 FULL_SWING3 CHARGE_START_STAB CHARGE_COUNTER_S_STAB CHARGE_COUNTER_S_STAB_UP " +
                    "CHARGE_COUNTER_M_STAB CHARGE_COUNTER_M_STAB_UP CHARGE_END_STAB RUSH_STEP_L RUSH_STEP_R " +
                    "SHIELD_BASH GUARD_STAB RUSH_TO_TURN_STAB RUSH_TO_TURN_STAB_END STINGER SSTINGER STEP_STINGER " +
                    "JUMP_STAB_LANDING_STAB JUMP_STAB_LANDING",
                [Group.Draw] =
                    "WALK_ON JUMP_ON CLIMB_ON CLIMB_SP_ON LANDING_JUMP_ATTACK",
                [Group.Charge] =
                    "CHARGE_START",
            },
            // 7 Gunlance
            new WeaponActions("Gunlance")
            {
                [Group.Attack] =
                    "STAB1 STAB2 STAB3 UPPER1 UPPER2 STRIKE FULL_SWING PILE_STAB PILE_STAB_SKEW PILE_STAB_UP " +
                    "DASH_STAB_UP SHOT SHOT_SKEW SHOT_UP CHARGE_SHOT CHARGE_SHOT_SKEW CHARGE_SHOT_UP FULL_BURST " +
                    "RYUUGEKI STEP_SHOT PILE_BUNKER PILE_BUNKER_SKEW PILE_BUNKER_UP GUARD_STAB1 GUARD_STAB2 " +
                    "GUARD_STAB3 JUMP_RELOAD_STRIKE JUMP_SHOT SLIDING_SLASH AIR_FULL_BURST " +
                    "AIR_FULL_BURST_LANDING_PRE_SHOT SLINGER_PILE_BUNKER SLINGER_PILE_BUNKER_SKEW " +
                    "SLINGER_PILE_BUNKER_UP",
                [Group.Draw] =
                    "WALK_ON JUMP_ON JUMP_SP_ON CLIMB_ON CLIMB_SP_ON LANDING_JUMP_ATTACK",
                [Group.Reload] =
                    "IDLE_QR LANDING_JUMP_ATTACK_QR STAB1_QR STAB2_QR STAB3_QR UPPER1_QR UPPER2_QR STRIKE_QR " +
                    "FULL_SWING_QR DASH_STAB_UP_QR SHOT_QR SHOT_SKEW_QR SHOT_UP_QR CHARGE_SHOT_QR CHARGE_SHOT_SKEW_QR " +
                    "CHARGE_SHOT_UP_QR FULL_BURST_QR RYUUGEKI_QR STEP_SHOT_QR PILE_BUNKER_QR PILE_BUNKER_SKEW_QR " +
                    "PILE_BUNKER_UP_QR RELOAD GUARD_STAB1_QR GUARD_STAB2_QR GUARD_STAB3_QR RELOAD_SLINGER_PILE",
            },
            // 8 Switch Axe
            new WeaponActions("SwitchAxe")
            {
                [Group.Attack] =
                    "AXE_STAB AXE_DOWN_SLASH AXE_UP_SLASH AXE_SIDE_SLASH AXE_DASH_SLASH AXE_BACK_STEP_SLASH " +
                    "AXE_LOOP_SLASH AXE_LOOP_SLASH_END AXE_LOOP_SLASH_FINISH AXE_TO_SWORD_DOWN_SLASH " +
                    "AXE_SLIDING_SLASH_LAND SWORD_DOWN_SLASH SWORD_DASH_DOWN_SLASH " +
                    "SWORD_FORWARD_DOWN_SLASH SWORD_UP_SLASH SWORD_UP_R_SLASH SWORD_SIDE_SLASH SWORD_2_SLASH " +
                    "SWORD_UP_R_SLASH_TO_2_SLASH SWORD_RISING_2_SLASH SWORD_BACK_STEP_SLASH SWORD_TO_AXE_SIDE_SLASH " +
                    "SWORD_DODGE_TO_AXE_SIDE_SLASH SWORD_BOTTLE_STAB SWORD_BOTTLE_STAB_LOOP SWORD_BOTTLE_STAB_END " +
                    "SWORD_BOTTLE_STAB_FINISH SWORD_BOTTLE_STAB_FINISH_WEAK SWORD_JUMP_BOTTLE_STAB " +
                    "SWORD_BOTTLE_STAB_EM_STICK SWORD_BOTTLE_STAB_EM_STICK_FINISH " +
                    "SWORD_BOTTLE_STAB_EM_STICK_FINISH_WEAK SWORD_BOTTLE_STAB_EM_STICK_LAND " +
                    "SWORD_BOTTLE_STAB_EM_STICK_WEAK_LAND SLINGER_COMBO_AXE_SLASH_LEFT SLINGER_COMBO_AXE_SLASH_RIGHT " +
                    "SWORD_BOTTLE_STAB_EM_STICK_FROM_CLAW AXE_SLASH_LOOP_FISNISH_LEFT AXE_SLASH_LOOP_FISNISH_RIGHT " +
                    "AXE_SLINGER_COMBO_SLASH_FRONT AXE_SLINGER_COMBO_SLASH_LEFT AXE_SLINGER_COMBO_SLASH_RIGHT " +
                    "AXE_SLINGER_COMBO_CHANGE_FRONT AXE_SLINGER_COMBO_CHANGE_LEFT AXE_SLINGER_COMBO_CHANGE_RIGHT",
                [Group.Draw] =
                    "WALK_ON JUMP_ON JUMP_SP_ON SLIDING_ON SLIDING_SP_ON LANDING_JUMP_ATTACK SWORD_LANDING_JUMP_ATTACK",
                [Group.Reload] =
                    "AXE_RELOAD AXE_JUMP_RELOAD AXE_JUMP_RELOAD_LAND AXE_IDLE_TO_RELOAD",
                [Group.Morph] =
                    "AXE_TO_SWORD SWORD_TO_AXE",
            },
            // 9 Charge Blade
            new WeaponActions("ChargeBlade")
            {
                [Group.Attack] =
                    "SWORD_DOWN_SLASH SWORD_UP_SLASH SWORD_UP_SLASH_FROM_SHIELD SWORD_SWEEP_SLASH " +
                    "SWORD_SWEEP_SLASH_FROM_AXE SWORD_CHARGE_FAIL_SLASH SWORD_CHARGE_SLASH SWORD_DASH_SLASH " +
                    "SWORD_MOVE_SLASH_FRONT SWORD_MOVE_SLASH_BACK SWORD_MOVE_SLASH_LEFT SWORD_MOVE_SLASH_RIGHT " +
                    "SWORD_BOTTLE_CHARGE_SLASH SWORD_SLIDING_SLASH SWORD_JUMP_FROM_DASH_SLASH SWORD_JUMP_SLASH_FAST " +
                    "AXE_JUMP_SLASH_FAST SWORD_JUMP_SLASH_WALL AXE_JUMP_SLASH_WALL SHIELD_STAB GUARD_TO_AXE_SLASH " +
                    "AXE_UP_SLASH AXE_DOWN_SLASH AXE_DASH_SLASH AXE_STAB AXE_JAB AXE_MOVE_JAB AXE_BOTTLE_WIELD " +
                    "AXE_BOTTLE_FINISH AXE_BOTTLE_FINISH_MAIN AXE_BOTTLE_SUPER_FINISH AXE_BOTTLE_SUPER_FINISH_MAIN " +
                    "AXE_JUMP_BOTTLE_FINISH AXE_JUMP_BOTTLE_SUPER_FINISH AXE_CHARGE_BACKSLASH " +
                    "SLINGER_COMBO_USLASH SLINGER_COMBO_USLASH_FRONT SLINGER_COMBO_USLASH_LEFT " +
                    "SLINGER_COMBO_USLASH_RIGHT SLINGER_COMBO_DSLASH SLINGER_COMBO_DSLASH_FRONT " +
                    "SLINGER_COMBO_DSLASH_LEFT SLINGER_COMBO_DSLASH_RIGHT SLINGER_COMBO_WIELD " +
                    "SLINGER_COMBO_WIELD_FRONT SLINGER_COMBO_WIELD_LEFT SLINGER_COMBO_WIELD_RIGHT " +
                    "SLINGER_COMBO_BACKSLASH SLINGER_COMBO_BACKSLASH_FRONT SLINGER_COMBO_BACKSLASH_LEFT " +
                    "SLINGER_COMBO_BACKSLASH_RIGHT",
                [Group.Draw] =
                    "WALK_ON SLOPE_DOWN_ON JUMP_ON JUMP_SP_ON CLIMB_ON CLIMB_SP_ON LANDING_JUMP_ATTACK " +
                    "AXE_LANDING_JUMP_ATTACK",
                [Group.Charge] =
                    "SWORD_CHARGE SWORD_BOTTLE_CHARGE",
                [Group.Reload] =
                    "BOTTLE_RELOAD BOTTLE_RELOAD_FAIL",
            },
            // 10 Insect Glaive
            new WeaponActions("InsectGlaive")
            {
                [Group.Attack] =
                    "ATTACK BSLASH STAB VSLASH WSLASH SSLASH USLASH FINISH STAB_S VSLASH_S WSLASH_S SSLASH_S USLASH_S " +
                    "FINISH_S JUMP_SLASH_S JUMP_SLASH JUMP_SLASH_LAND_SLASH JUMP_SLASH_LAND_SLASH_S " +
                    "JUMP_SLASH_LAND_SLASH_S2 JUMP_SLASH_LAND_SWING JUMP_DIVE_LAND_SLASH JUMP_DIVE_LAND_SLASH2 " +
                    "AIR_MOVE_ATTACK_LAND AIR_MOVE_ATTACK_LAND_S AIR_DIVE_ATTACK AIR_MOVE_ATTACK AIR_MOVE_ATTACK_S " +
                    "SLIDING_AIR_MOVE_ATTACK SLIDING_AIR_MOVE_ATTACK_S AIR_DIVE_CLAW AIR_DIVE_CLAW_LAND " +
                    "AIR_DIVE_INSECT_ATTACK_LAND SELF_JUMP_LANDING_ATTACK",
                [Group.Draw] =
                    "WALK_ON JUMP_ON JUMP_SP_ON CLIMB_ON CLIMB_SP_ON SLIDING_WP_ON SLIDING_WP_ON_S LANDING_JUMP_ATTACK",
            },
            // 11 Bow
            new WeaponActions("Bow")
            {
                [Group.Attack] =
                    "SHOOT_NORMAL SHOOT_GOSYA SHOOT_KYOKUSYA SHOOT_KONSHIN SHOOT_QUICK STRIKE_1 STRIKE_2 JUMP_STAB " +
                    "LAND_JUMP_STAB AIR_SHOOT AIR_SHOOT_FROM_STICK_ATTACK EX_SLINGER_TWIN_SHOT_PRE " +
                    "EX_SLINGER_TWIN_SHOT",
                [Group.Draw] =
                    "JUMP_ON LANDING_JUMP_ATTACK",
                [Group.Charge] =
                    "IDLE_TO_CHARGE MOVE_TO_CHARGE CHARGE_IDLE CHARGE_WALK CHARGE_WALK_END SHOOT_KONSHIN_READY " +
                    "AIR_CHARGE_WP_ON AIR_CHARGE AIR_CHARGE_FROM_STICK_ATTACK",
                [Group.Reload] =
                    "BOTTLE",
            },
            // 12 Heavy Bowgun
            new WeaponActions("HeavyBowgun")
            {
                [Group.Attack] =
                    "SHOOT_MIDDLE SHOOT_HIGH SHOOT_RAPID_MIDDLE SHOOT_RAPID_HIGH SHOOT_DRAGON SHOOT_MORTAR " +
                    "SHOOT_MORTAR_MIDDLE SHOOT_MORTAR_HIGH SHOOT_MORTAR_QUICK SHOOT_MORTAR_QUICK_MIDDLE " +
                    "SHOOT_MORTAR_QUICK_HIGH SHOOT_SIT_AIM SHOOT_SIT_AIM_QUICK JUMP_SHOOT STRIKE",
                [Group.Draw] =
                    "JUMP_ON JUMP_SP_ON LANDING_JUMP_ATTACK",
                [Group.Reload] =
                    "RELOAD_MIDDLE RELOAD_HIGH MORTAR_TO_IDLE_RELOAD JUMP_ATTACK_RELOAD LAND_RELOADING LAND_RELOADED " +
                    "NORMAL_TO_SPECIAL",
            },
            // 13 Light Bowgun
            new WeaponActions("LightBowgun")
            {
                [Group.Attack] =
                    "SHOOT_MIDDLE SHOOT_HIGH SHOOT_RAPID_MIDDLE SHOOT_RAPID_HIGH SHOOT_DRAGON SHOOT_MORTAR " +
                    "SHOOT_MORTAR_MIDDLE SHOOT_MORTAR_HIGH SHOOT_MORTAR_QUICK SHOOT_MORTAR_QUICK_MIDDLE " +
                    "SHOOT_MORTAR_QUICK_HIGH JUMP_SHOOT STRIKE SET_BOMB SET_BOMB_SHOOT SHOOT_GATLING_LAST",
                [Group.Draw] =
                    "JUMP_ON JUMP_SP_ON LANDING_JUMP_ATTACK",
                [Group.Reload] =
                    "RELOAD_MIDDLE RELOAD_HIGH JUMP_ATTACK_RELOAD LAND_RELOADING LAND_RELOADED",
            },
        };

        // The same for the actions of the upper body; null = the weapon has none that is sped up. Not listed, as in the lists above:
        // sheathing, slinger, clutch claw and pulling the trigger of an empty gun (EMPTY). The light bowgun's actions for switching to
        // and from special ammo have no motion, so there is nothing to speed up.
        public static readonly WeaponActions[] Upper =
        {
            null, null, null, null, null, null, null, null, null, null, null,
            // 11 Bow
            new WeaponActions("Bow")
            {
                [Group.Attack] =
                    "SHOOT CHARGE_STEP_MAX_SHOOT",
                [Group.Charge] =
                    "CHARGE QUICK_CHARGE NO_MOTION_CHARGE TEMP_CHARGE TEMP_CHARGE_CONTINUE",
                [Group.Reload] =
                    "BOTTLE_SET BOTTLE_RELEASE",
            },
            // 12 Heavy Bowgun
            new WeaponActions("HeavyBowgun")
            {
                [Group.Attack] =
                    "SHOOT SHOOT_MIDDLE SHOOT_RELOAD SHOOT_RAPID SHOOT_RAPID_MIDDLE SHOOT_FLAME SHOOT_FLAME_END " +
                    "SHOOT_GATLING SHOOT_GATLING_END SHOOT_GATLING_NO_SHOOT_END",
                [Group.Reload] =
                    "RELOAD RELOAD_MIDDLE SPECIAL_TO_NORMAL",
            },
            // 13 Light Bowgun
            new WeaponActions("LightBowgun")
            {
                [Group.Attack] =
                    "SHOOT SHOOT_MIDDLE SHOOT_RELOAD SHOOT_RAPID SHOOT_RAPID_MIDDLE SHOOT_FLAME SHOOT_FLAME_END " +
                    "DETONATE_BOMB SHOOT_GATLING SHOOT_GATLING_MIDDLE",
                [Group.Reload] =
                    "RELOAD RELOAD_MIDDLE",
            },
        };

        public const int DualBlades = 2;
        public static int Count => All.Length;

        public static int FromKey(string key)
        {
            for (int i = 0; i < All.Length; i++) if (string.Equals(All[i].Key, key, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }
    }

    // The game's list of weapon actions of the main player as read once: where it is and the names by action number.
    internal sealed class ActionNames
    {
        public const int MinCount = 66, MaxCount = 400;   // the game's own lists have 110 to 180 entries
        public const int UpperMinCount = 8, UpperMaxCount = 64;   // those of the upper body have 8 to 22
        public bool Upper;                                // the list of the upper body ("WP_nn_BUST::NAME")
        public long List;
        public long[] Actions;
        public int Weapon;
        public string[] Names;                            // without "WP_nn::"; null = no usable name

        // splits "WP_nn::NAME", or for the upper body "WP_nn_BUST::NAME"; false when the text has another form
        public static bool Split(string full, out int weapon, out string name, bool upper = false)
        {
            weapon = -1; name = null;
            string middle = upper ? "_BUST::" : "::";
            if (full == null || full.Length <= 5 + middle.Length || !full.StartsWith("WP_", StringComparison.Ordinal) ||
                string.CompareOrdinal(full, 5, middle, 0, middle.Length) != 0) return false;
            if (!int.TryParse(full.AsSpan(3, 2), NumberStyles.None, CultureInfo.InvariantCulture, out weapon)) return false;
            name = full.Substring(5 + middle.Length);
            return true;
        }

        // full = the texts as read from the game, by action number (null = not readable). Every name must belong to the same
        // weapon; otherwise nothing is used (the list is being changed, or it is not what this mod knows).
        public static ActionNames From(long list, long[] actions, string[] full, out string why, bool upper = false)
        {
            var names = new string[full.Length];
            int weapon = -1, known = 0;
            why = null;
            for (int i = 0; i < full.Length; i++)
            {
                if (full[i] == null) continue;
                if (!Split(full[i], out var w, out var n, upper)) { why = $"action {i} has the unknown name '{full[i]}'"; return null; }
                if (weapon < 0) weapon = w;
                else if (w != weapon) { why = $"action {i} belongs to weapon {w}, the others to weapon {weapon}"; return null; }
                names[i] = n;
                known++;
            }
            if (weapon < 0 || weapon >= Weapons.Count) { why = weapon < 0 ? "no action has a name" : $"weapon {weapon} is not known"; return null; }
            if (known < (upper ? UpperMinCount : MinCount)) { why = $"only {known} of {full.Length} actions have a name"; return null; }
            return new ActionNames { Upper = upper, List = list, Actions = actions, Weapon = weapon, Names = names };
        }

        public string NameOf(int id) => id >= 0 && id < Names.Length ? Names[id] ?? "?" : "?";
    }

    // The multiplier of every action number of one weapon. Never changed after it was made; the hook reads it.
    internal sealed class SpeedTable
    {
        private static readonly Dictionary<string, Group> NoNames = new();
        public ActionNames Names;
        public float[] Speed;

        // other = the names of the weapon's other list (whole body or upper body). A name in ActionSpeeds counts for both lists,
        // a number only for the whole body.
        public static SpeedTable Build(ActionNames names, Config c, List<string> notes, ActionNames other = null)
        {
            var weapon = Weapons.All[names.Weapon];
            var byName = names.Upper ? Weapons.Upper[names.Weapon]?.ByName ?? NoNames : weapon.ByName;
            var speed = new float[names.Names.Length];
            var perGroup = new int[6];
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < speed.Length; i++)
            {
                speed[i] = 1f;
                var n = names.Names[i];
                if (n == null || !byName.TryGetValue(n, out var g)) continue;
                seen.Add(n);
                perGroup[(int)g]++;
                speed[i] = Config.Clamp(g switch
                {
                    Group.Attack => c.GetSpeed(names.Weapon),
                    Group.Draw => c.DrawAttacks ? c.GetSpeed(names.Weapon) : 1f,
                    Group.Charge => c.ChargeSpeed,
                    Group.Reload => c.GetReloadSpeed(names.Weapon),
                    Group.Morph => c.MorphSpeed,
                    _ => 1f,
                });
            }
            int single = 0;
            foreach (var (weaponOfKey, id, name, value) in Overrides(c.ActionSpeeds, null))
            {
                if (weaponOfKey != names.Weapon) continue;
                if (name == null && names.Upper) continue;
                int at = name == null ? id : Array.IndexOf(names.Names, name);
                if ((at < 0 || at >= speed.Length) && (names.Upper || name != null && other != null && Array.IndexOf(other.Names, name) >= 0)) continue;
                if (at < 0 || at >= speed.Length) { notes?.Add($"ActionSpeeds: {weapon.Key} has no action '{name ?? id.ToString(CultureInfo.InvariantCulture)}'"); continue; }
                speed[at] = Config.Clamp(value);
                single++;
            }
            if (notes != null)
            {
                string list = weapon.Key + (names.Upper ? ", upper body" : "");
                notes.Add($"{list}: {speed.Length} actions; attack {perGroup[1]} at x{c.GetSpeed(names.Weapon):0.##}, draw {perGroup[2]} {(c.DrawAttacks ? "too" : "off")}, " +
                          $"charge {perGroup[3]} at x{c.ChargeSpeed:0.##}, reload {perGroup[4]} at x{c.GetReloadSpeed(names.Weapon):0.##}, morph {perGroup[5]} at x{c.MorphSpeed:0.##}, single {single}");
                var missing = new List<string>();
                foreach (var n in byName.Keys) if (!seen.Contains(n)) missing.Add(n);
                if (missing.Count > 0) notes.Add($"{list}: not in the game's list, so not sped up: {string.Join(" ", missing)}");
            }
            return new SpeedTable { Names = names, Speed = speed };
        }

        // The entries of ActionSpeeds: "Weapon:NAME" or "Weapon:number". Entries that cannot be read go to bad.
        public static IEnumerable<(int weapon, int id, string name, float value)> Overrides(Dictionary<string, float> src, List<string> bad)
        {
            if (src == null) yield break;
            foreach (var kv in src)
            {
                int colon = kv.Key.IndexOf(':');
                int weapon = colon > 0 ? Weapons.FromKey(kv.Key.Substring(0, colon).Trim()) : -1;
                string what = colon > 0 ? kv.Key.Substring(colon + 1).Trim() : "";
                if (weapon < 0 || what.Length == 0) { bad?.Add(kv.Key); continue; }
                if (int.TryParse(what, NumberStyles.None, CultureInfo.InvariantCulture, out var id)) yield return (weapon, id, null, kv.Value);
                else yield return (weapon, -1, what.ToUpperInvariant(), kv.Value);
            }
        }
    }
}
