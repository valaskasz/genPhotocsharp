using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using genPhoto.Models;

namespace genPhoto.Services
{
    public class FileService
    {
        private static readonly HttpClient client = new HttpClient();

        //File kezeléssel kapcsolatos föggvények - file server futtatás
        public static async Task RunFileRequestHandlerAsync(Config config)
        {
            while (true)
            {
                Console.WriteLine("[FileReq] Új file feladat kérése...");
                var request = await GetNextFileRequestAsync(config);

                if (request == null)
                {
                    await Task.Delay(5000);
                    continue;
                }

                Console.WriteLine($"[FileReq] Feladat: {request.Id}, user={request.User}, file={request.File.Filename}, tostore={request.Tostore}");

                if (request.Tostore)
                {
                    // letöltés logika
                    await HandleFileStoreRequestAsync(config, request);
                }
                else
                {
                    // feltöltés logika (majd később)
                    await HandleFileUploadRequestAsync(config, request);
                }
            }
        }

        //Ez jelen pillanatban felesleges, mert a Filerequestresponse már alapból tartalmazza a file adatait
        private static async Task<FileData?> GetFiledata(Config config, int fileid)
        {
            var response = await client.GetAsync($"{config.hostname}/getfileinfo/{fileid}");
            var responseContent= await response.Content.ReadAsStringAsync();
            var wrapper=JsonSerializer.Deserialize<FileInfoResponse>(responseContent);
            if (wrapper!=null && wrapper.Status=="ok")
            {
                return wrapper.File;
            }
            else
            {
                Console.WriteLine($"Nem sikerült lekérni a file adatait: {fileid}");
            }
            return null;

        }

        private static async Task HandleFileUploadRequestAsync(Config config, FileRequestResponse request)
        {
            Console.WriteLine($"[FileReq] Feltöltés indult: {request.Id}, file={request.File.Filename}");

            // Lokális path, ahonnan feltöltöd a fájlt
            string localFilePath = Path.Combine(config.storagedirectory, request.File.Directory, request.File.Filename);

            if (!File.Exists(localFilePath))
            {
                Console.WriteLine($"[FileReq] Hiba: fájl nem található: {localFilePath}");
                return;
            }

            using var client = new HttpClient();

            using var form = new MultipartFormDataContent();
            using var fileStream = File.OpenRead(localFilePath);
            using var streamContent = new StreamContent(fileStream);

            // fájl hozzáadása
            form.Add(streamContent, "file", request.File.Filename);

            // filerequest id hozzáadása
            form.Add(new StringContent(request.Id.ToString()), "filerequestid");

            try
            {
                var response = await client.PostAsync($"{config.hostname}fileuploadbyfileserver", form);
                var responseContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"[FileReq] Feltöltés sikeres: {responseContent}");
                }
                else
                {
                    Console.WriteLine($"[FileReq] Feltöltés sikertelen ({response.StatusCode}): {responseContent}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FileReq] Hiba a feltöltés közben: {ex.Message}");
            }
        }


        //Következő file feladat lekérése
        private static async Task<FileRequestResponse?> GetNextFileRequestAsync(Config config)
        {
            using var client = new HttpClient { BaseAddress = new Uri(config.hostname) };

            try
            {
                var response = await client.GetAsync("getfilerequest");
                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"[FileReq] Nincs új fájl feladat ({response.StatusCode})");
                    return null;
                }

