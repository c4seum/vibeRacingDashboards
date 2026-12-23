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
            return d switch { Dash.Overview => "Overview", Dash.Field => "Standings", Dash.Strategy => "Strategy", Dash.Track => "Track", Dash.Car => "Car", _ => "Driving" };
        }

        public static string About(Dash d)
        {
            return d switch
            {
                Dash.Overview => "Standings, relative, track map, fuel and the cars you are racing.",
                Dash.Field => "Every class with lap times, gaps, tires and pit stops.",
                Dash.Strategy => "Fuel, pit stops, tires and the pace of your class.",
                Dash.Track => "Track map, traffic, flags and corner speeds.",
                Dash.Car => "Pedals, delta, sectors, tires and car settings.",
                _ => "For a small screen behind the wheel. Switches between race, qualifying and pits.",
            };
        }

        public sealed record Choice(Key Digit, Key Pad, string Name, Page? Page);

        /// <summary>The pages of <see cref="Dash.Driving"/>, with their keys.</summary>
        public static readonly Choice[] Keys =
        {
            new Choice(Key.D0, Key.NumPad0, "Switch pages automatically", null), new Choice(Key.D1, Key.NumPad1, "Race", Page.Race),
            new Choice(Key.D2, Key.NumPad2, "Practice and qualifying", Page.Qualify), new Choice(Key.D3, Key.NumPad3, "Pits", Page.Pit),
        };
    }

    /// <summary>Where a tile sits in the grid of a page.</summary>
    sealed record Cell(Func<Sheet, Tile> Make, int Col, int Row, int Cols, int Rows);

    /// <summary>A page: a grid with tiles that fills the screen without overlap.</summary>
    sealed record Layout(int Cols, int Rows, Cell[] Cells, double Scale = 1)
    {
        /// <summary>A small screen you read while driving: bigger titles and rows.</summary>
        const double Driving = 1.35;
        static Cell At(Func<Tile> make, int col, int row, int cols, int rows) { return new Cell(sheet => make(), col, row, cols, rows); }
        static Cell At(Func<Func<LapLog>, Tile> make, int col, int row, int cols, int rows) { return new Cell(sheet => make(() => sheet.Laps), col, row, cols, rows); }

        static Layout Wide(params Cell[] cells) { return new Layout(24, 27, cells.Prepend(At(Tiles.Bar, 0, 0, 24, 1)).ToArray()); }
        static Layout Tall(params Cell[] cells) { return new Layout(12, 48, cells.Prepend(At(Tiles.Bar, 0, 0, 12, 1)).ToArray()); }

        // the numbers on top: what you look for most often, always in the same place
        static Tile Race12() { return Tiles.Numbers(12, "position", "lap", "time", "leader", "ahead", "behind", "last", "best", "fuel", "fuellaps", "incidents:dq", "togo"); }
        static Tile Race6x2() { return Tiles.Numbers(6, "position", "lap", "time", "leader", "ahead", "behind", "last", "best", "fuel", "fuellaps", "incidents:dq", "togo"); }
        static Tile Field12() { return Tiles.Numbers(12, "position", "position:overall_total", "lap", "time", "leader", "ahead", "behind", "last", "best", "sof", "cars", "incidents:dq"); }

        public static Layout For(Page page, bool portrait)
        {
            switch (page)
            {
                case Page.Overview:
                    return portrait
                        ? Tall(At(Race6x2, 0, 1, 12, 5), At(() => Tiles.Standings(false), 0, 6, 12, 15), At(() => Tiles.Relative(), 0, 21, 6, 9), At(Tiles.Map, 6, 21, 6, 9),
                            At(() => Tiles.Duel(true), 0, 30, 6, 5), At(() => Tiles.Duel(false), 6, 30, 6, 5), At(() => Tiles.Fuel(), 0, 35, 6, 6), At(Tiles.Sectors, 6, 35, 3, 6), At(Tiles.Weather, 9, 35, 3, 6),
                            At(Tiles.Delta, 0, 41, 3, 4), At(Tiles.Flag, 0, 45, 3, 3), At(Tiles.Tires, 3, 41, 5, 7), At(Tiles.Settings, 8, 41, 4, 4), At(Tiles.Traffic, 8, 45, 4, 3))
                        : Wide(At(Race12, 0, 1, 24, 3), At(() => Tiles.Standings(false), 7, 4, 10, 15), At(() => Tiles.Relative(), 0, 4, 7, 9), At(() => Tiles.Fuel(), 0, 13, 7, 7),
                            At(Tiles.Map, 17, 4, 7, 9), At(() => Tiles.Duel(true), 17, 13, 7, 5), At(() => Tiles.Duel(false), 17, 18, 7, 5),
                            At(Tiles.Flag, 0, 20, 3, 3), At(Tiles.Traffic, 3, 20, 4, 3), At(Tiles.Delta, 0, 23, 3, 4), At(Tiles.Settings, 3, 23, 4, 4),
                            At(Tiles.Weather, 7, 19, 10, 3), At(Tiles.Tires, 7, 22, 6, 5), At(Tiles.Sectors, 13, 22, 4, 5), At(() => Tiles.Inputs(false), 17, 23, 7, 4));
                case Page.Field:
                    return portrait
                        ? Tall(At(Race6x2, 0, 1, 12, 5), At(() => Tiles.Standings(true), 0, 6, 12, 24), At(Tiles.Pace, 0, 30, 12, 9), At(() => Tiles.Fastest(), 0, 39, 6, 9), At(Tiles.Classes, 6, 39, 6, 5), At(Tiles.Flag, 6, 44, 6, 4))
                        : Wide(At(Field12, 0, 1, 24, 3), At(() => Tiles.Standings(true), 0, 4, 15, 23), At(Tiles.Pace, 15, 4, 9, 10), At(() => Tiles.Fastest(), 15, 14, 4, 13), At(Tiles.Classes, 19, 14, 5, 4), At(() => Tiles.Duel(true), 19, 18, 5, 5), At(() => Tiles.Duel(false), 19, 23, 5, 4));
                case Page.Strategy:
                    return portrait
                        ? Tall(At(Race6x2, 0, 1, 12, 5), At(() => Tiles.Fuel(), 0, 6, 6, 8), At(Tiles.FuelLaps, 6, 6, 6, 8), At(Tiles.Rejoin, 0, 14, 6, 5), At(Tiles.PitMenu, 6, 14, 6, 5),
                            At(Tiles.FuelDelta, 0, 19, 6, 5), At(Tiles.Weather, 6, 19, 6, 5), At(Tiles.Pace, 0, 24, 12, 10), At(Tiles.Laps, 0, 34, 6, 14), At(Tiles.LapChart, 6, 34, 6, 6), At(Tiles.Tires, 6, 40, 6, 8))
                        : Wide(At(Race12, 0, 1, 24, 3), At(() => Tiles.Fuel(), 0, 4, 7, 8), At(Tiles.FuelLaps, 7, 4, 8, 8), At(Tiles.Rejoin, 15, 4, 9, 5), At(Tiles.PitMenu, 15, 9, 9, 3),
                            At(Tiles.FuelDelta, 0, 12, 7, 5), At(Tiles.Pace, 7, 12, 10, 9), At(Tiles.Laps, 17, 12, 7, 9),
                            At(Tiles.Weather, 0, 17, 7, 5), At(Tiles.Flag, 0, 22, 7, 5), At(Tiles.LapChart, 7, 21, 10, 6), At(Tiles.Tires, 17, 21, 7, 6));
                case Page.Track:
                    return portrait
                        ? Tall(At(Race6x2, 0, 1, 12, 5), At(Tiles.Map, 0, 6, 12, 16), At(Tiles.Flag, 0, 22, 5, 5), At(Tiles.Traffic, 5, 22, 7, 5),
                            At(() => Tiles.Relative(true), 0, 27, 9, 12), At(Tiles.Radar, 9, 27, 3, 12), At(() => Tiles.Corners(true), 0, 39, 6, 9), At(Tiles.Sectors, 6, 39, 3, 9), At(Tiles.Weather, 9, 39, 3, 9))
                        : Wide(At(Race12, 0, 1, 24, 3), At(Tiles.Map, 0, 4, 13, 17), At(() => Tiles.Relative(true), 13, 4, 9, 11), At(Tiles.Radar, 22, 4, 2, 11),
                            At(Tiles.Flag, 13, 15, 4, 4), At(Tiles.Traffic, 17, 15, 7, 4), At(() => Tiles.Corners(true), 13, 19, 7, 8), At(Tiles.Weather, 20, 19, 4, 8),
                            At(Tiles.Sectors, 0, 21, 4, 6), At(Tiles.Delta, 4, 21, 4, 6), At(Tiles.Settings, 8, 21, 5, 6));
                case Page.Car:
                    return portrait
                        ? Tall(At(Tiles.Drive, 0, 1, 12, 8), At(() => Tiles.Inputs(true), 0, 9, 12, 8), At(Tiles.Delta, 0, 17, 6, 5), At(Tiles.Settings, 6, 17, 6, 5), At(Tiles.Sectors, 0, 22, 4, 8), At(() => Tiles.Corners(true), 4, 22, 8, 8),
                            At(Tiles.Tires, 0, 30, 6, 9), At(Tiles.Weather, 6, 30, 6, 9), At(Tiles.Laps, 0, 39, 6, 9), At(Tiles.LapChart, 6, 39, 6, 9))
                        : Wide(At(Tiles.Drive, 0, 1, 8, 9), At(() => Tiles.Inputs(true), 8, 1, 16, 9), At(Tiles.Delta, 0, 10, 4, 5), At(Tiles.Settings, 4, 10, 6, 5), At(Tiles.Sectors, 0, 15, 4, 6), At(() => Tiles.Corners(true), 4, 15, 6, 12),
                            At(Tiles.FuelDelta, 0, 21, 4, 6), At(Tiles.Tires, 10, 10, 7, 10), At(Tiles.Weather, 10, 20, 7, 7), At(Tiles.Laps, 17, 10, 7, 10), At(Tiles.LapChart, 17, 20, 7, 7));
                case Page.Race:
                    return portrait
                        ? new Layout(12, 40, new[] { At(Drive4x2, 0, 0, 12, 5), At(Tiles.Drive, 0, 5, 12, 8), At(Tiles.Delta, 0, 13, 6, 5), At(Tiles.Flag, 6, 13, 6, 5), At(() => Tiles.Relative(false, 18), 0, 18, 12, 12), At(() => Tiles.Fuel(false), 0, 30, 12, 5), At(Tiles.Traffic, 0, 35, 7, 5), At(Tiles.Settings, 7, 35, 5, 5) }, Driving)
                        : new Layout(24, 24, new[] { At(Drive8, 0, 0, 24, 4), At(Tiles.Drive, 8, 4, 8, 10), At(() => Tiles.Relative(false, 18), 0, 4, 8, 14), At(() => Tiles.Fuel(false), 16, 4, 8, 6), At(Tiles.Delta, 16, 10, 4, 6), At(Tiles.Sectors, 20, 10, 4, 8), At(Tiles.Flag, 16, 16, 4, 8), At(Tiles.Settings, 20, 18, 4, 6), At(() => Tiles.Inputs(false), 8, 14, 8, 5), At(Tiles.Traffic, 8, 19, 8, 5), At(() => Tiles.Duel(true), 0, 18, 8, 6) }, Driving);
                case Page.Qualify:
                    return portrait
                        ? new Layout(12, 40, new[] { At(Drive4x2, 0, 0, 12, 5), At(Tiles.Drive, 0, 5, 12, 8), At(Tiles.Delta, 0, 13, 6, 7), At(Tiles.Sectors, 6, 13, 6, 7), At(() => Tiles.Fastest(18), 0, 20, 7, 14), At(Tiles.Flag, 7, 20, 5, 7), At(Tiles.Weather, 7, 27, 5, 7), At(() => Tiles.Fuel(false), 0, 34, 7, 6), At(Tiles.Settings, 7, 34, 5, 6) }, Driving)
                        : new Layout(24, 24, new[] { At(Drive8, 0, 0, 24, 4), At(Tiles.Drive, 8, 4, 8, 10), At(Tiles.Delta, 0, 4, 8, 7), At(Tiles.Sectors, 0, 11, 8, 13), At(() => Tiles.Fastest(18), 16, 4, 8, 14), At(() => Tiles.Inputs(false), 8, 14, 8, 5), At(() => Tiles.Fuel(false), 8, 19, 8, 5), At(Tiles.Flag, 16, 18, 4, 6), At(Tiles.Settings, 20, 18, 4, 6) }, Driving);
                default:
                    return portrait
                        ? new Layout(12, 40, new[] { At(Drive4x2, 0, 0, 12, 5), At(Tiles.PitSpeed, 0, 5, 12, 10), At(Tiles.PitAssist, 0, 15, 12, 6), At(Tiles.PitMenu, 0, 21, 12, 5), At(() => Tiles.Fuel(), 0, 26, 12, 8), At(Tiles.Flag, 0, 34, 5, 6), At(Tiles.Weather, 5, 34, 7, 6) }, Driving)
                        : new Layout(24, 24, new[] { At(Drive8, 0, 0, 24, 4), At(Tiles.PitSpeed, 0, 4, 12, 12), At(Tiles.PitAssist, 12, 4, 12, 7), At(Tiles.PitMenu, 12, 11, 12, 5), At(() => Tiles.Fuel(), 0, 16, 9, 8), At(Tiles.Tires, 9, 16, 9, 8), At(Tiles.Flag, 18, 16, 6, 8) }, Driving);
            }
        }

        static Tile Drive8() { return Tiles.Numbers(8, "position", "lap", "time:remain", "ahead", "behind", "last", "fuellaps", "incidents:count"); }
        static Tile Drive4x2() { return Tiles.Numbers(4, "position", "lap", "time:remain", "ahead", "behind", "last", "fuellaps", "incidents:count"); }
    }
}
