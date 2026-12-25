using System;
using System.Collections.Generic;
using System.Linq;

namespace Artale.Desktop
{
    internal enum SkillAlert
    {
        None,
        Warning,
        Appearance,
        Completed
    }

    internal class Skill
    {
        public readonly string Name;
        public readonly int Duration;
        public readonly string CompactName;
        public readonly string NarrowName;
        public string WarningSpeech { get; }
        public string AppearanceSpeech { get; }
        public string CompletionSpeech { get; }
        public bool AllowsEarlyRestart { get; }
        public bool IsIdle => !Running && Remaining == Duration;
        public int Remaining { get; protected set; }
        public bool Running { get; protected set; }
        public long? OrderDeadline { get; private set; }
        private bool warned;
        private bool announcedAppearance;
        private readonly int appearanceSeconds;
        private readonly bool flashBeforeExpiry;

        public bool Imminent => flashBeforeExpiry && Running && Remaining >= 1 && Remaining <= 10;

        public string Status => Running ? (Imminent ? "即將來臨" : "倒數中")
            : Remaining == 0 ? (CompletionSpeech == null ? "等待實際出招" : "等待施放") : Remaining == Duration ? "待啟動" : "已停止";

        public Skill(string name, int duration, string compactName = null, string narrowName = null, string spokenName = null,
            string appearanceSpeech = null, int appearanceSeconds = 2, string completionSpeech = null,
            bool flashBeforeExpiry = true, bool allowsEarlyRestart = true)
        {
            Name = name;
            CompactName = compactName ?? name;
            NarrowName = narrowName ?? CompactName;
            string voiceName = spokenName ?? CompactName;
            WarningSpeech = voiceName + "十秒";
            AppearanceSpeech = appearanceSpeech ?? voiceName + "出現";
            this.appearanceSeconds = appearanceSeconds;
            this.flashBeforeExpiry = flashBeforeExpiry;
            CompletionSpeech = completionSpeech;
            AllowsEarlyRestart = allowsEarlyRestart;
            Duration = duration;
            Remaining = duration;
        }

        public virtual bool Start(long now)
        {
            if (Running && !AllowsEarlyRestart) return false;
            Reset();
            OrderDeadline = now + Duration * 1000L;
            Running = true;
            return true;
        }

        public virtual void Reset()
        {
            Remaining = Duration;
            Running = false;
            OrderDeadline = null;
            warned = false;
            announcedAppearance = false;
        }

        public virtual void Stop()
        {
            Running = false;
            OrderDeadline = null;
        }

        public bool InvertReadout(long now)
        {
            if (!Imminent) return false;
            if (Remaining > 5) return true;

            int interval = Remaining <= 2 ? 250 : 500;
            return (now / interval) % 2 == 0;
        }

        public virtual SkillAlert Update(long now)
        {
            if (!Running) return SkillAlert.None;
            Remaining = Math.Max(0, (int)Math.Ceiling((OrderDeadline.Value - now) / 1000.0));
            if (Remaining == 0)
            {
                // Keep the deadline visible until the player confirms a new cast, stops, or resets.
                Running = false;
                return CompletionSpeech == null ? SkillAlert.None : SkillAlert.Completed;
            }
            if (CompletionSpeech != null) return SkillAlert.None;
            if (Remaining <= appearanceSeconds && !announcedAppearance)
            {
                announcedAppearance = true;
                warned = true;
                return SkillAlert.Appearance;
            }
            if (Remaining > 10 || warned) return SkillAlert.None;
            warned = true;
            return SkillAlert.Warning;
        }
    }

    internal sealed class PoisonMist : Skill
    {
        public const int MinimumCapacity = 1;
        public const int MaximumCapacity = 6;
        private readonly Queue<long> deadlines = new Queue<long>(MaximumCapacity);
        private bool recovered;

        public PoisonMist() : base("毒霧", 40, completionSpeech: "補毒霧", flashBeforeExpiry: false) { }

        public int Capacity { get; private set; } = MaximumCapacity;
        public int Available => Math.Max(0, Capacity - deadlines.Count);

        public void SetCapacity(int capacity)
        {
            if (capacity < MinimumCapacity || capacity > MaximumCapacity)
                throw new ArgumentOutOfRangeException(nameof(capacity));
            Capacity = capacity;
        }

        public int[] Cooldowns(long now) => deadlines.Select(deadline => RemainingSeconds(deadline, now)).ToArray();

        public override bool Start(long now)
        {
            RefreshCharges(now);
            if (Available == 0) return false;
            deadlines.Enqueue(now + Duration * 1000L);
            UpdateReadout(now);
            return true;
        }

        public override SkillAlert Update(long now)
        {
            if (!Running && !recovered) return SkillAlert.None;
            RefreshCharges(now);
            if (!recovered) return SkillAlert.None;
            recovered = false;
            return SkillAlert.Completed;
        }

        public override void Reset()
        {
            deadlines.Clear();
            recovered = false;
            base.Reset();
        }

        public override void Stop() => Reset();

        private void RefreshCharges(long now)
        {
            while (deadlines.Count > 0 && deadlines.Peek() <= now)
            {
                deadlines.Dequeue();
                if (Available > 0) recovered = true;
            }
            UpdateReadout(now);
        }

        private void UpdateReadout(long now)
        {
            Running = deadlines.Count > 0;
            Remaining = Running ? RemainingSeconds(deadlines.Peek(), now) : Duration;
        }

        private static int RemainingSeconds(long deadline, long now) =>
            Math.Max(0, (int)Math.Ceiling((deadline - now) / 1000.0));
    }

    internal sealed class TimerState
    {
        public const int BossSkillCount = 6;
        public const int PotLidSkillCount = BossSkillCount + 1;
        public const int SmokeBombIndex = PotLidSkillCount;
        public const int PoisonMistIndex = SmokeBombIndex + 1;
        public const int FlameInfernoIndex = PoisonMistIndex + 1;
        public const int SkillCount = FlameInfernoIndex + 1;

        public readonly Skill[] Skills =
        {
            new Skill("魅惑", 90), new Skill("閃電", 30), new Skill("白蛇", 150),
            new Skill("反盾停手", 110, narrowName: "反盾", spokenName: "反盾", appearanceSpeech: "反盾停手", appearanceSeconds: 3), new Skill("活屍", 120), new Skill("異界的祭祀", 180, narrowName: "祭祀", spokenName: "小怪"),
            new Skill("鍋蓋", 60, completionSpeech: "翔哥鍋蓋", allowsEarlyRestart: false),
            new Skill("煙霧彈", 60, spokenName: "煙霧", appearanceSpeech: "煙霧消失"),
            new PoisonMist(),
            new Skill("炎靈地獄", 15, narrowName: "炎靈", completionSpeech: "炎靈地獄", flashBeforeExpiry: false)
        };

        public int RunningCount => Skills.Count(skill => skill.Running);

        public (Skill Skill, SkillAlert Kind)[] Advance(long now)
        {
            List<(Skill Skill, SkillAlert Kind)> alerts = null;
            foreach (var skill in Skills)
            {
                var kind = skill.Update(now);
                if (kind == SkillAlert.None) continue;
                if (alerts == null) alerts = new List<(Skill, SkillAlert)>();
                alerts.Add((skill, kind));
            }
            return alerts?.ToArray() ?? Array.Empty<(Skill, SkillAlert)>();
        }
    }
}
