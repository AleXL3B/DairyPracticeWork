using System;
using System.Media;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace Dairy
{
    public partial class NotificationWindow : Window
    {
        private DispatcherTimer _autoCloseTimer;

        public NotificationWindow(TaskItem task)
        {
            InitializeComponent();

            TitleText.Text = task.Title;
            DescText.Text = string.IsNullOrWhiteSpace(task.Description)
                ? $"Срок выполнения: {task.FormattedDate}"
                : task.Description;

            if (!string.IsNullOrEmpty(task.PriorityColor))
            {
                PriorityStripe.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(task.PriorityColor));
            }

            // Позиционируем в правый нижний угол рабочего стола
            var workArea = SystemParameters.WorkArea;
            Left = workArea.Right - Width;
            Top = workArea.Bottom - Height;

            // Проигрываем системный звук уведомления Windows
            SystemSounds.Asterisk.Play();

            // Автозакрытие через 8 секунд
            _autoCloseTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
            _autoCloseTimer.Tick += (s, e) =>
            {
                _autoCloseTimer.Stop();
                Close();
            };
            _autoCloseTimer.Start();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            _autoCloseTimer?.Stop();
            Close();
        }
    }
}
