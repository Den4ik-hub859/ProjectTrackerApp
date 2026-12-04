using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using Npgsql;

namespace ProjectTrackerApp
{
    public partial class MainWindow : Window
    {
        private const string ConnectionString = "Host=localhost;Port=5432;Database=it_db;Username=postgres;Password=1111";
        private const string ColorMainBackground = "#FFFFFF";
        private const string ColorFewTasksAlert = "#FF8080";

        public MainWindow()
        {
            InitializeComponent();

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string iconPath = Path.Combine(baseDir, "Resources", "Техно-софт.ico");
            if (File.Exists(iconPath))
            {
                this.Icon = new BitmapImage(new Uri(iconPath));
            }

            string logoPath = Path.Combine(baseDir, "Resources", "Техно софт.jpeg");
            if (File.Exists(logoPath))
            {
                LogoImage.Source = new BitmapImage(new Uri(logoPath));
            }

            LoadProjects();
        }

        private string CalculateDaysToDeadline(List<DateTime> activeDueDates)
        {
            if (activeDueDates == null || activeDueDates.Count == 0)
            {
                return "—";
            }

            DateTime nearestDate = activeDueDates.Min();
            DateTime todayDate = DateTime.Today;
            int daysDifference = (nearestDate.Date - todayDate).Days;
            return daysDifference.ToString();
        }

        private string ResolveImagePath(string dbImagePath)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string resourcesDir = Path.Combine(baseDir, "Resources");
            string placeholderPath = Path.Combine(resourcesDir, "picture.jpeg");

            if (!string.IsNullOrWhiteSpace(dbImagePath))
            {
                string fileNameOnly = Path.GetFileName(dbImagePath);
                string inResourcesPath = Path.Combine(resourcesDir, fileNameOnly);

                if (File.Exists(inResourcesPath))
                {
                    return inResourcesPath;
                }

                if (File.Exists(dbImagePath))
                {
                    return dbImagePath;
                }
            }

            return placeholderPath;
        }

        private void LoadProjects()
        {
            try
            {
                var projectsList = new List<ProjectItem>();
                var tasksByProject = new Dictionary<int, List<(DateTime DueDate, string StatusName)>>();
                var completedStatuses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "завершена",
                    "выполнена",
                    "закрыта",
                    "completed",
                    "done"
                };

                using (var connection = new NpgsqlConnection(ConnectionString))
                {
                    connection.Open();

                    string tasksSql = @"
                        SELECT t.project_id, t.due_date, ts.name
                        FROM public.tasks t
                        JOIN public.task_statuses ts ON t.status_id = ts.id;";

                    using (var taskCmd = new NpgsqlCommand(tasksSql, connection))
                    using (var taskReader = taskCmd.ExecuteReader())
                    {
                        while (taskReader.Read())
                        {
                            int projectId = taskReader.GetInt32(0);
                            DateTime dueDate = taskReader.GetDateTime(1);
                            string statusName = taskReader.GetString(2).Trim();

                            if (!tasksByProject.ContainsKey(projectId))
                            {
                                tasksByProject[projectId] = new List<(DateTime, string)>();
                            }

                            tasksByProject[projectId].Add((dueDate, statusName));
                        }
                    }

                    string projectsSql = @"
                        SELECT
                            p.id,
                            p.name,
                            COALESCE(p.description, ''),
                            ps.name,
                            p.start_date,
                            CONCAT(u.last_name, ' ', u.first_name, ' ', COALESCE(u.middle_name, '')),
                            COALESCE(p.image_path, '')
                        FROM public.projects p
                        JOIN public.project_statuses ps ON p.status_id = ps.id
                        JOIN public.users u ON p.manager_id = u.id
                        ORDER BY p.id;";

                    using (var projCmd = new NpgsqlCommand(projectsSql, connection))
                    using (var projReader = projCmd.ExecuteReader())
                    {
                        while (projReader.Read())
                        {
                            int id = projReader.GetInt32(0);
                            string name = projReader.GetString(1);
                            string description = projReader.GetString(2);
                            string status = projReader.GetString(3);
                            DateTime startDate = projReader.GetDateTime(4);
                            string managerFio = projReader.GetString(5).Trim();
                            string rawImagePath = projReader.GetString(6);

                            List<(DateTime DueDate, string StatusName)> projectTasks = tasksByProject.ContainsKey(id)
                                ? tasksByProject[id]
                                : new List<(DateTime, string)>();

                            int totalTasksCount = projectTasks.Count;

                            List<DateTime> activeDates = projectTasks
                                .Where(t => !completedStatuses.Contains(t.StatusName))
                                .Select(t => t.DueDate)
                                .ToList();

                            string daysText = CalculateDaysToDeadline(activeDates);
                            string countLabel = totalTasksCount > 5 ? "много" : "мало";
                            string bgHex = totalTasksCount <= 3 ? ColorFewTasksAlert : ColorMainBackground;

                            var item = new ProjectItem
                            {
                                Id = id,
                                Name = name,
                                Description = description,
                                StatusName = status,
                                StartDateFormatted = startDate.ToString("dd.MM.yyyy"),
                                ManagerFio = managerFio,
                                ImageFullPath = ResolveImagePath(rawImagePath),
                                DaysToDeadlineText = daysText,
                                TasksCountLabel = countLabel,
                                CardBackgroundHex = bgHex
                            };

                            projectsList.Add(item);
                        }
                    }
                }

                ProjectsItemsControl.ItemsSource = projectsList;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка при загрузке данных: {ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
