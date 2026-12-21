using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Media.Effects;
using System.Globalization;
using System.Windows.Data;

namespace ShtilCalendar
{
    public static class UI
    {
        public static SolidColorBrush Brush(string hex)
        { return (SolidColorBrush)new BrushConverter().ConvertFromString(hex); }
        public static bool Dark;
        public static Brush Bg { get { return Brush(Dark ? "#161E29" : "#F2F5F9"); } }
        public static Brush Surface { get { return Brush(Dark ? "#202B39" : "#FFFFFF"); } }
        public static Brush Stroke { get { return Brush(Dark ? "#344254" : "#DCE4EC"); } }
        public static Brush Ink { get { return Brush(Dark ? "#E9F0F6" : "#1C2C3D"); } }
        public static Brush Muted { get { return Brush(Dark ? "#A6B6C7" : "#607589"); } }
        public static Brush Accent { get { return Brush("#167D83"); } }
        public static Brush Error { get { return Brush(Dark ? "#FF9D96" : "#B8403A"); } }
        public static Brush Good { get { return Brush(Dark ? "#9AE0A5" : "#26774C"); } }
        public static Brush Soft { get { return Brush(Dark ? "#273746" : "#E8F3F4"); } }

        public static TextBlock Text(string text, double size = 14, Brush color = null, bool bold = false)
        {
            return new TextBlock { Text = text ?? "", FontSize = size, Foreground = color ?? Ink,
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        }

        private static ControlTemplate ButtonTemplate()
        {
            return (ControlTemplate)XamlReader.Parse(
                "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
                "<Border x:Name='surface' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='8' Padding='{TemplateBinding Padding}'>" +
                "<ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center' RecognizesAccessKey='True'/></Border>" +
                "<ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='surface' Property='Opacity' Value='0.82'/></Trigger>" +
                "<Trigger Property='IsPressed' Value='True'><Setter TargetName='surface' Property='Opacity' Value='0.65'/></Trigger>" +
                "<Trigger Property='IsEnabled' Value='False'><Setter TargetName='surface' Property='Opacity' Value='0.45'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
        }
        public static Button Button(string name, Action click, bool primary = false, bool small = false)
        {
            Button b = new Button { Content = name, Padding = small ? new Thickness(9,6,9,6) : new Thickness(14,9,14,9),
                Background = primary ? Accent : Surface, Foreground = primary ? Brushes.White : Ink, FontSize = small ? 12 : 14,
                BorderBrush = primary ? Accent : Stroke, BorderThickness = new Thickness(1), FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand, Template = ButtonTemplate(), HorizontalContentAlignment = HorizontalAlignment.Center };
            b.Click += delegate { click(); }; return b;
        }
        public static Border Panel(UIElement child, double padding = 12)
        {
            return new Border { Background = Surface, BorderBrush = Stroke, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(padding), Child = child };
        }
        public static Border Pill(string value, Brush color)
        {
            return new Border { Background = Soft, CornerRadius = new CornerRadius(7), Padding = new Thickness(7,3,7,3),
                Child = Text(value, 11, color, true), VerticalAlignment = VerticalAlignment.Center };
        }
        public static StackPanel Stack(params UIElement[] children)
        {
            StackPanel s = new StackPanel();
            foreach(UIElement c in children) s.Children.Add(c);
            return s;
        }
        public static StackPanel Row(params UIElement[] children)
        {
            StackPanel p = Stack(children); p.Orientation = Orientation.Horizontal; return p;
        }
        public static FrameworkElement Space(double height = 8)
        { return new Border { Height = height }; }
        public static FrameworkElement HSpace(double width = 8)
        { return new Border { Width = width }; }
        public static void Gap(FrameworkElement e, double left = 0, double top = 0, double right = 0, double bottom = 0)
        { e.Margin = new Thickness(left,top,right,bottom); }
        public static TextBox Input(string value = "", bool multiline = false)
        {
            return new TextBox { Text = value ?? "", FontSize = 14, Padding = new Thickness(9,7,9,7),
                Background = Surface, Foreground = Ink, BorderBrush = Stroke, BorderThickness = new Thickness(1),
                AcceptsReturn = multiline, TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap,
                MinHeight = multiline ? 74 : 34, VerticalScrollBarVisibility = multiline ? ScrollBarVisibility.Auto : ScrollBarVisibility.Hidden };
        }
        public static ComboBox Combo(string[] values, int selected)
        {
            ComboBox c = new ComboBox { FontSize = 14, MinHeight = 34, Padding = new Thickness(5), ItemsSource = values, SelectedIndex = selected };
            return c;
        }
        public static CheckBox Check(string label, bool yes)
        { return new CheckBox { Content = label, IsChecked = yes, Foreground = Ink, FontSize = 14, VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(0,6,0,6) }; }
        public static void FormField(Panel p, string label, FrameworkElement control)
        {
            TextBlock t = Text(label, 12, Muted, true); Gap(t,0,10,0,5); p.Children.Add(t); p.Children.Add(control);
        }
        public static ScrollViewer Scroll(UIElement content)
        { return new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, CanContentScroll = false }; }
        public static void WindowBase(Window w)
        {
            w.FontFamily = new FontFamily("Segoe UI"); w.FontSize = 14; w.Background = Bg; w.Foreground = Ink;
            w.UseLayoutRounding = true; w.SnapsToDevicePixels = true;
            w.Language = System.Windows.Markup.XmlLanguage.GetLanguage("ru-RU");
        }
        public static string DateLabel(DateTime dt)
        { return dt.ToString("d MMMM, dddd", CultureInfo.GetCultureInfo("ru-RU")); }
        public static string DueLabel(TaskItem task)
        { return task.Due.ToString("dd.MM.yyyy  HH:mm"); }

        public static Border TaskCard(TaskItem t, Action done, Action edit, bool compact, Action snooze = null)
        {
            DateTime now = DateTime.Now;
            StackPanel col = new StackPanel();
            Grid title = new Grid();
            title.ColumnDefinitions.Add(new ColumnDefinition());
            title.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBlock name = Text(t.Title, compact ? 14 : 16, t.Done ? Muted : Ink, true);
            name.Margin = new Thickness(0,0,8,0);
            if (t.Done) name.TextDecorations = TextDecorations.Strikethrough;
            title.Children.Add(name);
            Border priority = Pill(t.Done ? "Готово" : t.Priority == 2 ? "Важно" : t.IsOverdue(now) ? "Просрочено" : "В плане",
                t.Done ? Good : t.Priority == 2 || t.IsOverdue(now) ? Error : Muted);
            Grid.SetColumn(priority,1); title.Children.Add(priority);
            col.Children.Add(title);
            string detail = (String.IsNullOrWhiteSpace(t.Organization) ? "" : t.Organization + "  ·  ") + DueLabel(t);
            col.Children.Add(Space(4)); col.Children.Add(Text(detail,12,t.IsOverdue(now) ? Error : Muted));
            if (!String.IsNullOrWhiteSpace(t.Notes)) { col.Children.Add(Space(5)); TextBlock notes=Text(t.Notes,12,Muted); if(compact){notes.MaxHeight=34; notes.TextTrimming=TextTrimming.CharacterEllipsis;} col.Children.Add(notes); }
            if (t.CompletedAt.HasValue) col.Children.Add(Text("Выполнено: " + t.CompletedAt.Value.ToString("dd.MM.yyyy HH:mm"),12,Good));
            col.Children.Add(Space(9));
            WrapPanel buttons = new WrapPanel();
            if (done != null) { Button b = Button(t.Done ? "Вернуть в работу" : "✓ Выполнено",done,!t.Done,true); b.Margin = new Thickness(0,0,6,4); buttons.Children.Add(b); }
            if (edit != null) { Button b = Button("Изменить",edit,false,true); b.Margin = new Thickness(0,0,6,4); buttons.Children.Add(b); }
            if (snooze != null && !t.Done) { Button b = Button("Через 15 мин",snooze,false,true); b.Margin = new Thickness(0,0,6,4); buttons.Children.Add(b); }
            col.Children.Add(buttons);
            Border result = Panel(col,11); result.Margin = new Thickness(0,0,0,8);
            return result;
        }
    }
}
