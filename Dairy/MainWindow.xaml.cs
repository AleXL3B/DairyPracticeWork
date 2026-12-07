using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Dairy
{
    public partial class MainWindow : Window
    {
        private List<TaskItem> _tasks = new List<TaskItem>();
        private readonly string _filePath;
        private DispatcherTimer _reminderTimer;
        private Forms.NotifyIcon _notifyIcon;
        private DateTime _currentCalendarMonth;

        public MainWindow()
        {
            InitializeComponent();

            _filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tasks.json");
            _currentCalendarMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            TaskDatePicker.SelectedDate = DateTime.Today;
            TimeTextBox.Text = DateTime.Now.AddHours(1).ToString("HH:mm");

            InitTrayIcon();
            LoadTasks();
            RefreshAll();
            StartReminderTimer();
        }

        private void InitTrayIcon()
        {
            _notifyIcon = new Forms.NotifyIcon
            {
                Icon = System.Drawing.SystemIcons.Information,
                Visible = true,
                Text = "Ежедневник"
            };
        }

        protected override void OnClosed(EventArgs e)
        {
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
            }
            base.OnClosed(e);
        }
        private void AddTaskButton_Click(object sender, RoutedEventArgs e)
        {
            string title = TitleTextBox.Text.Trim();
            if (string.IsNullOrEmpty(title))
            {
                MessageBox.Show("Введите название задачи!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (TaskDatePicker.SelectedDate == null || !TimeSpan.TryParse(TimeTextBox.Text.Trim(), out TimeSpan time))
            {
                MessageBox.Show("Проверьте дату и формат времени (ЧЧ:ММ)!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DateTime fullDueDate = TaskDatePicker.SelectedDate.Value.Date.Add(time);

            ComboBoxItem selectedPriority = (ComboBoxItem)PriorityComboBox.SelectedItem;
            string colorHex = selectedPriority.Tag.ToString();
            int priorityLevel = int.Parse(selectedPriority.Uid);
            var sp = selectedPriority.Content as StackPanel;
            string priorityName = (sp?.Children[1] as TextBlock)?.Text ?? "Средний";

            var newTask = new TaskItem
            {
                Title = title,
                Description = DescTextBox.Text.Trim(),
                DueDate = fullDueDate,
                PriorityColor = colorHex,
                PriorityLevel = priorityLevel,
                PriorityName = priorityName,
                IsCompleted = false,
                HasReminder = ReminderCheckBox.IsChecked == true,
                IsReminderShown = false
            };

            _tasks.Add(newTask);
            TitleTextBox.Clear();
            DescTextBox.Clear();

            SaveTasks();
            RefreshAll();
        }

        private void TaskStatus_Changed(object sender, RoutedEventArgs e)
        {
            SaveTasks();
            RefreshAll();
        }

        private void DeleteTaskButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is TaskItem taskToDelete)
            {
                var result = MessageBox.Show($"Удалить задачу «{taskToDelete.Title}»?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes)
                {
                    _tasks.Remove(taskToDelete);
                    SaveTasks();
                    RefreshAll();
                }
            }
        }

        private void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded)
            {
                RefreshBoard();
            }
        }

        private void RefreshAll()
        {
            RefreshBoard();
            RenderCalendar();
        }

        private void RefreshBoard()
        {
            if (TasksItemsControl == null) return;

            IEnumerable<TaskItem> query = _tasks;
            int sortIndex = SortComboBox?.SelectedIndex ?? 0;

            switch (sortIndex)
            {
                case 0: // По дате (ближайшие)
                    query = query.OrderBy(t => t.DueDate);
                    break;
                case 1: // По дате (дальние)
                    query = query.OrderByDescending(t => t.DueDate);
                    break;
                case 2: // По важности (сначала срочные)
                    query = query.OrderByDescending(t => t.PriorityLevel).ThenBy(t => t.DueDate);
                    break;
                case 3: // Сначала невыполненные
                    query = query.OrderBy(t => t.IsCompleted).ThenBy(t => t.DueDate);
                    break;
            }

            TasksItemsControl.ItemsSource = null;
            TasksItemsControl.ItemsSource = query.ToList();

            int completedCount = _tasks.Count(t => t.IsCompleted);
            TaskCountText.Text = $"Всего: {_tasks.Count} (Выполнено: {completedCount})";
        }
        private void StartReminderTimer()
        {
            _reminderTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _reminderTimer.Tick += ReminderTimer_Tick;
            _reminderTimer.Start();
        }

        private void ReminderTimer_Tick(object sender, EventArgs e)
        {
            DateTime now = DateTime.Now;
            bool needSave = false;

            var nextTask = _tasks.FirstOrDefault(t => t.HasReminder && !t.IsCompleted && !t.IsReminderShown);
            if (nextTask != null)
            {
                this.Title = string.Format("Сейчас: {0:dd.MM.yyyy HH:mm:ss} | Задача: {1:dd.MM.yyyy HH:mm:ss}", now, nextTask.DueDate);
            }
            else
            {
                this.Title = "Ежедневник — Планировщик задач";
            }

            foreach (var task in _tasks)
            {
                if (task.HasReminder && !task.IsCompleted && !task.IsReminderShown)
                {
                    if (task.DueDate <= now)
                    {
                        task.IsReminderShown = true;
                        needSave = true;

                        try
                        {
                            var toast = new NotificationWindow(task);
                            toast.Show();
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show("Ошибка окна уведомления: " + ex.Message);
                        }
                    }
                }
            }

            if (needSave)
            {
                SaveTasks();
            }
        }

        private void RenderCalendar()
        {
            if (CalendarDaysGrid == null) return;

            CalendarDaysGrid.Children.Clear();
            var ruCulture = new CultureInfo("ru-RU");
            string monthName = _currentCalendarMonth.ToString("MMMM yyyy", ruCulture);
            CalendarMonthText.Text = char.ToUpper(monthName[0]) + monthName.Substring(1);

            int daysInMonth = DateTime.DaysInMonth(_currentCalendarMonth.Year, _currentCalendarMonth.Month);
            int firstDayOfWeek = ((int)_currentCalendarMonth.DayOfWeek + 6) % 7;

            for (int i = 0; i < firstDayOfWeek; i++)
            {
                CalendarDaysGrid.Children.Add(new Border());
            }

            for (int day = 1; day <= daysInMonth; day++)
            {
                DateTime currentDate = new DateTime(_currentCalendarMonth.Year, _currentCalendarMonth.Month, day);
                var dayTasks = _tasks.Where(t => t.DueDate.Date == currentDate).OrderBy(t => t.DueDate).ToList();

                Button dayBtn = new Button
                {
                    Margin = new Thickness(3),
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold,
                    Cursor = System.Windows.Input.Cursors.Hand,
                    BorderThickness = new Thickness(1),
                    BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E5E7EB"))
                };

                if (dayTasks.Count == 1)
                {
                    dayBtn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(dayTasks[0].PriorityColor));
                    dayBtn.Foreground = Brushes.White;
                    dayBtn.Content = $"{day}\n• 1 задача";
                    dayBtn.ToolTip = dayTasks[0].Title;
                }
                else if (dayTasks.Count >= 2)
                {
                    dayBtn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#8B5CF6"));
                    dayBtn.Foreground = Brushes.White;
                    dayBtn.Content = $"{day}\n• {dayTasks.Count} задач(и)";
                    dayBtn.ToolTip = string.Join("\n", dayTasks.Select(t => "• " + t.Title));
                }
                else
                {
                    dayBtn.Background = currentDate == DateTime.Today
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EEF2FF"))
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F9FAFB"));
                    dayBtn.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#111827"));
                    dayBtn.Content = day.ToString();
                }

                dayBtn.Click += (s, args) =>
                {
                    if (dayTasks.Count > 0)
                    {
                        var editWin = new EditTaskWindow(dayTasks) { Owner = this };
                        if (editWin.ShowDialog() == true && editWin.IsChanged)
                        {
                            if (editWin.DeletedTask != null)
                            {
                                _tasks.Remove(editWin.DeletedTask);
                            }
                            SaveTasks();
                            RefreshAll();
                        }
                    }
                    else
                    {
                        TaskDatePicker.SelectedDate = currentDate;
                        TitleTextBox.Focus();
                    }
                };

                CalendarDaysGrid.Children.Add(dayBtn);
            }
        }

        private void PrevMonthButton_Click(object sender, RoutedEventArgs e)
        {
            _currentCalendarMonth = _currentCalendarMonth.AddMonths(-1);
            RenderCalendar();
        }

        private void NextMonthButton_Click(object sender, RoutedEventArgs e)
        {
            _currentCalendarMonth = _currentCalendarMonth.AddMonths(1);
            RenderCalendar();
        }

        private void SaveTasks()
        {
            try
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(List<TaskItem>));
                using (FileStream fs = new FileStream(_filePath, FileMode.Create))
                {
                    serializer.WriteObject(fs, _tasks);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadTasks()
        {
            try
            {
                if (File.Exists(_filePath))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(List<TaskItem>));
                    using (FileStream fs = new FileStream(_filePath, FileMode.Open))
                    {
                        if (serializer.ReadObject(fs) is List<TaskItem> loaded)
                        {
                            _tasks = loaded;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
