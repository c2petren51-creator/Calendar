using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ShtilCalendar
{
    internal sealed class WidgetWindow : Window
    {
        readonly Controller app;
        StackPanel root, tasks;
        TextBlock date, counts, status;
        ProgressBar progress;
        Border frame;
        bool initial = true;
        public WidgetWindow(Controller controller)
        {
            app=controller;
            UI.WindowBase(this); Title="Рабочий календарь"; Width=365; Height=Math.Min(640, SystemParameters.WorkArea.Height-20);
            MinHeight=Math.Min(400,Height); MinWidth=340; ResizeMode=ResizeMode.NoResize; WindowStyle=WindowStyle.None;
            AllowsTransparency=true; Background=Brushes.Transparent; ShowInTaskbar=false; ShowActivated=false;
            WindowStartupLocation=WindowStartupLocation.Manual; Topmost=app.Book.Settings.Topmost;
            Rect area=SystemParameters.WorkArea;
            Left=app.Book.Settings.X < -90000 ? area.Right-Width-18 : app.Book.Settings.X;
            Top=app.Book.Settings.Y < -90000 ? area.Top+18 : app.Book.Settings.Y;
            if(Left+Width < area.Left+40 || Left > area.Right-40 || Top+Height < area.Top+40 || Top > area.Bottom-40)
            { Left=area.Right-Width-18; Top=area.Top+18; }
            Build();
            LocationChanged += delegate { if (!initial) app.PositionChanged(); };
            Loaded += delegate { initial=false; };
            Closing += delegate(object s,System.ComponentModel.CancelEventArgs e) { if(!app.Exiting){e.Cancel=true;Hide();} };
        }
        public void Build()
        {
            DockPanel dock = new DockPanel();
            frame = new Border { Background=UI.Bg, BorderBrush=UI.Stroke, BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(14),Padding=new Thickness(14),Child=dock };
            Content=frame;
            root=new StackPanel();
            DockPanel.SetDock(root,Dock.Top);dock.Children.Add(root);
            Grid bar=new Grid();
            bar.ColumnDefinitions.Add(new ColumnDefinition());bar.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            StackPanel heading=UI.Stack(UI.Text("РАБОЧИЙ КАЛЕНДАРЬ",11,UI.Accent,true),UI.Text("Мои задачи",23,UI.Ink,true));
            heading.Cursor=Cursors.SizeAll;heading.MouseLeftButtonDown+=delegate { try{DragMove();}catch(InvalidOperationException){} };
            bar.Children.Add(heading);
            StackPanel buttons=UI.Row(UI.Button("⚙",app.OpenSettings,false,true),UI.HSpace(4),UI.Button("−",delegate{Hide();},false,true));
            Grid.SetColumn(buttons,1);bar.Children.Add(buttons);root.Children.Add(bar);
            date=UI.Text("",13,UI.Muted);root.Children.Add(UI.Space(8));root.Children.Add(date);
            counts=UI.Text("",12,UI.Muted);root.Children.Add(UI.Space(10));root.Children.Add(counts);root.Children.Add(UI.Space(6));
            progress=new ProgressBar{Minimum=0,Maximum=1,Height=5,Foreground=UI.Accent,Background=UI.Stroke,BorderThickness=new Thickness(0)};
            root.Children.Add(progress);root.Children.Add(UI.Space(12));
            Grid actions=new Grid();actions.ColumnDefinitions.Add(new ColumnDefinition());actions.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            actions.Children.Add(UI.Button("+ Новая задача",delegate{app.CreateTask(DateTime.Today);},true));
            Button manage=UI.Button("Календарь",app.OpenManager);manage.Margin=new Thickness(8,0,0,0);Grid.SetColumn(manage,1);actions.Children.Add(manage);
            root.Children.Add(actions);root.Children.Add(UI.Space(12));
            status=UI.Text("",11,UI.Muted);DockPanel.SetDock(status,Dock.Bottom);status.Margin=new Thickness(0,7,0,0);dock.Children.Add(status);
            tasks=new StackPanel();dock.Children.Add(UI.Scroll(tasks));Refresh();
        }
        public void Refresh()
        {
            if(tasks==null)return;
            date.Text=UI.DateLabel(DateTime.Today);
            var today=app.Book.Tasks.Where(t=>t.Due.Date==DateTime.Today).ToList();
            var overdue=app.Book.Tasks.Where(t=>t.IsOverdue(DateTime.Now)&&t.Due.Date<DateTime.Today).OrderBy(t=>t.Due).ToList();
            int done=today.Count(x=>x.Done);
            counts.Text=String.Format("Сегодня: {0} из {1}  ·  Просрочено: {2}",done,today.Count,app.Book.Tasks.Count(t=>t.IsOverdue(DateTime.Now)));
            progress.Value=today.Count==0?0:(double)done/today.Count;
            tasks.Children.Clear();
            if(overdue.Count>0)
            {
                tasks.Children.Add(UI.Text("ПРОСРОЧЕНО",11,UI.Error,true));tasks.Children.Add(UI.Space(6));
                foreach(TaskItem t in overdue.Take(40)) Add(t);
                if(overdue.Count>40)tasks.Children.Add(UI.Text("Ещё "+(overdue.Count-40)+" — в календаре.",12,UI.Muted));
            }
            var waiting=today.Where(t=>!t.Done).OrderBy(t=>t.Due).ThenByDescending(t=>t.Priority).ToList();
            if(waiting.Count>0)
            {
                tasks.Children.Add(UI.Text("СЕГОДНЯ",11,UI.Muted,true));tasks.Children.Add(UI.Space(6));
                foreach(TaskItem t in waiting)Add(t);
            }
            if(overdue.Count==0 && waiting.Count==0)
            {
                StackPanel no=UI.Stack(UI.Text("✓",26,UI.Accent,true),UI.Text("На сегодня всё спокойно",17,UI.Ink,true),UI.Space(4),UI.Text("Нет невыполненных задач на сегодня. Добавьте новую или откройте календарь.",13,UI.Muted));
                tasks.Children.Add(UI.Panel(no,15));
                TaskItem next=app.Book.Tasks.Where(t=>!t.Done&&t.Due.Date>DateTime.Today).OrderBy(t=>t.Due).FirstOrDefault();
                if(next!=null){tasks.Children.Add(UI.Space());tasks.Children.Add(UI.Text("БЛИЖАЙШАЯ ЗАДАЧА",11,UI.Muted,true));tasks.Children.Add(UI.Space(6));Add(next);}
            }
            if(done>0)
            {
                tasks.Children.Add(UI.Text("ВЫПОЛНЕНО",11,UI.Good,true));tasks.Children.Add(UI.Space(6));
                foreach(TaskItem t in today.Where(t=>t.Done).OrderByDescending(t=>t.CompletedAt))Add(t);
            }
            status.Text=app.SaveError==null ? "Напоминания активны  ·  Работает в фоне" : "Не удалось сохранить данные: " + app.SaveError;
            status.Foreground=app.SaveError==null?UI.Muted:UI.Error;
        }
        void Add(TaskItem t) { tasks.Children.Add(UI.TaskCard(t,delegate{app.Complete(t);},t.Done?null:(Action)delegate{app.Edit(t);},true)); }
    }

    internal sealed class ManagerWindow : Window
    {
        readonly Controller app;
        Calendar calendar;
        StackPanel results;
        ComboBox filter;
        TextBox search, org;
        TextBlock header, summary;
        bool ready;
        public ManagerWindow(Controller controller)
        {
            app=controller;UI.WindowBase(this);Title="Рабочий календарь — задачи"; Width=1010;Height=740;
            MinWidth=780;MinHeight=515;WindowStartupLocation=WindowStartupLocation.CenterScreen;ShowInTaskbar=true;
            Build();Closing+=delegate{app.ManagerClosed(this);};
        }
        void Build()
        {
            ready=false;
            Grid layout=new Grid{Margin=new Thickness(24)};
            layout.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(275)});
            layout.ColumnDefinitions.Add(new ColumnDefinition());
            layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});layout.RowDefinitions.Add(new RowDefinition());
            Grid top=new Grid();top.ColumnDefinitions.Add(new ColumnDefinition());top.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            StackPanel name=UI.Stack(UI.Text("РАБОЧИЙ КАЛЕНДАРЬ",11,UI.Accent,true),UI.Text("Планирование задач",27,UI.Ink,true));top.Children.Add(name);
            StackPanel cmds=UI.Row(UI.Button("Настройки",app.OpenSettings),UI.HSpace(),UI.Button("+ Новая задача",delegate{app.CreateTask(calendar.SelectedDate??DateTime.Today);},true));Grid.SetColumn(cmds,1);top.Children.Add(cmds);
            Grid.SetColumnSpan(top,2);top.Margin=new Thickness(0,0,0,18);layout.Children.Add(top);
            StackPanel left=new StackPanel();left.Margin=new Thickness(0,0,16,0);
            calendar=new Calendar { SelectedDate=DateTime.Today,DisplayDate=DateTime.Today,FirstDayOfWeek=DayOfWeek.Monday,
                SelectionMode=CalendarSelectionMode.SingleDate,DisplayDateStart=DateTime.Today.AddYears(-10),DisplayDateEnd=DateTime.Today.AddYears(10),HorizontalAlignment=HorizontalAlignment.Center };
            StackPanel cal=UI.Stack(UI.Text("Выберите дату",15,UI.Ink,true),UI.Space(9),calendar);
            left.Children.Add(UI.Panel(cal,12));left.Children.Add(UI.Space(12));
            StackPanel filters=new StackPanel();filters.Children.Add(UI.Text("Фильтры",15,UI.Ink,true));
            filter=UI.Combo(new[]{"На выбранную дату","Сегодня","Просроченные","Все невыполненные","История выполнения"},0);
            UI.FormField(filters,"Показать",filter);
            search=UI.Input();UI.FormField(filters,"Поиск по названию",search);
            org=UI.Input();UI.FormField(filters,"Организация (название)",org);
            left.Children.Add(UI.Panel(filters,12));left.Children.Add(UI.Space(12));
            left.Children.Add(UI.Text("Невыполненные задачи не исчезают после окончания дня.",12,UI.Muted));
            ScrollViewer leftScroll=UI.Scroll(left);Grid.SetRow(leftScroll,1);layout.Children.Add(leftScroll);
            DockPanel right=new DockPanel();StackPanel rightTop=new StackPanel();
            header=UI.Text("",20,UI.Ink,true);summary=UI.Text("",13,UI.Muted);rightTop.Children.Add(header);rightTop.Children.Add(summary);rightTop.Children.Add(UI.Space(12));
            DockPanel.SetDock(rightTop,Dock.Top);right.Children.Add(rightTop);
            results=new StackPanel();right.Children.Add(UI.Scroll(results));Grid.SetRow(right,1);Grid.SetColumn(right,1);layout.Children.Add(right);
            Content=layout;
            calendar.SelectedDatesChanged+=delegate{if(ready){filter.SelectedIndex=0;Refresh();}};
            filter.SelectionChanged+=delegate{if(ready)Refresh();};
            search.TextChanged+=delegate{if(ready)Refresh();};org.TextChanged+=delegate{if(ready)Refresh();};
            ready=true;Refresh();
        }
        public void Rebuild(){Build();}
        public void Refresh()
        {
            if(!ready)return;
            DateTime day=calendar.SelectedDate??DateTime.Today;
            if(app.Book.Generate(day.AddDays(60)))app.Save();
            IEnumerable<TaskItem> items=app.Book.Tasks;
            int mode=filter.SelectedIndex;
            if(mode==0){items=items.Where(t=>t.Due.Date==day.Date);header.Text=UI.DateLabel(day);}
            else if(mode==1){items=items.Where(t=>t.Due.Date==DateTime.Today);header.Text="Сегодня";}
            else if(mode==2){items=items.Where(t=>t.IsOverdue(DateTime.Now));header.Text="Просроченные задачи";}
            else if(mode==3){items=items.Where(t=>!t.Done);header.Text="Все невыполненные задачи";}
            else{items=items.Where(t=>t.Done);header.Text="История выполнения";}
            if(!String.IsNullOrWhiteSpace(search.Text))items=items.Where(t=>(t.Title??"").IndexOf(search.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0);
            if(!String.IsNullOrWhiteSpace(org.Text))items=items.Where(t=>(t.Organization??"").IndexOf(org.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0);
            var list=(mode==4?items.OrderByDescending(t=>t.CompletedAt):items.OrderBy(t=>t.Done).ThenBy(t=>t.Due).ThenByDescending(t=>t.Priority)).ToList();
            summary.Text=String.Format("Задач: {0}  ·  Выполнено: {1}  ·  Просрочено: {2}",list.Count,list.Count(x=>x.Done),list.Count(x=>x.IsOverdue(DateTime.Now)));
            results.Children.Clear();
            if(list.Count==0)results.Children.Add(UI.Panel(UI.Stack(UI.Text("Нет задач",18,UI.Ink,true),UI.Space(5),UI.Text("Измените фильтр или добавьте задачу на выбранную дату.",13,UI.Muted))));
            if(list.Count>150)results.Children.Add(UI.Panel(UI.Text("Показаны первые 150 задач. Уточните дату или фильтр, чтобы найти остальные.",12,UI.Muted)));
            foreach(TaskItem t in list.Take(150))
            {
                StackPanel card=new StackPanel();
                card.Children.Add(UI.TaskCard(t,delegate{app.Complete(t);},t.Done?null:(Action)delegate{app.Edit(t);},false,t.Done?null:(Action)delegate{app.Snooze(t);}));
                StackPanel details=UI.Row(UI.Text(app.Book.PatternOf(t)=="none"?"Разовая задача": "Повторяющаяся задача",11,UI.Muted),UI.HSpace(),UI.Button("Удалить",delegate{app.Remove(t);},false,true));
                details.Margin=new Thickness(8,-4,0,12);card.Children.Add(details);results.Children.Add(card);
            }
        }
    }

    internal sealed class ReminderWindow : Window
    {
        readonly Controller app; readonly StackPanel cards; readonly TextBlock heading;
        public ReminderWindow(Controller controller)
        {
            app=controller;UI.WindowBase(this);Title="Напоминание о задаче";Width=420;Height=Math.Min(460,SystemParameters.WorkArea.Height-20);
            ResizeMode=ResizeMode.CanResizeWithGrip;ShowInTaskbar=false;ShowActivated=false;Topmost=true;WindowStartupLocation=WindowStartupLocation.Manual;
            Rect a=SystemParameters.WorkArea;Left=a.Right-Width-18;Top=a.Bottom-Height-18;
            DockPanel d=new DockPanel{Margin=new Thickness(16)};
            StackPanel top=UI.Stack(UI.Text("НАПОМИНАНИЕ",11,UI.Accent,true));
            heading=UI.Text("",21,UI.Ink,true);top.Children.Add(heading);top.Children.Add(UI.Text("Закрытие окна не завершает задачу.",12,UI.Muted));top.Children.Add(UI.Space(12));
            DockPanel.SetDock(top,Dock.Top);d.Children.Add(top);
            StackPanel foot=UI.Row(UI.Button("Открыть календарь",app.OpenManager,false,true),UI.HSpace(),UI.Button("Закрыть",delegate{app.DismissReminders();},false,true));
            DockPanel.SetDock(foot,Dock.Bottom);d.Children.Add(foot);
            cards=new StackPanel();d.Children.Add(UI.Scroll(cards));Content=d;
            Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e){if(!app.Exiting){e.Cancel=true;app.DismissReminders();}};
        }
        public void SetTasks(IEnumerable<TaskItem> items)
        {
            var list=items.OrderByDescending(t=>t.Priority).ThenBy(t=>t.Due).ToList();
            heading.Text="Требуют внимания: "+list.Count;cards.Children.Clear();
            foreach(TaskItem t in list.Take(40))cards.Children.Add(UI.TaskCard(t,delegate{app.Complete(t);},null,true,delegate{app.Snooze(t);}));
            if(list.Count==0)Hide();
        }
    }
}
