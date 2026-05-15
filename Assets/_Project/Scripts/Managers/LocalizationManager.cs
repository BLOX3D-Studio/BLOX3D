using System;
using System.Collections.Generic;
using UnityEngine;

public enum BLOX3DLanguage
{
    English,
    Turkish
}

public static class LocalizationManager
{
    public static event Action LanguageChanged;

    private static readonly Dictionary<string, string> English = new Dictionary<string, string>
    {
        { "menu_title", "BLOX3D" },
        { "play", "PLAY" },
        { "continue", "CONTINUE" },
        { "level_select", "LEVEL SELECT" },
        { "settings", "SETTINGS" },
        { "how_to_play", "HOW TO PLAY" },
        { "quit", "QUIT" },
        { "quit_game", "QUIT GAME" },
        { "restart", "RESTART" },
        { "restart_level", "RESTART LEVEL" },
        { "main_menu", "MAIN MENU" },
        { "pause", "PAUSED" },
        { "level_complete", "LEVEL COMPLETE" },
        { "game_complete", "GAME COMPLETE" },
        { "next_level", "NEXT LEVEL" },
        { "moves", "MOVES" },
        { "time", "TIME" },
        { "hint", "HINT" },
        { "next_hint", "Next Hint" },
        { "music_volume", "MUSIC" },
        { "sfx_volume", "SFX" },
        { "mute_music", "MUTE MUSIC" },
        { "mute_sfx", "MUTE SFX" },
        { "language", "LANGUAGE" },
        { "locked_level", "LOCKED" },
        { "level", "LEVEL" },
        { "stars", "STARS" },
        { "best_moves", "BEST MOVES" },
        { "best_time", "BEST TIME" },
        { "perfect", "PERFECT!" },
        { "undo", "Z: UNDO" },
        { "level_select_short", "LEVEL SELECT" },
        { "reset_progress", "RESET PROGRESS" },
        { "close", "CLOSE" },
        { "got_it", "GOT IT" },
        { "tips_title", "QUICK TIPS" },
        { "tips_basic", "Move with WASD / Arrow Keys\nReach the glowing goal while standing upright\nPress H for the next hint   |   R to restart   |   ESC to pause   |   Z to undo" },
        { "tip_basic_goal", "Reach the glowing goal while standing upright." },
        { "tip_button_bridge", "Buttons open bridges." },
        { "tip_heavy_button", "Heavy buttons require the block to stand upright." },
        { "tip_teleport", "Teleports move you to another portal." },
        { "tip_fragile", "Fragile tiles require careful orientation." },
        { "off_guided_path", "You are off the guided path. Restart for exact hints." },
        { "no_hint", "No hint data for this level." },
        { "route_done", "The guided route is complete." },
        { "press", "Press" },
        { "english", "ENGLISH" },
        { "turkish", "TÜRKÇE" },
        { "how_body", "Move: WASD / Arrow Keys\nHint: H\nUndo: Z\nRestart: R\nPause: ESC\nGoal: reach the glowing target while standing upright" }
    };

    private static readonly Dictionary<string, string> Turkish = new Dictionary<string, string>
    {
        { "menu_title", "BLOX3D" },
        { "play", "OYNA" },
        { "continue", "DEVAM ET" },
        { "level_select", "BÖLÜM SEÇ" },
        { "settings", "AYARLAR" },
        { "how_to_play", "NASIL OYNANIR" },
        { "quit", "ÇIKIŞ" },
        { "quit_game", "OYUNDAN ÇIK" },
        { "restart", "YENİDEN" },
        { "restart_level", "BÖLÜMÜ YENİDEN BAŞLAT" },
        { "main_menu", "ANA MENÜ" },
        { "pause", "DURAKLATILDI" },
        { "level_complete", "BÖLÜM TAMAMLANDI" },
        { "game_complete", "OYUN TAMAMLANDI" },
        { "next_level", "SONRAKİ BÖLÜM" },
        { "moves", "HAMLE" },
        { "time", "SÜRE" },
        { "hint", "İPUCU" },
        { "next_hint", "Sonraki İpucu" },
        { "music_volume", "MÜZİK" },
        { "sfx_volume", "EFEKT" },
        { "mute_music", "MÜZİĞİ KAPAT" },
        { "mute_sfx", "EFEKTİ KAPAT" },
        { "language", "DİL" },
        { "locked_level", "KİLİTLİ" },
        { "level", "BÖLÜM" },
        { "stars", "YILDIZ" },
        { "best_moves", "EN İYİ HAMLE" },
        { "best_time", "EN İYİ SÜRE" },
        { "perfect", "MÜKEMMEL!" },
        { "undo", "Z: GERİ AL" },
        { "level_select_short", "BÖLÜM SEÇ" },
        { "reset_progress", "İLERLEMEYİ SIFIRLA" },
        { "close", "KAPAT" },
        { "got_it", "TAMAM" },
        { "tips_title", "KISA İPUÇLARI" },
        { "tips_basic", "WASD / Ok Tuşları ile hareket et\nParlayan hedefe dik şekilde ulaş\nSonraki ipucu için H   |   R ile yeniden başlat   |   ESC ile duraklat   |   Z ile geri al" },
        { "tip_basic_goal", "Parlayan hedefe dik şekilde ulaş." },
        { "tip_button_bridge", "Butonlar köprüleri açar." },
        { "tip_heavy_button", "Ağır butonlar için blok dik durmalıdır." },
        { "tip_teleport", "Işınlanma noktaları seni diğer portala taşır." },
        { "tip_fragile", "Kırılgan zeminlerde blok pozisyonuna dikkat et." },
        { "off_guided_path", "Rehber çözüm yolundan çıktın. Net ipuçları için bölümü yeniden başlat." },
        { "no_hint", "Bu bölüm için ipucu verisi yok." },
        { "route_done", "Rehber çözüm yolu tamamlandı." },
        { "press", "Bas" },
        { "english", "ENGLISH" },
        { "turkish", "TÜRKÇE" },
        { "how_body", "Hareket: WASD / Ok Tuşları\nİpucu: H\nGeri Al: Z\nYeniden Başlat: R\nDuraklat: ESC\nHedef: parlayan hedefe dik şekilde ulaş" }
    };

    public static BLOX3DLanguage CurrentLanguage
    {
        get
        {
            return PlayerPrefs.GetString(SaveManager.SelectedLanguageKey, "English") == "Turkish"
                ? BLOX3DLanguage.Turkish
                : BLOX3DLanguage.English;
        }
    }

    public static void SetLanguage(BLOX3DLanguage language)
    {
        PlayerPrefs.SetString(SaveManager.SelectedLanguageKey, language == BLOX3DLanguage.Turkish ? "Turkish" : "English");
        PlayerPrefs.Save();
        LanguageChanged?.Invoke();
    }

    public static string Get(string key)
    {
        Dictionary<string, string> table = CurrentLanguage == BLOX3DLanguage.Turkish ? Turkish : English;
        if (table.TryGetValue(key, out string value))
        {
            return value;
        }

        if (English.TryGetValue(key, out value))
        {
            return value;
        }

        return key;
    }

    public static string MoveName(char move)
    {
        if (CurrentLanguage == BLOX3DLanguage.Turkish)
        {
            return move + " tuşuna bas";
        }

        return "Press " + move;
    }
}
