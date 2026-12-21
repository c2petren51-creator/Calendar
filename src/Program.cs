using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace ShtilCalendar
{
    internal static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");
            Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo("ru-RU");
            bool created;
            using(Mutex mutex=new Mutex(true,"Local\\ShtilCalendar-9a337e15",out created))
            {
                if(!created)
                {
                    if(!args.Contains("--startup")) MessageBox.Show("Рабочий календарь уже запущен. Откройте его через значок рядом с часами.","Рабочий календарь",MessageBoxButton.OK,MessageBoxImage.Information);
                    return;
                }
                try
                {
                    Application wpf=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
                    Controller controller=new Controller(wpf);
                    controller.Start();
                    wpf.Run();
                    controller.Dispose();
                }
                catch(Exception ex)
                {
                    MessageBox.Show("Не удалось запустить календарь.\n"+ex.Message,"Рабочий календарь",MessageBoxButton.OK,MessageBoxImage.Error);
                }
                finally{mutex.ReleaseMutex();}
            }
        }
    }

    public sealed class Controller : IDisposable
    {
        readonly Application app;
        readonly Store store=new Store();
        readonly DispatcherTimer timer;
        Forms.NotifyIcon tray;
        Drawing.Icon trayIcon;
        WidgetWindow widget;
        ManagerWindow manager;
        ReminderWindow reminder;
        readonly HashSet<string> shown=new HashSet<string>();
        DateTime minute;
        bool dirty, disposed;
        bool positionDirty;
        DateTime positionChanged;
        public TaskBook Book {get;private set;}
        public bool Exiting {get;private set;}
        public string SaveError {get;private set;}
        internal Controller(Application application)
        {
            app=application;
            Book=store.Load();
            UI.Dark=Book.Settings.Dark;
            timer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(5)};
            timer.Tick+=delegate{Tick();};
        }
        public void Start()
        {
            if(Book.Settings.FirstRun)
            {
                Book.Settings.FirstRun=false;
                ApplyAutoStart(Book.Settings.AutoStart);
            }
            if(Book.Generate(DateTime.Today.AddDays(60)))dirty=true;
            Save();
            widget=new WidgetWindow(this);app.MainWindow=widget;
            widget.Show();
            CreateTray();
            if(store.RecoveryNotice!=null)MessageBox.Show(widget,store.RecoveryNotice,"Восстановление",MessageBoxButton.OK,MessageBoxImage.Warning);
            timer.Start();Tick();
        }
        void CreateTray()
        {
            try { trayIcon=Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath); }
            catch { trayIcon=(Drawing.Icon)Drawing.SystemIcons.Application.Clone(); }
            if(trayIcon==null)trayIcon=(Drawing.Icon)Drawing.SystemIcons.Application.Clone();
            tray=new Forms.NotifyIcon { Icon=trayIcon,Text="Рабочий календарь",Visible=true };
            Forms.ContextMenuStrip menu=new Forms.ContextMenuStrip();
            menu.Items.Add("Показать виджет",null,delegate{ShowWidget();});
            menu.Items.Add("Открыть календарь",null,delegate{OpenManager();});
            menu.Items.Add("Новая задача",null,delegate{CreateTask(DateTime.Today);});
            menu.Items.Add("Настройки",null,delegate{OpenSettings();});
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("Выйти из приложения",null,delegate{Exit();});
            tray.ContextMenuStrip=menu;
            tray.DoubleClick+=delegate{ShowWidget();};
        }
        public void ShowWidget()
        {
            if(!widget.IsVisible)widget.Show();
            widget.Activate();widget.Refresh();
        }
        public bool Save()
        {
            dirty=true;
            try { store.Save(Book);SaveError=null;dirty=false;return true; }
            catch(Exception ex) { SaveError=ex.Message;return false; }
        }
        void SaveAction()
        {
            if(!Save()) MessageBox.Show("Изменения пока находятся в памяти. Не удалось записать файл задач.\n"+SaveError+"\nПрограмма продолжит попытки сохранения.","Ошибка сохранения",MessageBoxButton.OK,MessageBoxImage.Warning);
        }
        public void PositionChanged()
        {
            if(widget==null)return;
            Book.Settings.X=widget.Left;Book.Settings.Y=widget.Top;positionDirty=true;positionChanged=DateTime.Now;
        }
        public void OpenManager()
        {
            if(manager==null){manager=new ManagerWindow(this);manager.Show();}
            else{if(manager.WindowState==WindowState.Minimized)manager.WindowState=WindowState.Normal;manager.Activate();}
        }
        internal void ManagerClosed(ManagerWindow m){if(manager==m)manager=null;}
        Window Owner()
        {
            if(manager!=null&&manager.IsVisible)return manager;
            if(widget!=null&&widget.IsVisible)return widget;
            return null;
        }
        void SetupDialog(Window dialog)
        {
            Window owner=Owner();if(owner!=null)dialog.Owner=owner;else dialog.WindowStartupLocation=WindowStartupLocation.CenterScreen;
        }
        public void CreateTask(DateTime date)
        {
            TaskDialog d=new TaskDialog(null,date,"none",false);SetupDialog(d);
            if(d.ShowDialog()!=true)return;
            Book.Add(d.Result,d.Pattern);SaveAction();Refresh();Tick();
        }
        public void Edit(TaskItem t)
        {
            if(t.Done)return;
            string pattern=Book.PatternOf(t);bool singleOnly=false;
            if(pattern!="none")
            {
                MessageBoxResult r=MessageBox.Show("Изменить выбранную задачу и все следующие повторения?\n\nДа — выбранная и будущие задачи серии.\nНет — только выбранная задача.","Изменение серии",MessageBoxButton.YesNoCancel,MessageBoxImage.Question);
                if(r==MessageBoxResult.Cancel)return;singleOnly=r==MessageBoxResult.No;
            }
            TaskDialog d=new TaskDialog(t,t.Due,pattern,singleOnly);SetupDialog(d);
            if(d.ShowDialog()!=true)return;
            if(!singleOnly && pattern!="none") { Book.StopSeriesFrom(t);Book.Add(d.Result,d.Pattern); }
            else
            {
                Book.Tasks.Remove(t);
                if(singleOnly){d.Result.SeriesId="";Book.Tasks.Add(d.Result);}
                else Book.Add(d.Result,d.Pattern);
            }
            shown.Remove(t.Id);SaveAction();Refresh();Tick();
        }
        public void Complete(TaskItem t)
        {
            if(t.Done)
            {
                if(MessageBox.Show("Вернуть задачу в работу и возобновить напоминания?","Восстановить задачу",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
                t.CompletedAt=null;t.NextReminder=null;
            }
            else{t.CompletedAt=DateTime.Now;t.NextReminder=null;}
            shown.Remove(t.Id);SaveAction();Refresh();Tick();
        }
        public void Snooze(TaskItem t)
        {
            if(t.Done)return;
            t.NextReminder=DateTime.Now.AddMinutes(15);
            shown.Remove(t.Id);SaveAction();Refresh();
        }
        public void Remove(TaskItem t)
        {
            string pattern=Book.PatternOf(t);
            if(!t.Done&&pattern!="none")
            {
                MessageBoxResult r=MessageBox.Show("Удалить задачу и все следующие невыполненные повторения?\n\nДа — удалить и прекратить серию.\nНет — удалить только эту задачу.","Удалить задачу",MessageBoxButton.YesNoCancel,MessageBoxImage.Warning);
                if(r==MessageBoxResult.Cancel)return;
                if(r==MessageBoxResult.Yes)Book.StopSeriesFrom(t);else Book.Tasks.Remove(t);
            }
            else
            {
                if(MessageBox.Show("Удалить задачу без возможности восстановления?","Удалить задачу",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
                Book.Tasks.Remove(t);
            }
            shown.Remove(t.Id);SaveAction();Refresh();
        }
        public void OpenSettings()
        {
            SettingsDialog d=new SettingsDialog(this);SetupDialog(d);
            if(d.ShowDialog()!=true)return;
            bool changedTheme=UI.Dark!=Book.Settings.Dark;
            UI.Dark=Book.Settings.Dark;
            ApplyAutoStart(Book.Settings.AutoStart);
            SaveAction();
            widget.Topmost=Book.Settings.Topmost;
            if(changedTheme)
            {
                widget.Build();
                if(manager!=null){manager.Background=UI.Bg;manager.Foreground=UI.Ink;manager.Rebuild();}
                if(reminder!=null){reminder.Hide();reminder=null;}
                shown.Clear(); // subsequent due notification will use new theme
            }
            Refresh();Tick();
        }
        const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunName="ShtilCalendar";
        public bool IsAutoStart()
        {
            try{using(RegistryKey r=Registry.CurrentUser.OpenSubKey(RunKey)){return r!=null&&r.GetValue(RunName)!=null;}}
            catch{return Book.Settings.AutoStart;}
        }
        void ApplyAutoStart(bool enable)
        {
            try
            {
                using(RegistryKey r=Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if(enable)r.SetValue(RunName,"\""+Forms.Application.ExecutablePath+"\" --startup");
                    else r.DeleteValue(RunName,false);
                }
            }
            catch(Exception ex){MessageBox.Show("Не удалось изменить автозапуск.\n"+ex.Message,"Настройки",MessageBoxButton.OK,MessageBoxImage.Warning);}
        }
        public void OpenData()
        {
            try{Directory.CreateDirectory(store.Folder);Process.Start("explorer.exe","\""+store.Folder+"\"");}
            catch(Exception ex){MessageBox.Show(ex.Message,"Папка данных");}
        }
        public void Export()
        {
            SaveFileDialog d=new SaveFileDialog{FileName="Calendar-backup-"+DateTime.Now.ToString("yyyy-MM-dd")+".json",Filter="Резервная копия (*.json)|*.json",OverwritePrompt=true,AddExtension=true};
            Window owner=Owner();
            if((owner==null?d.ShowDialog():d.ShowDialog(owner))!=true)return;
            try
            {
                if(String.Equals(Path.GetFullPath(d.FileName),Path.GetFullPath(store.PathName),StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Выберите отдельное имя для резервной копии.");
                store.Export(Book,d.FileName);MessageBox.Show("Резервная копия сохранена.","Экспорт");
            }
            catch(Exception e){MessageBox.Show(e.Message,"Ошибка экспорта");}
        }
        bool IsWorkTime(DateTime now)
        {
            if(!Book.Settings.QuietHours)return true;
            int at=now.Hour*60+now.Minute,a=Book.Settings.WorkStart,b=Book.Settings.WorkEnd;
            return a<b ? at>=a&&at<b : at>=a||at<b;
        }
        void Tick()
        {
            if(Exiting)return;
            DateTime now=DateTime.Now;
            bool changes=Book.Generate(now.Date.AddDays(60));
            bool save=changes||dirty;
            if(positionDirty&&(now-positionChanged).TotalSeconds>=3){positionDirty=false;save=true;}
            List<TaskItem> due=IsWorkTime(now)?Book.Tasks.Where(t=>t.IsReminderDue(now)).ToList():new List<TaskItem>();
            if(due.Count>0)
            {
                foreach(TaskItem t in due){t.NextReminder=now.AddMinutes(t.RepeatMinutes);shown.Add(t.Id);}
                save=true;
            }
            if(save)Save();
            if(due.Count>0)
            {
                if(reminder==null)reminder=new ReminderWindow(this);
                UpdateReminders();
                if(!reminder.IsVisible)reminder.Show();
                if(Book.Settings.Sound)System.Media.SystemSounds.Exclamation.Play();
            }
            DateTime thisMinute=new DateTime(now.Year,now.Month,now.Day,now.Hour,now.Minute,0);
            if(changes||due.Count>0||thisMinute!=minute||save){minute=thisMinute;Refresh();}
        }
        void UpdateReminders()
        {
            if(reminder==null)return;
            var list=Book.Tasks.Where(t=>shown.Contains(t.Id)&&!t.Done).ToList();
            shown.IntersectWith(list.Select(t=>t.Id));
            reminder.SetTasks(list);
        }
        public void DismissReminders(){shown.Clear();if(reminder!=null)reminder.Hide();}
        void Refresh()
        {
            if(widget!=null)widget.Refresh();
            if(manager!=null)manager.Refresh();
            UpdateReminders();
        }
        void Exit()
        {
            if(MessageBox.Show("После выхода напоминания будут приостановлены до следующего запуска.\nПродолжить?","Выход",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
            if(!Save()&&MessageBox.Show("Данные не сохранены. Всё равно выйти?","Ошибка записи",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
            Exiting=true;timer.Stop();if(tray!=null)tray.Visible=false;app.Shutdown();
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;timer.Stop();
            if(tray!=null){tray.Visible=false;if(tray.ContextMenuStrip!=null)tray.ContextMenuStrip.Dispose();tray.Dispose();}
            if(trayIcon!=null)trayIcon.Dispose();
        }
    }
}