                var json = await response.Content.ReadAsStringAsync();
                var result = System.Text.Json.JsonSerializer.Deserialize<FileRequestResponse>(
                    json,
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );

                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FileReq] API hiba: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Letölt egy filet a szerverről és elmenti a config.storagedirectory megfelelő dátumos könyvtárába.
        /// Majd visszaigazolja a szerver felé a sikeres mentést.
        /// </summary>
        public static async Task HandleFileStoreRequestAsync(Config config, FileRequestResponse request)
        {
            try
            {
                // 1) Forrás URL
                var sourceUrl = $"{config.hostname}uploads/{request.File.Filename}";
                Console.WriteLine($"[FileServer] Letöltés: {sourceUrl}");

                var fileBytes = await client.GetByteArrayAsync(sourceUrl);

                // 2) Cél elérési útvonal
                var targetDir = Path.Combine(config.storagedirectory, request.File.Directory);
                Directory.CreateDirectory(targetDir); // ha nem létezik, létrehozza

                var targetPath = Path.Combine(targetDir, request.File.Filename);
                await File.WriteAllBytesAsync(targetPath, fileBytes);

                Console.WriteLine($"[FileServer] File sikeresen mentve: {targetPath}");

                // 3) Jelzés a szervernek, hogy kész
                var confirmUrl = $"{config.hostname}markfilerequestfinished/{request.Id}";
                var confirmResponse = await client.PostAsync(confirmUrl, null);

                if (confirmResponse.IsSuccessStatusCode)
                {
                    Console.WriteLine($"[FileServer] Feladat {request.Id} visszaigazolva.");
                }
                else
                {
                    Console.WriteLine($"[FileServer] Visszaigazolás sikertelen (HTTP {confirmResponse.StatusCode})");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FileServer] Hiba a file kezelés közben: {ex.Message}");
            }
        }

        //return a FileData
        public static async Task <FileData?> GetFileData(Config config, int fileid)
        {
            var requesturl = $"{config.hostname}getfileinfo/{fileid}";
            var response=await client.GetAsync(requesturl);
            if (response.IsSuccessStatusCode)
            {
                var json=await response.Content.ReadAsStringAsync();
                try
                {
                    var filedata=System.Text.Json.JsonSerializer.Deserialize<FileData>(json);
                    Console.WriteLine($"File info requested {fileid}");
                    return filedata;
                } catch (Exception ex)
                {
                    Console.WriteLine($"JSON error: {ex.Message}");
                    return null;
                }
            } 
            else {
                Console.WriteLine($"Getting File info not sucessfull{response.Content}");
                return null;    
            }
        }

        //Kitörli az outputdirecory-t
        public static void ClearOutputDirectory(Config config)
        {
            var outputDir = config.outputdirectory ?? "comfyoutput";

            if (!Directory.Exists(outputDir))
            {
                Console.WriteLine($"[DemoComfyUI] Kimeneti könyvtár nem létezik, létrehozás: {outputDir}");
                Directory.CreateDirectory(outputDir);
                return;
            }

            try
            {
                Console.WriteLine($"[DemoComfyUI] Kimeneti könyvtár ürítése: {outputDir}");

                var files = Directory.GetFiles(outputDir);
                foreach (var file in files)
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[DemoComfyUI] Nem sikerült törölni: {file} ({ex.Message})");
                    }
                }

                Console.WriteLine($"[DemoComfyUI] Kimeneti könyvtár ürítve ({files.Length} fájl törölve).");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DemoComfyUI] Hiba a könyvtár ürítésekor: {ex.Message}");
            }
        }

        //Várakozik amig az outputdirectory-ban megjelenik egy file
        public static async Task<bool> WaitForGeneratedFilesAsync(Config config)
        {
            string outputDir = config.outputdirectory ?? "comfyoutput";
            int maxSeconds = config.maxworktime > 0 ? config.maxworktime : 60; // alapértelmezett 60 mp
            int waited = 0;
            int checkInterval = 1000; // 1 másodpercenként ellenőrzés

            if (!Directory.Exists(outputDir))
            {
                Console.WriteLine($"[Wait] Output directory not found: {outputDir}");
                return false;
            }

            Console.WriteLine($"[Wait] Waiting for generated files in '{outputDir}' (max {maxSeconds}s)...");

            // Vár, amíg megjelenik legalább egy file vagy lejár az idő
            while (waited < maxSeconds * 1000)
            {
                var files = Directory.GetFiles(outputDir);
                if (files.Length > 0)
                {
                    Console.WriteLine($"[Wait] Found first file after {waited / 1000}s. Waiting +3 seconds for others...");
                    await Task.Delay(3000); // várjunk még 3 másodpercet
                    return true;
                }

                await Task.Delay(checkInterval);
                waited += checkInterval;
            }

            Console.WriteLine($"[Wait] Timeout reached ({maxSeconds}s), no files generated.");
            return false;
        }


    }//class end
}
