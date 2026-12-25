using System;
using System.Collections.Generic;
using System.Linq;

namespace Artale.Desktop
{
    internal static class BossCastOrder
    {
        private const int CloseWindowMilliseconds = 3000;
        // F1 魅惑, F2 閃電, F3 白蛇, F4 反盾, F5 活屍, F6 小怪.
        private static readonly int[] PriorityBySkill = { 3, 5, 2, 0, 4, 1 };

        public static Entry[] Forecast(Skill[] skills, long now)
        {
            var scheduled = new List<(int SkillIndex, long Deadline)>(TimerState.BossSkillCount);
            for (int i = 0; i < TimerState.BossSkillCount; i++)
            {
                if (skills[i].OrderDeadline is long deadline) scheduled.Add((i, deadline));
            }
            scheduled.Sort((a, b) => a.Deadline.CompareTo(b.Deadline));

            var forecast = new List<Entry>(scheduled.Count);
            for (int first = 0; first < scheduled.Count;)
            {
                int end = first + 1;
                // Anchor each group to its earliest deadline so nearby pairs cannot chain a distant skill into it.
                while (end < scheduled.Count && scheduled[end].Deadline - scheduled[first].Deadline <= CloseWindowMilliseconds)
                    end++;

                foreach (var skill in scheduled.GetRange(first, end - first).OrderBy(item => PriorityBySkill[item.SkillIndex]))
                {
                    int seconds = (int)Math.Max(0, Math.Ceiling((skill.Deadline - now) / 1000.0));
                    forecast.Add(new Entry(skill.SkillIndex, seconds, end - first > 1));
                }
                first = end;
            }
            return forecast.ToArray();
        }

        internal readonly struct Entry
        {
            public Entry(int skillIndex, int seconds, bool usesPriority)
            {
                SkillIndex = skillIndex;
                Seconds = seconds;
                UsesPriority = usesPriority;
            }

            public int SkillIndex { get; }
            public int Seconds { get; }
            public bool UsesPriority { get; }
        }
    }
}
