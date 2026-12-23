using System.Windows.Input;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingDashboard
{
    /// <summary>What you can open: each has its own window and screen. Saved by name.</summary>
    enum Dash { Driving, Overview, Field, Strategy, Track, Car }

    /// <summary>The first three follow each other automatically (Driving); the others are dashboards for a screen beside you.</summary>
    enum Page { Race, Qualify, Pit, Overview, Field, Strategy, Track, Car }

    static class Pages
    {
        /// <summary>The page for this moment: the pit page from the pit entry until just after the exit, else by session.</summary>
        public static Page Auto(RaceSnapshot s)
        {
            if (s.InCar && s.PitAssist.Phase != PitPhase.None) return Page.Pit;
            return s.IsRace ? Page.Race : Page.Qualify;
        }

        /// <summary>In the order of the list.</summary>
        public static readonly Dash[] Dashboards = { Dash.Overview, Dash.Field, Dash.Strategy, Dash.Track, Dash.Car, Dash.Driving };

        /// <summary>The page of a dashboard; null = <see cref="Auto"/>.</summary>
        public static Page? Of(Dash d)
        {
            return d switch { Dash.Overview => Page.Overview, Dash.Field => Page.Field, Dash.Strategy => Page.Strategy, Dash.Track => Page.Track, Dash.Car => Page.Car, _ => null };
        }

        public static string Name(Dash d)
        {
            return d switch { Dash.Overview => "Raceoverzicht", Dash.Field => "Stand", Dash.Strategy => "Strategie", Dash.Track => "Baan en verkeer", Dash.Car => "Auto", _ => "Rijden" };
        }

        public static string About(Dash d)
        {
            return d switch
            {
                Dash.Overview => "Alles van de race op één groot scherm naast je.",
                Dash.Field => "Alle klassen met tijden en verschillen, en wie er om je heen rijdt.",
                Dash.Strategy => "Brandstof, verbruik per ronde en waar je na een stop terugkomt.",
                Dash.Track => "De baan met alle auto's, vlaggen en sneller verkeer.",
                Dash.Car => "Gas en rem, banden, instellingen en sectoren.",
                _ => "Klein scherm bij je stuur. Wisselt zelf tussen race, kwalificatie en pit.",
            };
        }

        public sealed record Choice(Key Digit, Key Pad, string Name, Page? Page);

        /// <summary>The pages of <see cref="Dash.Driving"/>, with their keys.</summary>
        public static readonly Choice[] Keys =
        {
            new Choice(Key.D0, Key.NumPad0, "Pagina automatisch", null), new Choice(Key.D1, Key.NumPad1, "Race", Page.Race),
            new Choice(Key.D2, Key.NumPad2, "Kwalificatie en training", Page.Qualify), new Choice(Key.D3, Key.NumPad3, "Pit", Page.Pit),
        };
    }

    /// <summary>Where a block sits in the grid of a page.</summary>
    sealed record Cell(Func<Block> Make, int Col, int Row, int Cols, int Rows);

    sealed record Layout(int Cols, int Rows, Cell[] Cells)
    {
        static Cell At<T>(int col, int row, int cols, int rows) where T : Block, new() { return new Cell(() => new T(), col, row, cols, rows); }

        // the dashboards for beside you: a line about the session on top, the rest below it
        static Layout Wide(params Cell[] cells) { return new Layout(24, 16, cells.Prepend(At<SessionBlock>(0, 0, 24, 2)).ToArray()); }
        static Layout Tall(params Cell[] cells) { return new Layout(12, 24, cells.Prepend(At<SessionBlock>(0, 0, 12, 2)).ToArray()); }

        public static Layout For(Page page, bool portrait)
        {
            switch (page)
            {
                case Page.Race:
                    return portrait
                        ? new Layout(2, 20, new[] { At<DriveBlock>(0, 0, 2, 5), At<PositionBlock>(0, 5, 1, 4), At<LapsBlock>(1, 5, 1, 4), At<GapsBlock>(0, 9, 1, 4), At<FuelBlock>(1, 9, 1, 4), At<RelativeBlock>(0, 13, 2, 5), At<FlagBlock>(0, 18, 1, 2), At<WeatherBlock>(1, 18, 1, 2) })
                        : new Layout(10, 12, new[] { At<PositionBlock>(0, 0, 3, 4), At<GapsBlock>(0, 4, 3, 3), At<DriveBlock>(3, 0, 4, 7), At<LapsBlock>(7, 0, 3, 4), At<FuelBlock>(7, 4, 3, 4), At<RelativeBlock>(0, 7, 7, 5), At<FlagBlock>(7, 8, 3, 2), At<WeatherBlock>(7, 10, 3, 2) });
                case Page.Qualify:
                    return portrait
                        ? new Layout(2, 20, new[] { At<DeltaBlock>(0, 0, 2, 3), At<DriveBlock>(0, 3, 2, 4), At<PositionBlock>(0, 7, 1, 4), At<LapsBlock>(1, 7, 1, 4), At<BestLapsBlock>(0, 11, 1, 7), At<FuelBlock>(1, 11, 1, 4), At<RelativeBlock>(1, 15, 1, 3), At<FlagBlock>(0, 18, 1, 2), At<WeatherBlock>(1, 18, 1, 2) })
                        : new Layout(10, 12, new[] { At<PositionBlock>(0, 0, 3, 4), At<BestLapsBlock>(0, 4, 3, 8), At<DeltaBlock>(3, 0, 4, 3), At<DriveBlock>(3, 3, 4, 5), At<RelativeBlock>(3, 8, 4, 4), At<LapsBlock>(7, 0, 3, 4), At<FuelBlock>(7, 4, 3, 4), At<FlagBlock>(7, 8, 3, 2), At<WeatherBlock>(7, 10, 3, 2) });
                case Page.Pit:
                    return portrait
                        ? new Layout(2, 20, new[] { At<PitSpeedBlock>(0, 0, 2, 6), At<PitBoxBlock>(0, 6, 2, 3), At<PitServiceBlock>(0, 9, 2, 4), At<FuelBlock>(0, 13, 1, 5), At<PositionBlock>(1, 13, 1, 5), At<FlagBlock>(0, 18, 1, 2), At<WeatherBlock>(1, 18, 1, 2) })
                        : new Layout(10, 12, new[] { At<PitSpeedBlock>(0, 0, 5, 7), At<PitBoxBlock>(5, 0, 5, 3), At<PitServiceBlock>(5, 3, 5, 4), At<FuelBlock>(0, 7, 4, 5), At<PositionBlock>(4, 7, 3, 5), At<FlagBlock>(7, 7, 3, 2), At<WeatherBlock>(7, 9, 3, 3) });
                case Page.Overview:
                    return portrait
                        ? Tall(At<StandingsBlock>(0, 2, 12, 9), At<TrackMapBlock>(0, 11, 6, 5), At<DuelBlock>(6, 11, 6, 5), At<FuelBlock>(0, 16, 6, 3), At<SectorsBlock>(6, 16, 6, 3), At<InputsBlock>(0, 19, 6, 3), At<TiresBlock>(6, 19, 6, 3), At<CarSettingsBlock>(0, 22, 8, 2), At<FlagBlock>(8, 22, 4, 2))
                        : Wide(At<DuelBlock>(0, 2, 6, 6), At<FuelBlock>(0, 8, 6, 5), At<FlagBlock>(0, 13, 6, 3), At<StandingsBlock>(6, 2, 11, 11), At<TrackMapBlock>(17, 2, 7, 7), At<SectorsBlock>(17, 9, 7, 4), At<InputsBlock>(6, 13, 6, 3), At<TiresBlock>(12, 13, 5, 3), At<CarSettingsBlock>(17, 13, 7, 3));
                case Page.Field:
                    return portrait
                        ? Tall(At<StandingsBlock>(0, 2, 12, 14), At<RelativeBlock>(0, 16, 6, 8), At<BestLapsBlock>(6, 16, 6, 8))
                        : Wide(At<StandingsBlock>(0, 2, 17, 14), At<RelativeBlock>(17, 2, 7, 7), At<BestLapsBlock>(17, 9, 7, 7));
                case Page.Strategy:
                    return portrait
                        ? Tall(At<FuelBlock>(0, 2, 6, 6), At<FuelLapsBlock>(6, 2, 6, 6), At<RejoinBlock>(0, 8, 12, 6), At<LapsBlock>(0, 14, 6, 5), At<PitServiceBlock>(6, 14, 6, 5), At<TiresBlock>(0, 19, 12, 5))
                        : Wide(At<FuelBlock>(0, 2, 8, 7), At<FuelLapsBlock>(8, 2, 8, 7), At<RejoinBlock>(16, 2, 8, 7), At<LapsBlock>(0, 9, 8, 7), At<PitServiceBlock>(8, 9, 8, 7), At<TiresBlock>(16, 9, 8, 7));
                case Page.Track:
                    return portrait
                        ? Tall(At<TrackMapBlock>(0, 2, 12, 11), At<FlagBlock>(0, 13, 6, 3), At<TrafficBlock>(6, 13, 6, 3), At<RelativeBlock>(0, 16, 12, 8))
                        : Wide(At<TrackMapBlock>(0, 2, 14, 14), At<FlagBlock>(14, 2, 10, 3), At<TrafficBlock>(14, 5, 10, 3), At<RelativeBlock>(14, 8, 10, 8));
                default:
                    return portrait
                        ? Tall(At<DriveBlock>(0, 2, 12, 6), At<InputsBlock>(0, 8, 12, 4), At<TiresBlock>(0, 12, 6, 6), At<CarSettingsBlock>(6, 12, 6, 6), At<SectorsBlock>(0, 18, 6, 6), At<WeatherBlock>(6, 18, 6, 6))
                        : Wide(At<DriveBlock>(0, 2, 10, 8), At<InputsBlock>(10, 2, 14, 8), At<TiresBlock>(0, 10, 8, 6), At<CarSettingsBlock>(8, 10, 8, 6), At<SectorsBlock>(16, 10, 8, 4), At<WeatherBlock>(16, 14, 8, 2));
            }
        }
    }
}
