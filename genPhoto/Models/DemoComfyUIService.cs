using genPhoto.Models;
using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

public static class DemoComfyUIService
{
    public static async Task RunDemoComfyUIAsync(Config config)
    {
        Console.WriteLine($"Trying to start demo ComfyUI server on {config.comfyUI}");
        var url = config.comfyUI ?? "http://127.0.0.1:8188/prompt";
        var prefix = url.EndsWith("/") ? url : url + "/";
        prefix = prefix.Replace("http://", "http://"); // a HttpListener formátumhoz

        using var listener = new HttpListener();
        listener.Prefixes.Add(prefix);
        try
        {
            listener.Start();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DemoComfyUI] Listener {prefix} nem indult el: {ex.Message}");
            return;
        }

        Console.WriteLine($"[DemoComfyUI] Teszt ComfyUI szerver fut a következő címen: {url}");

        while (true)
        {
            try
            {
                var context = await listener.GetContextAsync();
                var request = context.Request;

                if (request.HttpMethod == "POST")
                {
                    using var reader = new StreamReader(request.InputStream, request.ContentEncoding);
                    var body = await reader.ReadToEndAsync();

                    Console.WriteLine("[DemoComfyUI] Kapott egy JSON-t:");
                    //Console.WriteLine(body);

                    // Itt várunk 5 másodpercet, mintha a ComfyUI dolgozna
                    await Task.Delay(5000);

                    // Készítünk egy teszt kimeneti fájlt
                    // Készítünk egy teszt kimeneti fájlt
                    var outputDir = config.outputdirectory ?? "comfyoutput";
                    if (!Directory.Exists(outputDir))
                        Directory.CreateDirectory(outputDir);

                    var demoFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "demo.jpeg");
                    if (!File.Exists(demoFile))
                    {
                        Console.WriteLine("[DemoComfyUI] Figyelem: a demo.jpg fájl nem található a program könyvtárában!");
                    }
                    else
                    {
                        var filename = $"output_{DateTime.Now:yyyyMMdd_HHmmss}.jpg";
                        var fullPath = Path.Combine(outputDir, filename);

                        File.Copy(demoFile, fullPath, overwrite: true);

                        Console.WriteLine($"[DemoComfyUI] Létrehozott dummy kimeneti kép: {fullPath}");

                        var response = context.Response;
                        response.StatusCode = 200;
                        var jsonResponse = JsonSerializer.Serialize(new { status = "ok", output = filename });
                        var buffer = Encoding.UTF8.GetBytes(jsonResponse);
                        await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                        response.Close();
                        Console.WriteLine($"[DemoComfyUI] Létrehozott kimeneti fájl: {fullPath}");
                    }
                    
                }
                else
                {
                    context.Response.StatusCode = 405; // Method Not Allowed
                    context.Response.Close();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DemoComfyUI] Hiba: {ex.Message}");
                await Task.Delay(1000);
            }
        }
    }
}
