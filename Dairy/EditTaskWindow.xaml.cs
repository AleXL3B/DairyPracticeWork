using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace Dairy
{
    public partial class EditTaskWindow : Window
    {
        private List<TaskItem> _dayTasks;
        private TaskItem _currentTask;
        public TaskItem DeletedTask { get; private set; }
        public bool IsChanged { get; private set; }

        public EditTaskWindow(List<TaskItem> tasksForDay)
        {
            InitializeComponent();
            _dayTasks = tasksForDay;

            if (_dayTasks.Count > 1)
            {
                TaskSelectorPanel.Visibility = Visibility.Visible;
                DayTasksComboBox.ItemsSource = _dayTasks;
                DayTasksComboBox.SelectedIndex = 0;
            }
            else if (_dayTasks.Count == 1)
            {
                LoadTaskToFields(_dayTasks[0]);
            }
        }

        private void DayTasksComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DayTasksComboBox.SelectedItem is TaskItem selected)
            {
                LoadTaskToFields(selected);
            }
        }

        private void LoadTaskToFields(TaskItem task)
        {
            _currentTask = task;
            EditTitleBox.Text = task.Title;
            EditDescBox.Text = task.Description;
            EditDatePicker.SelectedDate = task.DueDate.Date;
            EditTimeBox.Text = task.DueDate.ToString("HH:mm");
            EditCompletedBox.IsChecked = task.IsCompleted;
            EditReminderBox.IsChecked = task.HasReminder;

            int index = task.PriorityLevel - 1;
            EditPriorityBox.SelectedIndex = (index >= 0 && index < 4) ? index : 1;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentTask == null) return;

            string title = EditTitleBox.Text.Trim();
            if (string.IsNullOrEmpty(title))
            {
                MessageBox.Show("Введите название задачи!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (EditDatePicker.SelectedDate == null || !TimeSpan.TryParse(EditTimeBox.Text.Trim(), out TimeSpan time))
            {
                MessageBox.Show("Проверьте правильность даты и времени (ЧЧ:ММ)!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DateTime newDueDate = EditDatePicker.SelectedDate.Value.Date.Add(time);

            // Если время перенесли на будущее — снова разрешаем показ уведомления
            if (newDueDate > DateTime.Now && newDueDate != _currentTask.DueDate)
            {
                _currentTask.IsReminderShown = false;
            }

            _currentTask.Title = title;
            _currentTask.Description = EditDescBox.Text.Trim();
            _currentTask.DueDate = newDueDate;
            _currentTask.IsCompleted = EditCompletedBox.IsChecked == true;
            _currentTask.HasReminder = EditReminderBox.IsChecked == true;

            if (EditPriorityBox.SelectedItem is ComboBoxItem item)
            {
                _currentTask.PriorityColor = item.Tag.ToString();
                _currentTask.PriorityLevel = int.Parse(item.Uid);
                var sp = item.Content as StackPanel;
                var tb = sp?.Children[1] as TextBlock;
                _currentTask.PriorityName = tb?.Text ?? "Средний";
            }

            IsChanged = true;
            DialogResult = true;
            Close();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentTask == null) return;

            var res = MessageBox.Show($"Удалить задачу «{_currentTask.Title}»?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (res == MessageBoxResult.Yes)
            {
                DeletedTask = _currentTask;
                IsChanged = true;
                DialogResult = true;
                Close();
            }
        }
    }
}
