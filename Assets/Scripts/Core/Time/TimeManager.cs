using ImmortalSect.Core.Events;

namespace ImmortalSect.Core.Time
{
    /// <summary>
    /// 可暂停/加速的实时游戏时间。表现层控制 Speed（0/1/2/4），逻辑层只关心推进了多少天。
    /// 满 1 天/季/年时发布对应节拍事件。
    /// </summary>
    public sealed class TimeManager
    {
        public const int DaysPerSeason = 90;
        public const int SeasonsPerYear = 4;

        public int Day { get; private set; } = 1;
        public int Season { get; private set; } = 1;
        public int Year { get; private set; } = 1;
        public int Speed { get; set; } = 1;

        /// <summary>从第 1 天起算的总天数（存档用；Day/Season/Year 由此推导）。</summary>
        public int TotalDays => (Year - 1) * DaysPerSeason * SeasonsPerYear + (Season - 1) * DaysPerSeason + Day;

        /// <summary>按总天数回设时间（读档恢复；最小值 1）。</summary>
        public void SetTotalDays(int totalDays)
        {
            if (totalDays < 1)
                totalDays = 1;
            Year = (totalDays - 1) / (DaysPerSeason * SeasonsPerYear) + 1;
            Season = ((totalDays - 1) / DaysPerSeason) % SeasonsPerYear + 1;
            Day = (totalDays - 1) % DaysPerSeason + 1;
        }

        /// <summary>1 天 = 多少逻辑秒。默认 1s（便于单测），Unity 侧调大以放慢节奏。</summary>
        public float SecondsPerDay { get; set; } = 1f;

        private float _accum;

        public void Tick(float delta)
        {
            if (Speed == 0 || delta <= 0f || SecondsPerDay <= 0f)
                return;
            _accum += delta * Speed;
            while (_accum >= SecondsPerDay)
            {
                _accum -= SecondsPerDay;
                AdvanceDay();
            }
        }

        private void AdvanceDay()
        {
            Day++;
            EventBus.Publish(new DayTickEvent(Day, Season, Year));
            if (Day <= DaysPerSeason)
                return;

            Day = 1;
            Season++;
            EventBus.Publish(new SeasonTickEvent(Season, Year));
            if (Season <= SeasonsPerYear)
                return;

            Season = 1;
            Year++;
            EventBus.Publish(new YearTickEvent(Year));
        }
    }
}
