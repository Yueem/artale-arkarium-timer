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

    internal sealed class Skill
    {
        public readonly string Name;
        public readonly int Duration;
        public readonly string CompactName;
        public readonly string NarrowName;
        public string WarningSpeech { get; }
        public string AppearanceSpeech { get; }
        public string CompletionSpeech { get; }
        public bool IsIdle => !Running && Remaining == Duration;
        public int Remaining { get; private set; }
        public bool Running { get; private set; }
        private long deadline;
        private bool warned;
        private bool announcedAppearance;
        private readonly int appearanceSeconds;

        public string Status => Running ? (Remaining <= 10 ? "即將來臨" : "倒數中")
            : Remaining == 0 ? (CompletionSpeech == null ? "等待實際出招" : "等待施放") : Remaining == Duration ? "待啟動" : "已停止";

        public Skill(string name, int duration, string compactName = null, string narrowName = null, string spokenName = null, string appearanceSpeech = null, int appearanceSeconds = 2, string completionSpeech = null)
        {
            Name = name;
            CompactName = compactName ?? name;
            NarrowName = narrowName ?? CompactName;
            string voiceName = spokenName ?? CompactName;
            WarningSpeech = voiceName + "十秒";
            AppearanceSpeech = appearanceSpeech ?? voiceName + "出現";
            this.appearanceSeconds = appearanceSeconds;
            CompletionSpeech = completionSpeech;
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
            announcedAppearance = false;
        }

        public void Stop() => Running = false;

        public bool InvertReadout(long now)
        {
            if (!Running || Remaining < 1 || Remaining > 10) return false;
            if (Remaining > 5) return true;

            int interval = Remaining <= 2 ? 250 : 500;
            return (now / interval) % 2 == 0;
        }

        public SkillAlert Update(long now)
        {
            if (!Running) return SkillAlert.None;
            Remaining = Math.Max(0, (int)Math.Ceiling((deadline - now) / 1000.0));
            if (Remaining == 0)
            {
                Stop();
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

    internal sealed class TimerState
    {
        public const int BossSkillCount = 6;
        public const int PotLidSkillCount = BossSkillCount + 1;
        public const int SmokeBombIndex = PotLidSkillCount;
        public const int SkillCount = SmokeBombIndex + 1;

        public readonly Skill[] Skills =
        {
            new Skill("魅惑", 90), new Skill("閃電", 30), new Skill("白蛇", 150),
            new Skill("反盾停手", 110, narrowName: "反盾", spokenName: "反盾", appearanceSpeech: "反盾停手", appearanceSeconds: 3), new Skill("活屍（聖盾釋放）", 120, "活屍"), new Skill("異界的祭祀", 180, narrowName: "祭祀", spokenName: "小怪"),
            new Skill("鍋蓋", 60, completionSpeech: "翔哥鍋蓋"),
            new Skill("煙霧彈", 60, spokenName: "煙霧", appearanceSpeech: "煙霧消失")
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
