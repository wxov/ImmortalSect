namespace ImmortalSect.Core.Events
{
    // 时间节拍事件
    public readonly struct DayTickEvent
    {
        public readonly int Day;
        public readonly int Season;
        public readonly int Year;
        public DayTickEvent(int day, int season, int year) { Day = day; Season = season; Year = year; }
    }

    public readonly struct SeasonTickEvent
    {
        public readonly int Season;
        public readonly int Year;
        public SeasonTickEvent(int season, int year) { Season = season; Year = year; }
    }

    public readonly struct YearTickEvent
    {
        public readonly int Year;
        public YearTickEvent(int year) { Year = year; }
    }
}
