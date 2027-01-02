using System;
using System.Collections.Generic;
using System.Linq;
using FootballCareer.Core.Models;

namespace FootballCareer.Core.Simulation
{
    public static class LeagueScheduler
    {
        /// <summary>
        /// Generates a double round-robin league schedule (home & away) for any even number of clubs.
        /// </summary>
        public static List<Fixture> GenerateDoubleRoundRobin(IList<Club> clubs)
        {
            if (clubs.Count < 2)
                throw new ArgumentException("At least 2 clubs are required.", nameof(clubs));

            var teamIds = clubs.Select(c => c.Id).ToList();
            if (teamIds.Count % 2 != 0)
            {
                teamIds.Add("__BYE__");
            }

            int n = teamIds.Count;
            int roundsPerLeg = n - 1;
            int matchesPerRound = n / 2;
            var firstLeg = new List<Fixture>();

            for (int r = 0; r < roundsPerLeg; r++)
            {
                for (int m = 0; m < matchesPerRound; m++)
                {
                    var home = teamIds[m];
                    var away = teamIds[n - 1 - m];
                    if (home == "__BYE__" || away == "__BYE__") continue;

                    if (r % 2 == 1 && m == 0)
                    {
                        var tmp = home;
                        home = away;
                        away = tmp;
                    }

                    firstLeg.Add(new Fixture
                    {
                        Id = $"r{r + 1:D2}_{home}_vs_{away}",
                        Round = r + 1,
                        HomeClubId = home,
                        AwayClubId = away
                    });
                }

                // Rotate all teams except index 0
                var last = teamIds[n - 1];
                teamIds.RemoveAt(n - 1);
                teamIds.Insert(1, last);
            }

            var all = new List<Fixture>(firstLeg);
            foreach (var fx in firstLeg)
            {
                all.Add(new Fixture
                {
                    Id = $"r{fx.Round + roundsPerLeg:D2}_{fx.AwayClubId}_vs_{fx.HomeClubId}",
                    Round = fx.Round + roundsPerLeg,
                    HomeClubId = fx.AwayClubId,
                    AwayClubId = fx.HomeClubId
                });
            }

            return all;
        }

        public static List<StandingsRow> ComputeStandings(IList<Club> clubs, IList<Fixture> fixtures)
        {
            var table = clubs.ToDictionary(
                c => c.Id,
                c => new StandingsRow { ClubId = c.Id, ClubName = c.Name });

            foreach (var fx in fixtures.Where(f => f.Played))
            {
                if (!table.TryGetValue(fx.HomeClubId, out var home) ||
                    !table.TryGetValue(fx.AwayClubId, out var away))
                    continue;

                home.Played++;
                away.Played++;
                home.GoalsFor += fx.HomeGoals;
                home.GoalsAgainst += fx.AwayGoals;
                away.GoalsFor += fx.AwayGoals;
                away.GoalsAgainst += fx.HomeGoals;

                if (fx.HomeGoals > fx.AwayGoals)
                {
                    home.Won++;
                    away.Lost++;
                }
                else if (fx.HomeGoals < fx.AwayGoals)
                {
                    away.Won++;
                    home.Lost++;
                }
                else
                {
                    home.Drawn++;
                    away.Drawn++;
                }
            }

            return table.Values
                .OrderByDescending(r => r.Points)
                .ThenByDescending(r => r.GoalDifference)
                .ThenByDescending(r => r.GoalsFor)
                .ThenBy(r => r.ClubName)
                .ToList();
        }
    }
}
