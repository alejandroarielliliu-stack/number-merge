using System;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using NumberDrop.Domain;

namespace NumberDrop.Application
{
    public interface IWeekProvider
    {
        string GetCurrentWeekId();
    }

    public sealed class SystemWeekProvider : IWeekProvider
    {
        public string GetCurrentWeekId()
        {
            return GetIsoWeekId(DateTime.Now.Date);
        }

        public static string GetIsoWeekId(DateTime localDate)
        {
            DateTime date = localDate.Date;
            int isoDay = (int)date.DayOfWeek;
            isoDay = isoDay == 0 ? 7 : isoDay;
            DateTime thursday = date.AddDays(4 - isoDay);
            int weekYear = thursday.Year;

            DateTime januaryFourth = new DateTime(weekYear, 1, 4);
            int januaryFourthIsoDay = (int)januaryFourth.DayOfWeek;
            januaryFourthIsoDay = januaryFourthIsoDay == 0 ? 7 : januaryFourthIsoDay;
            DateTime firstThursday = januaryFourth.AddDays(4 - januaryFourthIsoDay);
            int week = 1 + (thursday - firstThursday).Days / 7;

            return weekYear.ToString("0000", CultureInfo.InvariantCulture) +
                   "-W" + week.ToString("00", CultureInfo.InvariantCulture);
        }
    }

    public interface IDayProvider
    {
        string GetCurrentDayId();
    }

    public sealed class SystemDayProvider : IDayProvider
    {
        public string GetCurrentDayId()
        {
            return GetDayId(DateTime.Now.Date);
        }

        public static string GetDayId(DateTime localDate)
        {
            return localDate.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
    }

    public interface ISeedProvider
    {
        ulong CreateSeed();
    }

    public sealed class SystemSeedProvider : ISeedProvider
    {
        public ulong CreateSeed()
        {
            byte[] bytes = new byte[8];
            using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
            {
                generator.GetBytes(bytes);
            }

            return BitConverter.ToUInt64(bytes, 0);
        }
    }

    [Serializable]
    public sealed class PlayerRecords
    {
        public PlayerRecords(string currentWeekId)
            : this(currentWeekId, SystemDayProvider.GetDayId(DateTime.Now.Date))
        {
        }

        public PlayerRecords(string currentWeekId, string currentDayId)
            : this(BigInteger.Zero, BigInteger.Zero, currentWeekId, BigInteger.Zero, currentDayId, BigInteger.Zero, 0L, 0L)
        {
        }

        public PlayerRecords(
            BigInteger globalScore,
            BigInteger weeklyScore,
            string weekId,
            BigInteger highestTile,
            long acceptedTurns,
            long mergeGroups)
            : this(
                globalScore,
                weeklyScore,
                weekId,
                BigInteger.Zero,
                SystemDayProvider.GetDayId(DateTime.Now.Date),
                highestTile,
                acceptedTurns,
                mergeGroups)
        {
        }

        public PlayerRecords(
            BigInteger globalScore,
            BigInteger weeklyScore,
            string weekId,
            BigInteger dailyScore,
            string dayId,
            BigInteger highestTile,
            long acceptedTurns,
            long mergeGroups)
        {
            if (globalScore < BigInteger.Zero || weeklyScore < BigInteger.Zero ||
                dailyScore < BigInteger.Zero || highestTile < BigInteger.Zero ||
                acceptedTurns < 0 || mergeGroups < 0)
            {
                throw new ArgumentOutOfRangeException("Historical values cannot be negative.");
            }

            if (string.IsNullOrWhiteSpace(weekId))
            {
                throw new ArgumentException("Week ID is required.", nameof(weekId));
            }

            if (string.IsNullOrWhiteSpace(dayId))
            {
                throw new ArgumentException("Day ID is required.", nameof(dayId));
            }

            GlobalScore = globalScore;
            WeeklyScore = weeklyScore;
            WeekId = weekId;
            DailyScore = dailyScore;
            DayId = dayId;
            HighestTile = highestTile;
            AcceptedTurns = acceptedTurns;
            MergeGroups = mergeGroups;
        }

        public BigInteger GlobalScore { get; private set; }
        public BigInteger WeeklyScore { get; private set; }
        public string WeekId { get; private set; }
        public BigInteger DailyScore { get; private set; }
        public string DayId { get; private set; }
        public BigInteger HighestTile { get; private set; }
        public long AcceptedTurns { get; private set; }
        public long MergeGroups { get; private set; }

        public PlayerRecords Clone()
        {
            return new PlayerRecords(
                GlobalScore,
                WeeklyScore,
                WeekId,
                DailyScore,
                DayId,
                HighestTile,
                AcceptedTurns,
                MergeGroups);
        }

        public void EnsureCurrentWeek(string currentWeekId)
        {
            if (string.IsNullOrWhiteSpace(currentWeekId))
            {
                throw new ArgumentException("Week ID is required.", nameof(currentWeekId));
            }

            if (!string.Equals(WeekId, currentWeekId, StringComparison.Ordinal))
            {
                WeekId = currentWeekId;
                WeeklyScore = BigInteger.Zero;
            }
        }

        public void EnsureCurrentDay(string currentDayId)
        {
            if (string.IsNullOrWhiteSpace(currentDayId))
            {
                throw new ArgumentException("Day ID is required.", nameof(currentDayId));
            }

            if (!string.Equals(DayId, currentDayId, StringComparison.Ordinal))
            {
                DayId = currentDayId;
                DailyScore = BigInteger.Zero;
            }
        }

        public void ObserveAcceptedTurn(
            BigInteger currentScore,
            BigInteger boardHighest,
            int mergeGroups,
            string currentWeekId)
        {
            ObserveAcceptedTurn(currentScore, boardHighest, mergeGroups, currentWeekId, DayId);
        }

        public void ObserveAcceptedTurn(
            BigInteger currentScore,
            BigInteger boardHighest,
            int mergeGroups,
            string currentWeekId,
            string currentDayId)
        {
            EnsureCurrentWeek(currentWeekId);
            EnsureCurrentDay(currentDayId);
            if (currentScore > GlobalScore)
            {
                GlobalScore = currentScore;
            }

            if (currentScore > WeeklyScore)
            {
                WeeklyScore = currentScore;
            }

            if (currentScore > DailyScore)
            {
                DailyScore = currentScore;
            }

            if (boardHighest > HighestTile)
            {
                HighestTile = boardHighest;
            }

            AcceptedTurns++;
            MergeGroups += mergeGroups;
        }

        public TileValue GetGeneratorHighest()
        {
            return HighestTile > BigInteger.Zero ? new TileValue(HighestTile) : new TileValue(2);
        }
    }
}
