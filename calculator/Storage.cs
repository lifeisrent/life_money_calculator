using System;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;

namespace Calculator
{
    public static class Storage
    {
        private static string GetFolder()
        {
            string localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string path = Path.Combine(localData, "CashflowRevolvingTool");
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
            return path;
        }

        private static string GetFilePath()
        {
            return Path.Combine(GetFolder(), "data.json");
        }

        public static void Save(AppData data)
        {
            try
            {
                string filePath = GetFilePath();
                string tempPath = filePath + ".tmp";

                string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
                
                File.WriteAllText(tempPath, json);

                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
                File.Move(tempPath, filePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save data: {ex.Message}", "Storage Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public static AppData Load()
        {
            try
            {
                string filePath = GetFilePath();
                if (!File.Exists(filePath))
                {
                    return new AppData();
                }

                string json = File.ReadAllText(filePath);
                return JsonSerializer.Deserialize<AppData>(json) ?? new AppData();
            }
            catch (Exception ex)
            {
                // Backup corrupt file just in case
                try 
                {
                    string filePath = GetFilePath();
                    if(File.Exists(filePath)) 
                        File.Copy(filePath, filePath + ".bak", true); 
                } catch { }

                MessageBox.Show($"Failed to load data (starting new): {ex.Message}", "Storage Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return new AppData();
            }
        }
    }
}
