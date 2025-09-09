using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;

namespace scriptsIDE
{
    public partial class MainWindow : Window
    {

        public class ScriptItem
        {
            public string Name { get; set; }
            public string Path { get; set; }
        }


        public static class ScriptStorage
        {
            private static string filePath = "scripts.json";

            public static List<ScriptItem> Load()
            {
                if (!File.Exists(filePath))
                    return new List<ScriptItem>();

                string json = File.ReadAllText(filePath);
                return JsonSerializer.Deserialize<List<ScriptItem>>(json) ?? new List<ScriptItem>();
            }

            public static void Save(List<ScriptItem> scripts)
            {
                string json = JsonSerializer.Serialize(scripts, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(filePath, json);
            }
        }

        private string currentFilePath;
        private List<ScriptItem> scripts;

        public MainWindow()
        {
            InitializeComponent();
            CodeEditor.Text = "Get-Date";
            scripts = ScriptStorage.Load();
            ScriptsList.ItemsSource = scripts;
        }

        // Открыть файл и добавить в меню
        private void OpenScript_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog
            {
                Filter = "PowerShell Scripts (*.ps1)|*.ps1|All Files (*.*)|*.*"
            };

            if (dlg.ShowDialog() == true)
            {
                currentFilePath = dlg.FileName;
                CodeEditor.Text = File.ReadAllText(currentFilePath, Encoding.UTF8);

                AddToMenu(currentFilePath);
                OutputBox.Text = $"Загружен и добавлен в меню: {Path.GetFileName(currentFilePath)}";
            }
        }

        // Сохранить (перезапись)
        private void SaveScript_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(currentFilePath))
            {
                SaveAsScript_Click(sender, e); // если файла нет, вызываем "сохранить как"
                return;
            }

            File.WriteAllText(currentFilePath, CodeEditor.Text, Encoding.UTF8);
            OutputBox.Text = $"Скрипт сохранён: {Path.GetFileName(currentFilePath)}";
        }

        // Сохранить как (новый файл + добавить в меню)
        private void SaveAsScript_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg = new SaveFileDialog
            {
                Filter = "PowerShell Scripts (*.ps1)|*.ps1|All Files (*.*)|*.*",
                FileName = "script.ps1"
            };

            if (dlg.ShowDialog() == true)
            {
                currentFilePath = dlg.FileName;
                File.WriteAllText(currentFilePath, CodeEditor.Text, Encoding.UTF8);

                AddToMenu(currentFilePath);
                OutputBox.Text = $"Скрипт сохранён как: {Path.GetFileName(currentFilePath)} и добавлен в меню";
            }
        }

        // Добавление в JSON и обновление списка
        private void AddToMenu(string filePath)
        {
            var item = new ScriptItem
            {
                Name = Path.GetFileNameWithoutExtension(filePath),
                Path = filePath
            };

            if (!scripts.Exists(s => s.Path.Equals(filePath, StringComparison.OrdinalIgnoreCase)))
            {
                scripts.Add(item);
                ScriptStorage.Save(scripts);

                ScriptsList.ItemsSource = null;
                ScriptsList.ItemsSource = scripts;
            }
        }

        // Двойной клик по меню — загрузка скрипта
        private void ScriptsList_DoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (ScriptsList.SelectedItem is ScriptItem item && File.Exists(item.Path))
            {
                currentFilePath = item.Path;
                CodeEditor.Text = File.ReadAllText(currentFilePath, Encoding.UTF8);
                OutputBox.Text = $"Загружен скрипт: {item.Name}";
            }
        }

        // Выполнить скрипт (через ProcessStartInfo)
        private void RunButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(CodeEditor.Text))
                {
                    OutputBox.Text = "Скрипт пуст";
                    return;
                }

                // создаём временный .ps1
                var tempScriptPath = Path.GetTempFileName() + ".ps1";
                File.WriteAllText(tempScriptPath, CodeEditor.Text, Encoding.UTF8);

                var startInfo = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"[Console]::OutputEncoding=[System.Text.Encoding]::UTF8; & '{tempScriptPath}'\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };

                var result = new StringBuilder();

                using (var process = Process.Start(startInfo))
                {
                    string output = process.StandardOutput.ReadToEnd();
                    string errors = process.StandardError.ReadToEnd();
                    process.WaitForExit();

                    if (!string.IsNullOrEmpty(output))
                    {
                        result.AppendLine("Output:");
                        result.AppendLine(output);
                    }
                    if (!string.IsNullOrEmpty(errors))
                    {
                        result.AppendLine("Errors:");
                        result.AppendLine(errors);
                    }
                }

                OutputBox.Text = result.ToString();

                File.Delete(tempScriptPath); // удаляем скрипт
            }
            catch (Exception ex)
            {
                OutputBox.Text = $"Ошибка при выполнении скрипта: {ex.Message}";
            }
        }
    }
}
