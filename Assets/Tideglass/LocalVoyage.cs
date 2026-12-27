using UnityEngine;

namespace Tideglass
{
    // One offline profile per local player. The historic best.* keys stay
    // intact. Neither language selection in a link nor a CLI test writes a
    // preference. Saves contain only game settings and validated board moves.
    public sealed partial class Tidegame
    {
        private bool largeType;
        public bool LargeType => largeType;
        private const string Local = "tideglass.14.";
        private const string Selector = Local + "last";
        private static string Memory(SeaChart page, int level, bool replay)
            => Local + (replay ? "course." : "island.") + (int)page + "." + level;

        private int LoadLocal(string language)
        {
            if (checking) return -1;
            for (int c = 0; c < Canals.ChartCount; c++)
                for (int i = 0; i < Canals.LevelCount; i++)
                {
                    var chart = (SeaChart)c;
                    voyage.RestoreRecord(chart, i, PlayerPrefs.GetInt(Canals.Record(i, chart), 0));
                    voyage.RestoreTrail(chart, i, false, PlayerPrefs.GetString(Memory(chart, i, false), ""));
                    voyage.RestoreTrail(chart, i, true, PlayerPrefs.GetString(Memory(chart, i, true), ""));
                }
            if (language != "en" && language != "sk")
                slovak = PlayerPrefs.GetInt(Local+"sk", slovak ? 1 : 0) == 1;
            muted = PlayerPrefs.GetInt(Local+"sound", 0) != 1;
            largeType = PlayerPrefs.GetInt(Local+"large", 0) == 1;
            if (Query("view") == "") overhead = PlayerPrefs.GetInt(Local+"top", 0) == 1;
            int motion = PlayerPrefs.GetInt(Local+"still", -1);
            if (Query("motion") == "" && (motion == 0 || motion == 1))
            {
                motionChosen = true;
                still = motion == 1;
            }
            int address = PlayerPrefs.GetInt(Selector, -1);
            return (uint)address < Canals.LevelCount * Canals.ChartCount ? address : -1;
        }

        private void SaveSetting(string key, bool value)
        {
            if (checking) return;
            PlayerPrefs.SetInt(Local + key, value ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void SaveIsland(bool result = false)
        {
            if (checking || Current == null || Watching || ChartOpen || voyage.Active != Current) return;
            SeaChart page = Current.Chart;
            int level = Current.Level;
            PlayerPrefs.SetInt(Selector, (int)page * Canals.LevelCount + level);
            PlayerPrefs.SetString(Memory(page, level, false), voyage.Trail(page, level, false));
            if (result)
            {
                PlayerPrefs.SetInt(Canals.Record(level, page), voyage.Best(page, level));
                PlayerPrefs.SetString(Memory(page, level, true), voyage.Trail(page, level, true));
            }
            PlayerPrefs.Save();
        }

        public void ToggleType()
        {
            largeType = !largeType;
            tapArmed = hovering = None;
            SaveSetting("large", largeType);
            if (!Watching && !BookOpen && !ChartOpen && !Current.Solved)
                Message(largeType ? T("Väčšie písmo.", "Larger type.") : T("Bežné písmo.", "Regular type."));
        }
    }
}
