using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;

namespace ShtilCalendar
{
    internal static class CalendarTests
    {
        static int passed;
        static void Assert(bool value,string label)
        { if(!value)throw new Exception("Test failed: "+label);passed++;Console.WriteLine("OK: "+label); }
        static void Main()
        {
            DateTime now=new DateTime(2026,12,18,10,0,0);
            TaskItem t=new TaskItem{Title="Test",Due=now,LeadMinutes=15,RepeatMinutes=15};
            Assert(!t.IsReminderDue(now.AddMinutes(-16)),"no premature notification");
            Assert(t.IsReminderDue(now.AddMinutes(-15)),"lead reminder");
            t.NextReminder=now.AddMinutes(15);
            Assert(!t.IsReminderDue(now.AddMinutes(14)),"repeat waits");
            Assert(t.IsReminderDue(now.AddMinutes(15)),"repeat fires");
            Assert(t.IsOverdue(now.AddMinutes(1)),"past deadline");
            t.CompletedAt=now;
            Assert(!t.IsReminderDue(now.AddDays(2))&&!t.IsOverdue(now.AddDays(2)),"completion stops reminders");
            t.CompletedAt=null;t.NextReminder=null;
            Assert(t.IsReminderDue(now.AddDays(1)),"restored task remains overdue");
            DateTime jan=new DateTime(2027,1,31,9,30,0);
            DateTime feb=TaskSeries.Advance(jan,"monthly",31);
            Assert(feb==new DateTime(2027,2,28,9,30,0),"monthly short month");
            Assert(TaskSeries.Advance(feb,"monthly",31)==new DateTime(2027,3,31,9,30,0),"monthly preserves anchor");
            Assert(TaskSeries.Advance(new DateTime(2028,1,31,9,0,0),"monthly",31).Day==29,"leap year");
            Assert(TaskSeries.Advance(now,"weekdays",18)==now.AddDays(3),"Friday to Monday");
            Assert(TaskSeries.Advance(now,"weekly",18)==now.AddDays(7),"weekly");
            TaskBook book=new TaskBook();
            DateTime baseDue=DateTime.Today.AddHours(9);
            book.Add(new TaskItem{Title="Daily",Due=baseDue},"daily");
            Assert(book.Tasks.Count==61,"recurring 60-day horizon");
            TaskItem first=book.Tasks.OrderBy(x=>x.Due).First();first.CompletedAt=baseDue;
            Assert(book.Generate(DateTime.Today.AddDays(62))&&book.Tasks.Count==63,"missed days independently generated");
            Assert(!book.Generate(DateTime.Today.AddDays(62))&&book.Tasks.Count==63,"no duplicate occurrence");
            TaskItem second=book.Tasks.OrderBy(x=>x.Due).Skip(1).First();
            book.StopSeriesFrom(second);
            Assert(book.Tasks.Count==1&&book.Tasks[0].Done,"stop future preserves history");
            Assert(!book.Generate(DateTime.Today.AddDays(90)),"stopped series never regenerates");
            DataContractJsonSerializer ser=new DataContractJsonSerializer(typeof(TaskBook));
            using(MemoryStream ms=new MemoryStream())
            {
                ser.WriteObject(ms,book);ms.Position=0;TaskBook restored=(TaskBook)ser.ReadObject(ms);
                Assert(restored.Tasks.Count==1&&restored.Tasks[0].Done&&restored.Tasks[0].Due==first.Due&&restored.Series.Count==1,"JSON roundtrip");
            }
            Console.WriteLine("Passed "+passed+" tests.");
        }
    }
}
