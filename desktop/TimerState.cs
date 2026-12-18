using System;
using System.Linq;

namespace Artale.Desktop
{
    internal sealed class Skill
    {
        public readonly string Name;
        public readonly int Duration;
        public readonly string CompactName;
        public readonly string NarrowName;
        public string WarningSpeech { get; }
        public bool IsIdle => !Running && Remaining == Duration;
        public int Remaining { get; private set; }
        public bool Running { get; private set; }
        private long deadline;
        private bool warned;

        public string Status => Running ? (Remaining <= 10 ? "即將來臨" : "倒數中")
            : Remaining == 0 ? "等待實際出招" : Remaining == Duration ? "待啟動" : "已停止";

        public Skill(string name, int duration, string compactName = null, string narrowName = null, string spokenName = null)
        {
            Name = name;
            CompactName = compactName ?? name;
            NarrowName = narrowName ?? CompactName;
            WarningSpeech = (spokenName ?? CompactName) + "十秒";
            Duration = duration;
            Reset();
        }

        public void Start(long now)
        {
            Reset();
            deadline = now + Duration * 1000L;
            Running = true;
        }

        public void Reset()
        {
            Remaining = Duration;
            Running = false;
            warned = false;
        }

        public void Stop() => Running = false;

        public bool Update(long now)
        {
            if (!Running) return false;
            Remaining = Math.Max(0, (int)Math.Ceiling((deadline - now) / 1000.0));
            if (Remaining == 0) Stop();
            if (!Running || Remaining > 10 || warned) return false;
            warned = true;
            return true;
        }
    }

    internal sealed class TimerState
    {
        public readonly Skill[] Skills =
        {
            new Skill("魅惑", 90), new Skill("閃電", 30), new Skill("白蛇", 150),
            new Skill("反盾停手", 110, narrowName: "反盾", spokenName: "反盾"), new Skill("活屍（聖盾釋放）", 120, "活屍"), new Skill("異界的祭祀", 180, narrowName: "祭祀", spokenName: "小怪")
        };

        public int RunningCount => Skills.Count(skill => skill.Running);

        public bool SecondPhase { get; private set; }
        public string Phase => SecondPhase ? "第二階段 · HP ≤ 50%" : "第一階段 · HP > 50%";
        public void TogglePhase() => SecondPhase = !SecondPhase;

        public Skill[] Advance(long now) => Skills.Where(skill => skill.Update(now)).ToArray();
    }
}
