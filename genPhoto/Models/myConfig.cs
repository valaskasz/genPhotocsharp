using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace genPhoto.Models
{


    public class Config
    {
        public string hostname { get; set; } = string.Empty;  //The hostname of Symfony server
        public bool modelserver { get; set; }  //True if image generation enabled
        public bool fileserver { get; set; }  //True if file server enabled
        public string securitytoken { get; set; }
        public string outputdirectory { get; set; }     //Location of output files of ComfyUI or anything else what will use

        public string storagedirectory { get; set; }   //Location of file server data

        public int maxworktime { get; set; }
        public string templatedir { get; set; }

        public string comfyUI { get; set; }  //host name of comfyUI like 127.0.0.1:8188/prompt 
    }
    public class myConfig { 
        // Függvény a konfiguráció beolvasására
        public static async Task<Config?> LoadConfig(string path)
        {
            if (!File.Exists(path))
            {
                Console.WriteLine($"Hiba: Nem található a konfigurációs file: {path}");
                return null;
            }

            try
            {
                Console.WriteLine($"Config file dir: {Directory.GetCurrentDirectory()}");
                var configText = await File.ReadAllTextAsync(path);
                return JsonSerializer.Deserialize<Config>(configText);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Konfiguráció beolvasási hiba: {ex.Message}");
                return null;
            }
        }

        //Függvény a konfiguráció kiírására
        public static async Task<Config?> SaveConfig(string path, Config config)
        {
            try
            {
                String configString = JsonSerializer.Serialize(config);
                await File.WriteAllTextAsync(path, configString);
                return JsonSerializer.Deserialize<Config>(configString);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Konfiguráció kiírási hiba: {ex.Message}");
                return null;
            }
        }
    }
}
