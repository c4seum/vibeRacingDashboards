using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingDashboards
{
    /// <summary>One lap you drove. 0 = not known.</summary>
    sealed record LoggedLap(int Lap, double Time, double Fuel, int Pos, bool Pit, double Track);

    /// <summary>Your laps in this session, oldest first. They live in memory only.</summary>
    sealed class LapLog
    {
        /// <summary>iRacing writes the lap time shortly after the line.</summary>
        const double Wait = 3;
        const int Most = 200;
        readonly List<LoggedLap> laps = new List<LoggedLap>();
        string session;
        int last = -1, valid;
        double clock;
        (int Lap, double At, int Valid, bool Pit)? open;
        bool pit;

        public IReadOnlyList<LoggedLap> Laps { get { return laps; } }

        public void See(RaceSnapshot s)
        {
            var p = s.Player;
            if (!s.Connected || p == null) return;
            string now = s.TrackName + "|" + s.SessionName + "|" + s.SessionType;
            if (now != session || s.SessionTime < clock - 5) { session = now; laps.Clear(); last = -1; open = null; pit = false; }
            bool followed = s.SessionTime - clock < 1;   // else the line was crossed while nobody looked
            clock = s.SessionTime;
            pit |= p.OnPitRoad;
            if (p.LapCompleted != last)
            {
                if (followed && last >= 0 && p.LapCompleted == last + 1 && p.LapCompleted > 0) open = (p.LapCompleted, s.SessionTime, valid, pit);
                last = p.LapCompleted;
                pit = p.OnPitRoad;
            }
            if (open is { } o && s.SessionTime - o.At >= Wait)
            {
                bool fuel = s.Fuel.ValidLaps > o.Valid;
                laps.Add(new LoggedLap(o.Lap, p.LastLap > 0 ? p.LastLap : 0, fuel ? s.Fuel.LastPerLap : 0, p.ClassPos, o.Pit, s.TrackTemp));
                if (laps.Count > Most) laps.RemoveAt(0);
                open = null;
            }
            if (open == null) valid = s.Fuel.ValidLaps;
            if (s.IsRace) Missed(s);
        }

        /// <summary>Opened halfway the race: the duel knows the last few laps.</summary>
        void Missed(RaceSnapshot s)
        {
            var known = s.Duel.Ahead.CarIdx >= 0 ? s.Duel.Ahead.Laps : s.Duel.Behind.Laps;
            foreach (var l in known)
            {
                if (l.Lap <= 0 || l.Lap > s.Player.LapCompleted || l.Lap == open?.Lap || !(l.Mine.Seconds > 0)) continue;
                int have = laps.FindIndex(x => x.Lap == l.Lap);
                if (have >= 0)
                {
                    // iRacing's own time comes a little later
                    if (laps[have].Pos == 0 && laps[have].Time != l.Mine.Seconds) laps[have] = laps[have] with { Time = l.Mine.Seconds };
                    continue;
                }
                int at = laps.FindIndex(x => x.Lap > l.Lap);
                laps.Insert(at < 0 ? laps.Count : at, new LoggedLap(l.Lap, l.Mine.Seconds, 0, 0, l.Mine.Pit, 0));
            }
        }

        /// <summary>The best clean lap in the list, 0 = none.</summary>
        public double Best { get { double b = 0; foreach (var l in laps) if (!l.Pit && l.Time > 0 && (b == 0 || l.Time < b)) b = l.Time; return b; } }
    }
}
