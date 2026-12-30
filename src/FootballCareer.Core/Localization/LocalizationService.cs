using System.Collections.Generic;
using FootballCareer.Core.Models;

namespace FootballCareer.Core.Localization
{
    public enum AppLanguage
    {
        Arabic,
        English
    }

    public static class LocalizationService
    {
        public const string GameTitle = "FOOTBALL EMPIR";

        private static readonly Dictionary<string, (string ar, string en)> Strings = new Dictionary<string, (string ar, string en)>
        {
            ["app_title"] = (GameTitle, GameTitle),
            ["mode_player"] = ("مسيرة لاعب", "Player Career"),
            ["mode_goalkeeper"] = ("مسيرة حارس مرمى", "Goalkeeper Career"),
            ["mode_manager"] = ("مسيرة مدرب", "Manager Career"),
            ["mode_president"] = ("مسيرة رئيس نادي", "Club President Career"),

            ["ctrl_full_team"] = ("التحكم الكامل بالفريق", "Full Team Control"),
            ["ctrl_spectate"] = ("مشاهدة المباراة فقط", "Spectate Match"),
            ["ctrl_lock_player"] = ("التحكم بلاعبك فقط", "Lock to Player"),
            ["ctrl_lock_gk"] = ("التحكم بحارسك فقط", "Lock to Goalkeeper"),

            ["btn_play"] = ("لعب المباراة", "Play Match"),
            ["btn_train"] = ("تدريب", "Train"),
            ["btn_tactics"] = ("الخطة والتكتيك", "Formation & Tactics"),
            ["btn_positions"] = ("تعديل المراكز", "Edit Positions"),
            ["btn_subs"] = ("التبديلات", "Substitutions"),
            ["btn_sponsors"] = ("الرعاة", "Sponsors"),
            ["btn_hire_manager"] = ("تعيين مدرب", "Hire Manager"),
            ["btn_fire_manager"] = ("إقالة المدرب", "Fire Manager"),
            ["btn_stadium"] = ("تطوير الملعب", "Upgrade Stadium"),
            ["btn_academy"] = ("الأكاديمية", "Youth Academy"),
            ["btn_transfers"] = ("الانتقالات", "Transfers"),
            ["btn_tickets"] = ("أسعار التذاكر", "Ticket Prices"),
            ["btn_save"] = ("حفظ أوفلاين", "Save Offline"),
            ["btn_load"] = ("تحميل الحفظ", "Load Save"),
            ["btn_language"] = ("اللغة: عربي / EN", "Language: AR / EN"),

            ["label_coach_trust"] = ("ثقة المدرب", "Coach Trust"),
            ["label_training_streak"] = ("سلسلة التدريب", "Training Streak"),
            ["label_budget"] = ("الميزانية", "Budget"),
            ["label_fan_mood"] = ("رضا الجماهير", "Fan Mood"),
            ["label_board_conf"] = ("ثقة مجلس الإدارة", "Board Confidence"),
            ["label_follow_order"] = ("تنفيذ تعليمات المدرب", "Follow Coach Orders"),
            ["label_ignore_order"] = ("تجاهل التعليمات", "Ignore Orders"),

            ["diff_amateur"] = ("مبتدئ", "Amateur"),
            ["diff_semipro"] = ("شبه محترف", "Semi-Pro"),
            ["diff_professional"] = ("محترف", "Professional"),
            ["diff_legendary"] = ("أسطوري", "Legendary"),

            ["ctrl_pass"] = ("تمرير", "PASS"),
            ["ctrl_through"] = ("بينية", "THROUGH"),
            ["ctrl_shoot"] = ("تسديد", "SHOOT"),
            ["ctrl_sprint_skill"] = ("سرعة / مهارة", "SPRINT & SKILL"),
            ["ctrl_switch"] = ("تبديل", "SWITCH"),
            ["ctrl_tackle"] = ("تدخل", "TACKLE"),
            ["ctrl_sprint_contain"] = ("سرعة / ضغط", "SPRINT"),
            ["ctrl_2nd_def"] = ("ضغط ثانٍ", "2ND DEF"),
            ["ctrl_gk_dive_l"] = ("ارتماء يسار", "DIVE L"),
            ["ctrl_gk_dive_r"] = ("ارتماء يمين", "DIVE R"),
            ["ctrl_gk_rush"] = ("خروج", "RUSH"),
            ["ctrl_gk_claim"] = ("التقاط", "CLAIM"),
            ["ctrl_gk_dist"] = ("توزيع", "DISTRIBUTE"),
            ["ctrl_edit_layout"] = ("تعديل مكان وحجم الأزرار", "Customize Controls"),
            ["ctrl_reset_layout"] = ("إعادة الافتراضي", "Reset Layout"),
            ["ctrl_left_handed"] = ("وضع اليد اليسرى", "Left-Handed")
        };

        public static bool IsRightToLeft(AppLanguage language) => language == AppLanguage.Arabic;

        public static string Get(string key, AppLanguage language)
        {
            if (Strings.TryGetValue(key, out var pair))
            {
                return language == AppLanguage.Arabic ? pair.ar : pair.en;
            }
            return key;
        }

        public static string GetCareerModeName(CareerMode mode, AppLanguage language) => mode switch
        {
            CareerMode.Player => Get("mode_player", language),
            CareerMode.Goalkeeper => Get("mode_goalkeeper", language),
            CareerMode.Manager => Get("mode_manager", language),
            CareerMode.President => Get("mode_president", language),
            _ => mode.ToString()
        };

        public static string GetControlModeName(MatchControlMode mode, AppLanguage language) => mode switch
        {
            MatchControlMode.FullTeam => Get("ctrl_full_team", language),
            MatchControlMode.Spectate => Get("ctrl_spectate", language),
            MatchControlMode.LockToPlayer => Get("ctrl_lock_player", language),
            MatchControlMode.LockToGoalkeeper => Get("ctrl_lock_gk", language),
            _ => mode.ToString()
        };
    }
}
