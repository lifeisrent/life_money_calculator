using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace calculator
{
    public static class StorageHelper
    {
        private static string GetFilePath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string folder = Path.Combine(appData, "SpendingTracker");
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }
            return Path.Combine(folder, "spending_data.json");
        }

        public static void SaveTransactions(List<Transaction> transactions)
        {
            string filePath = GetFilePath();
            string tempPath = filePath + ".tmp";
            
            try
            {
                string json = JsonSerializer.Serialize(transactions, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(tempPath, json);
                
                // Atomic replace
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
                File.Move(tempPath, filePath);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save: {ex.Message}");
                // In a real app, might want to show user an error or retry
            }
        }

        public static List<Transaction> LoadTransactions()
        {
            string filePath = GetFilePath();
            if (!File.Exists(filePath))
            {
                return new List<Transaction>();
            }

            try
            {
                string json = File.ReadAllText(filePath);
                var data = JsonSerializer.Deserialize<List<Transaction>>(json);
                return data ?? new List<Transaction>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load: {ex.Message}");
                return new List<Transaction>();
            }
        }
    }
}
