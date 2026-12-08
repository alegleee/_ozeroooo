using UnityEngine;

namespace Ozero
{
    // Настройки игрока (хранятся в PlayerPrefs)
    public static class Settings
    {
        public static float SfxVol = .7f, MusVol = .35f, Sens = .08f, Fov = 65f;

        public static void Load()
        {
            SfxVol = PlayerPrefs.GetFloat("o_sfx", .7f);
            MusVol = PlayerPrefs.GetFloat("o_mus", .35f);
            Sens = PlayerPrefs.GetFloat("o_sens", .08f);
            Fov = PlayerPrefs.GetFloat("o_fov", 65f);
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("o_sfx", SfxVol);
            PlayerPrefs.SetFloat("o_mus", MusVol);
            PlayerPrefs.SetFloat("o_sens", Sens);
            PlayerPrefs.SetFloat("o_fov", Fov);
            PlayerPrefs.Save();
        }
    }
}
