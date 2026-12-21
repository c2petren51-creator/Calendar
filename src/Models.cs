using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace ShtilCalendar
{
    [DataContract]
    public sealed class TaskItem
    {
        [DataMember] public string Id = Guid.NewGuid().ToString("N");
        [DataMember] public string SeriesId = "";
        [DataMember] public string Title = "";
        [DataMember] public string Organization = "";
        [DataMember] public string Notes = "";
        [DataMember] public DateTime Due;
        [DataMember] public int Priority = 1;
        [DataMember] public int RepeatMinutes = 15;
        [DataMember] public int LeadMinutes = 15;
        [DataMember] public DateTime? CompletedAt;
        [DataMember] public DateTime? NextReminder;
        public bool Done { get { return CompletedAt.HasValue; } }
        public bool IsOverdue(DateTime now) { return !Done && Due < now; }
        public bool IsReminderDue(DateTime now)
        {
            return !Done && now >= Due.AddMinutes(-LeadMinutes)
                && (!NextReminder.HasValue || now >= NextReminder.Value);
        }
        public TaskItem Copy()
        {
            return (TaskItem)MemberwiseClone();
        }
    }

    [DataContract]
    public sealed class TaskSeries
    {
        [DataMember] public string Id = Guid.NewGuid().ToString("N");
        [DataMember] public TaskItem Template;
        [DataMember] public string Pattern; // daily, weekdays, weekly, monthly
        [DataMember] public DateTime NextDue;
        [DataMember] public int AnchorDay;
        [DataMember] public bool Active = true;
        public static DateTime Advance(DateTime due, string pattern, int anchor)
        {
            if (pattern == "weekly") return due.AddDays(7);
            if (pattern == "weekdays")
            {
                do { due = due.AddDays(1); } while (due.DayOfWeek == DayOfWeek.Saturday || due.DayOfWeek == DayOfWeek.Sunday);
                return due;
            }
            if (pattern == "monthly")
            {
                DateTime n = new DateTime(due.Year, due.Month, 1).AddMonths(1);
                return n.AddDays(Math.Min(anchor, DateTime.DaysInMonth(n.Year, n.Month)) - 1).Add(due.TimeOfDay);
            }
            return due.AddDays(1);
        }
    }

    [DataContract]
    public sealed class Preferences
    {
        [DataMember] public bool AutoStart = true;
        [DataMember] public bool Sound = true;
        [DataMember] public bool Topmost;
        [DataMember] public bool QuietHours;
        [DataMember] public int WorkStart = 8 * 60;
        [DataMember] public int WorkEnd = 18 * 60;
        [DataMember] public double X = -99999;
        [DataMember] public double Y = -99999;
        [DataMember] public bool Dark;
        [DataMember] public bool FirstRun = true;
    }

    [DataContract]
    public sealed class TaskBook
    {
        [DataMember] public List<TaskItem> Tasks = new List<TaskItem>();
        [DataMember] public List<TaskSeries> Series = new List<TaskSeries>();
        [DataMember] public Preferences Settings = new Preferences();

        public bool Generate(DateTime until)
        {
            bool changed = false;
            if (!Series.Any(x => x.Active && x.NextDue.Date <= until.Date)) return false;
            var existing = new HashSet<string>(Tasks.Where(x => !String.IsNullOrEmpty(x.SeriesId)).Select(x => x.SeriesId + ":" + x.Due.Ticks));
            foreach (TaskSeries s in Series.Where(x => x.Active))
            {
                while (s.NextDue.Date <= until.Date)
                {
                    if (existing.Add(s.Id + ":" + s.NextDue.Ticks))
                    {
                        TaskItem t = s.Template.Copy();
                        t.Id = Guid.NewGuid().ToString("N");
                        t.SeriesId = s.Id;
                        t.Due = s.NextDue;
                        t.CompletedAt = null;
                        t.NextReminder = null;
                        Tasks.Add(t);
                    }
                    s.NextDue = TaskSeries.Advance(s.NextDue, s.Pattern, s.AnchorDay);
                    changed = true;
                }
            }
            return changed;
        }

        public void Add(TaskItem item, string pattern)
        {
            item.CompletedAt = null;
            item.NextReminder = null;
            if (pattern == "none") { item.SeriesId = ""; Tasks.Add(item); return; }
            DateTime first = item.Due;
            if (pattern == "weekdays" && (first.DayOfWeek == DayOfWeek.Saturday || first.DayOfWeek == DayOfWeek.Sunday))
                first = TaskSeries.Advance(first, pattern, first.Day);
            TaskSeries s = new TaskSeries { Template = item.Copy(), Pattern = pattern, NextDue = first, AnchorDay = item.Due.Day };
            Series.Add(s);
            Generate(item.Due.Date > DateTime.Today.AddDays(60) ? item.Due.Date.AddDays(60) : DateTime.Today.AddDays(60));
        }

        public string PatternOf(TaskItem t)
        {
            TaskSeries s = Series.FirstOrDefault(x => x.Id == t.SeriesId && x.Active);
            return s == null ? "none" : s.Pattern;
        }

        public void StopSeriesFrom(TaskItem t)
        {
            TaskSeries s = Series.FirstOrDefault(x => x.Id == t.SeriesId && x.Active);
            if (s == null) return;
            s.Active = false;
            Tasks.RemoveAll(x => x.SeriesId == s.Id && x.Due >= t.Due && !x.Done);
        }
    }

    public sealed class Store
    {
        public readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ShtilCalendar", "Data");
        public string PathName { get { return Path.Combine(Folder, "tasks.json"); } }
        static readonly DataContractJsonSerializer Serializer = new DataContractJsonSerializer(typeof(TaskBook));
        public string RecoveryNotice;
        public TaskBook Load()
        {
            Directory.CreateDirectory(Folder);
            if (!File.Exists(PathName) && !File.Exists(PathName + ".bak")) return new TaskBook();
            try { return Read(PathName); }
            catch (Exception first)
            {
                try
                {
                    TaskBook restored = Read(PathName + ".bak");
                    if (File.Exists(PathName))
                        File.Move(PathName, PathName + ".damaged-" + DateTime.Now.ToString("yyyyMMdd-HHmmssfff"));
                    RecoveryNotice = "Основной файл был недоступен. Восстановлена резервная копия.";
                    return restored;
                }
                catch (Exception second) { throw new IOException("Не удалось открыть задачи и резервную копию. Данные не перезаписаны.", new AggregateException(first, second)); }
            }
        }
        private TaskBook Read(string path)
        {
            using (FileStream f = File.OpenRead(path))
            {
                TaskBook b = (TaskBook)Serializer.ReadObject(f);
                if (b == null || b.Tasks == null || b.Series == null || b.Settings == null) throw new InvalidDataException("Неверный формат данных.");
                foreach (TaskItem t in b.Tasks)
                    if (t == null || String.IsNullOrEmpty(t.Id) || String.IsNullOrEmpty(t.Title) || t.Due.Year < 1900
                        || t.RepeatMinutes < 1 || t.LeadMinutes < 0)
                        throw new InvalidDataException("Повреждена запись задачи.");
                foreach (TaskSeries s in b.Series)
                    if (s == null || s.Template == null || s.NextDue.Year < 1900 || s.AnchorDay < 1 || s.AnchorDay > 31 ||
                        (s.Pattern != "daily" && s.Pattern != "weekdays" && s.Pattern != "weekly" && s.Pattern != "monthly"))
                        throw new InvalidDataException("Повреждена запись повторения.");
                return b;
            }
        }
        public void Save(TaskBook b)
        {
            Directory.CreateDirectory(Folder);
            string tmp = PathName + ".tmp";
            using (FileStream f = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            { Serializer.WriteObject(f, b); f.Flush(true); }
            if (File.Exists(PathName)) File.Replace(tmp, PathName, PathName + ".bak");
            else File.Move(tmp, PathName);
        }
        public void Export(TaskBook b, string target)
        {
            using (FileStream f = File.Create(target))
            { Serializer.WriteObject(f, b); f.Flush(true); }
        }
    }
}
