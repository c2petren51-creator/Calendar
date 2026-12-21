using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ShtilCalendar
{
    internal sealed class TaskDialog : Window
    {
        readonly TextBox title, org, notes, time, interval, lead;
        readonly DatePicker date;
        readonly ComboBox priority, repeat;
        readonly TextBlock error;
        readonly TaskItem source;
        readonly bool keepSeries;
        public TaskItem Result;
        public string Pattern;
        public static readonly string[] Patterns = { "none", "daily", "weekdays", "weekly", "monthly" };
        public TaskDialog(TaskItem task, DateTime initial, string pattern, bool singleOnly)
        {
            source = task; keepSeries = singleOnly;
            UI.WindowBase(this); Title = task == null ? "Новая задача" : "Изменить задачу";
            Width = 515; Height = 750; MinWidth = 390; MinHeight = 450; MaxHeight = Math.Max(450,SystemParameters.WorkArea.Height - 30);
            WindowStartupLocation = WindowStartupLocation.CenterOwner; ShowInTaskbar = false;
            DockPanel root = new DockPanel { Margin = new Thickness(22) };
            StackPanel footer = new StackPanel();
            error = UI.Text("",12,UI.Error); footer.Children.Add(error); footer.Children.Add(UI.Space());
            StackPanel row = UI.Row(UI.Button("Отмена", delegate { DialogResult = false; }), UI.HSpace(), UI.Button("Сохранить задачу", Save, true));
            row.HorizontalAlignment = HorizontalAlignment.Right; footer.Children.Add(row);
            DockPanel.SetDock(footer,Dock.Bottom); root.Children.Add(footer);
            StackPanel form = new StackPanel();
            form.Children.Add(UI.Text(Title,24,UI.Ink,true));
            form.Children.Add(UI.Text("Задача будет напоминать о себе до отметки о выполнении.",13,UI.Muted));
            title = UI.Input(task == null ? "" : task.Title); title.MaxLength=200;
            UI.FormField(form,"Что необходимо сделать",title);
            org = UI.Input(task == null ? "" : task.Organization); org.MaxLength=100;
            ComboBox orgChoice = UI.Combo(new[] {"Выбрать организацию…", "ООО «Странник»", "ООО «Штиль»", "ИП Ройтман", "ИП Маковецких", "Все организации"},0);
            orgChoice.SelectionChanged += delegate { if(orgChoice.SelectedIndex > 0) org.Text = (string)orgChoice.SelectedItem; };
            UI.FormField(form,"Организация",org); form.Children.Add(UI.Space(5)); form.Children.Add(orgChoice);
            DateTime due = task == null ? (initial.Date == DateTime.Today ? DateTime.Now.AddMinutes(5) : initial.Date.AddHours(9)) : task.Due;
            due = new DateTime(due.Year,due.Month,due.Day,due.Hour,due.Minute,0);
            date = new DatePicker { SelectedDate = due.Date, FontSize = 14, MinHeight = 34, SelectedDateFormat = DatePickerFormat.Short };
            time = UI.Input(due.ToString("HH:mm")); time.MaxLength=5;
            Grid when = new Grid();
            when.ColumnDefinitions.Add(new ColumnDefinition()); when.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            StackPanel d = new StackPanel(); UI.FormField(d,"Дата",date); d.Margin = new Thickness(0,0,10,0);
            StackPanel h = new StackPanel(); UI.FormField(h,"Время (ЧЧ:ММ)",time); Grid.SetColumn(h,1);
            when.Children.Add(d);when.Children.Add(h);form.Children.Add(when);
            priority = UI.Combo(new[] {"Низкий","Обычный","Высокий"},task == null ? 1 : Math.Max(0,Math.Min(2,task.Priority)));
            UI.FormField(form,"Приоритет",priority);
            repeat = UI.Combo(new[] {"Один раз","Каждый день","По будням (Пн–Пт)","Каждую неделю","Каждый месяц"},Math.Max(0,Array.IndexOf(Patterns,pattern)));
            repeat.IsEnabled = !singleOnly; UI.FormField(form,"Периодичность задачи",repeat);
            if(singleOnly) form.Children.Add(UI.Text("Меняется только выбранное повторение.",11,UI.Muted));
            Grid timing = new Grid(); timing.ColumnDefinitions.Add(new ColumnDefinition()); timing.ColumnDefinitions.Add(new ColumnDefinition());
            StackPanel a = new StackPanel(); a.Margin = new Thickness(0,0,10,0);
            interval = UI.Input((task == null ? 15 : task.RepeatMinutes).ToString()); interval.MaxLength=4; UI.FormField(a,"Повтор каждые, мин.",interval);
            StackPanel b = new StackPanel(); lead = UI.Input((task == null ? 15 : task.LeadMinutes).ToString()); lead.MaxLength=4; UI.FormField(b,"Напомнить заранее, мин.",lead); Grid.SetColumn(b,1);
            timing.Children.Add(a);timing.Children.Add(b);form.Children.Add(timing);
            notes = UI.Input(task == null ? "" : task.Notes,true); notes.MaxLength=3000;
            UI.FormField(form,"Комментарий",notes); form.Children.Add(UI.Space(12));
            root.Children.Add(UI.Scroll(form)); Content = root;
            Loaded += delegate { title.Focus(); };
        }
        void Save()
        {
            int rm, lm; TimeSpan at;
            if (String.IsNullOrWhiteSpace(title.Text)) { error.Text = "Введите название задачи."; return; }
            if (!date.SelectedDate.HasValue || !TryTime(time.Text, out at)) { error.Text = "Укажите дату и время в формате ЧЧ:ММ."; return; }
            if (!Int32.TryParse(interval.Text, out rm) || rm < 1 || rm > 1440) { error.Text = "Интервал напоминаний должен быть от 1 до 1440 минут."; return; }
            if (!Int32.TryParse(lead.Text, out lm) || lm < 0 || lm > 1440) { error.Text = "Упреждение должно быть от 0 до 1440 минут."; return; }
            DateTime due = date.SelectedDate.Value.Date.Add(at);
            if (due.Date < DateTime.Today.AddYears(-2) || due.Date > DateTime.Today.AddYears(10)) { error.Text = "Дата должна отстоять не более чем на 2 года назад или 10 лет вперёд."; return; }
            Result = source == null ? new TaskItem() : source.Copy();
            Result.Title = title.Text.Trim(); Result.Organization = org.Text.Trim(); Result.Notes = notes.Text.Trim();
            Result.Due = due; Result.Priority = priority.SelectedIndex; Result.RepeatMinutes = rm; Result.LeadMinutes = lm;
            Result.NextReminder = null;
            Pattern = keepSeries ? "none" : Patterns[Math.Max(0,repeat.SelectedIndex)];
            if (!keepSeries && Pattern == "weekdays" && (due.DayOfWeek == DayOfWeek.Saturday || due.DayOfWeek == DayOfWeek.Sunday))
            { error.Text = "Для повторения по будням выберите рабочий день."; return; }
            DialogResult = true;
        }
        public static bool TryTime(string text, out TimeSpan result)
        {
            DateTime dt;
            bool ok = DateTime.TryParseExact(text.Trim(),new[]{"HH:mm","H:mm"},CultureInfo.InvariantCulture,DateTimeStyles.None,out dt);
            result = ok ? dt.TimeOfDay : TimeSpan.Zero; return ok;
        }
    }

    internal sealed class SettingsDialog : Window
    {
        readonly CheckBox startup,sound,top,quiet,dark;
        readonly TextBox from,to;
        readonly TextBlock error;
        readonly Preferences original;
        public SettingsDialog(Controller app)
        {
            original = app.Book.Settings;
            UI.WindowBase(this); Title = "Настройки"; Width = 485; Height = 530; MaxHeight = SystemParameters.WorkArea.Height - 20;
            WindowStartupLocation = WindowStartupLocation.CenterOwner; ShowInTaskbar = false;
            StackPanel p = new StackPanel { Margin = new Thickness(24) };
            p.Children.Add(UI.Text("Настройки",24,UI.Ink,true)); p.Children.Add(UI.Text("Уведомления и поведение виджета",13,UI.Muted));p.Children.Add(UI.Space(14));
            startup=UI.Check("Запускать при входе в Windows",app.IsAutoStart());
            sound=UI.Check("Звуковой сигнал",original.Sound);
            top=UI.Check("Виджет поверх остальных окон",original.Topmost);
            dark=UI.Check("Тёмная тема",original.Dark);
            quiet=UI.Check("Напоминать только в рабочие часы",original.QuietHours);
            p.Children.Add(startup);p.Children.Add(sound);p.Children.Add(top);p.Children.Add(dark);p.Children.Add(quiet);
            from=UI.Input(TimeSpan.FromMinutes(original.WorkStart).ToString(@"hh\:mm")); from.Width=93;
            to=UI.Input(TimeSpan.FromMinutes(original.WorkEnd).ToString(@"hh\:mm")); to.Width=93;
            p.Children.Add(UI.Row(UI.Text("С",13),UI.HSpace(),from,UI.HSpace(),UI.Text("до",13),UI.HSpace(),to));
            p.Children.Add(UI.Space()); p.Children.Add(UI.Text("Если часы ограничены, просроченные задачи напомнят о себе при начале следующего рабочего периода. Все задачи сохраняются.",12,UI.Muted));
            p.Children.Add(UI.Space(15)); p.Children.Add(UI.Row(UI.Button("Экспорт данных",app.Export,false,true),UI.HSpace(),UI.Button("Папка данных",app.OpenData,false,true)));
            error=UI.Text("",12,UI.Error);p.Children.Add(error);p.Children.Add(UI.Space(15));
            StackPanel row=UI.Row(UI.Button("Отмена",delegate{DialogResult=false;}),UI.HSpace(),UI.Button("Сохранить",Save,true));row.HorizontalAlignment=HorizontalAlignment.Right;p.Children.Add(row);
            Content=UI.Scroll(p);
        }
        void Save()
        {
            TimeSpan a,b;
            if (!TaskDialog.TryTime(from.Text,out a)||!TaskDialog.TryTime(to.Text,out b)||a==b) {error.Text="Проверьте рабочие часы: начало и конец должны различаться.";return;}
            original.AutoStart=startup.IsChecked==true;original.Sound=sound.IsChecked==true;original.Topmost=top.IsChecked==true;
            original.Dark=dark.IsChecked==true;original.QuietHours=quiet.IsChecked==true;original.WorkStart=(int)a.TotalMinutes;original.WorkEnd=(int)b.TotalMinutes;
            DialogResult=true;
        }
    }
}
