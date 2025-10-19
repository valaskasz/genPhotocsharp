using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using genPhoto.Models;
using genPhoto.Services;

namespace genPhoto.Photoserver
{
    public class Photogeneratorservice
    {
        //Fotó generálással kapcsolatos függvények
        //RunPhotogeneratorAsync ->   Futtatja a loopot és a logikát
        //          ->getNextTaskAsync ->Lekérdezi a következő feladatot
        //          ->ConfirmPhotoRequest  ->Visszaigazolja a request teljesítését
        //          ->

        private readonly HttpClient _client;

        public Photogeneratorservice(HttpClient client)
        {
            _client = client;
        }

        public static async Task RunPhotoGeneratorAsync(Config config)
        {
            while (true)
            {
                Console.WriteLine("[PhotoGen] Új feladat kérése...");
                var task = await GetNextTaskAsync(config);

                if (task == null)
                {
                    Console.WriteLine("[PhotoGen] Nincs feladat, várok...");
                    await Task.Delay(5000); // vár, majd újrapróbál
                    continue;
                }

                Console.WriteLine($"[PhotoGen] Feladat érkezett: {task.id}, user={task.user}, model={task.modelname}");

                //Visszaigazolja, hogy elkezdi a feladatot
                await ConfirmPhotoRequestAsync(config, task.id);
                FileService.ClearOutputDirectory(config);
                await GeneratorTemplatesHandler.RunComfyUIAsync(config, task);

                //wait until there is a file in outputdirectory, and some more time (3 sec) if more resultst appear
                //ToDo: A várakozási időt a taskhoz kell igazítani (video generálás)
                bool therearefiles=await FileService.WaitForGeneratedFilesAsync(config);

                if (therearefiles)
                {
                    await UploadAllGeneratedFiles(config, task.id);
                    await ClosePhotoRequestAsync(config, task.id, false, "", true);
                    // Itt jön majd képfeldolgozási kérés lezárás

                    Console.WriteLine($"[PhotoGen] Kész: {task.id}");
                }
                else
                {
                    await ClosePhotoRequestAsync(config, task.id, true, $"Time limit exceed ({config.maxworktime}sec)", false);
                }
            }
        }

        private static async Task<PhotoTask?> GetNextTaskAsync(Config config)
        {
            using var client = new HttpClient { BaseAddress = new Uri(config.hostname) };

            try
            {
                var response = await client.PostAsync("getgentask", null);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();

                Console.WriteLine($"A következő feladat érkezett: {json}");

                var task = string.IsNullOrWhiteSpace(json) || json == "null"
                             ? null
                             : System.Text.Json.JsonSerializer.Deserialize<PhotoTask>(json);

                return task;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"API hiba: {ex.Message}");
                return null;
            }
        }

        private static async Task<bool> ConfirmPhotoRequestAsync(Config config, int taskId)
        {
            using var client = new HttpClient { BaseAddress = new Uri(config.hostname) };

            var payload = new
            {
                id = taskId,
                securitytoken = config.securitytoken
            };

            try
            {
                var json = System.Text.Json.JsonSerializer.Serialize(payload);
                var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

                var response = await client.PostAsync("confirmphotorequest", content);
                response.EnsureSuccessStatusCode();

                var responseJson = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[PhotoGen] Confirm response: {responseJson}");

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PhotoGen] Confirm hiba: {ex.Message}");
                return false;
            }
        }

        private static async Task<bool> ClosePhotoRequestAsync(Config config, int taskId, bool _refused,
            string _refusereason, bool generated)
        {
            using var client = new HttpClient { BaseAddress = new Uri(config.hostname) };

            var payload = new
            {
                id = taskId,
                securitytoken = config.securitytoken,
                refused=_refused,
                refusereason=_refusereason,
                generated = generated
            };

            try
            {
                var json = System.Text.Json.JsonSerializer.Serialize(payload);
                var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

                var response = await client.PostAsync("closephotorequest", content);
                response.EnsureSuccessStatusCode();

                var responseJson = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[PhotoGen] Close response: {responseJson}");

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PhotoGen] Confirm hiba: {ex.Message}");
                return false;
            }
        }




        public static async Task<int?> UploadAllGeneratedFiles(Config config, int genrequestid)
        {
            if (string.IsNullOrWhiteSpace(config.outputdirectory) || !Directory.Exists(config.outputdirectory))
            {
                Console.WriteLine("[Upload] Output directory not found.");
                return null;
            }

            var files = Directory.GetFiles(config.outputdirectory);
            if (files.Length == 0)
            {
                Console.WriteLine("[Upload] No files found in output directory.");
                return 0;
            }

            int uploadedCount = 0;

            foreach (var file in files)
            {
                try
                {
                    var result = await UploadGeneratedFileAsync(file, config.hostname, genrequestid);
                    if (result.HasValue)
                    {
                        uploadedCount++;
                        Console.WriteLine($"[Upload] File uploaded: {Path.GetFileName(file)}");

                        // Sikeres feltöltés után törlés
                        try
                        {
                            File.Delete(file);
                            Console.WriteLine($"[Upload] File deleted: {Path.GetFileName(file)}");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"[Upload] Failed to delete file {Path.GetFileName(file)}: {ex.Message}");
                        }
                    }
                    else
                    {
                        Console.WriteLine($"[Upload] Failed to upload: {Path.GetFileName(file)}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Upload] Exception while uploading {Path.GetFileName(file)}: {ex.Message}");
                }
            }

            return uploadedCount;
        }



        public static async Task<int?> UploadGeneratedFileAsync(string filePath, string hostname, int genrequestid)
        {
            if (!File.Exists(filePath))
            {
                Console.WriteLine("File not found: " + filePath);
                return null;
            }

            using var _client = new HttpClient();
            using var form = new MultipartFormDataContent();
            using var fileStream = File.OpenRead(filePath);
            using var fileContent = new StreamContent(fileStream);

            fileContent.Headers.ContentType =
                new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");

            form.Add(fileContent, "file", Path.GetFileName(filePath));
            // task id hozzáadása (mint sima form mező)
            form.Add(new StringContent(genrequestid.ToString()), "genrequestid");

            var response = await _client.PostAsync($"{hostname}generatedfilesave", form);
            var responseString = await response.Content.ReadAsStringAsync();

            Console.WriteLine("Response: " + responseString);

            try
            {
                var json = System.Text.Json.JsonDocument.Parse(responseString);
                if (json.RootElement.TryGetProperty("id", out var idProp))
                {
                    return idProp.GetInt32();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error parsing response: " + ex.Message);
            }

            return null;
        }

    } //class end

}//Namespace end
