using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using genPhoto.Models;
using genPhoto.Services;
using genPhoto.Photoserver;

class Program
{
    static async Task Main(string[] args)
    {
        var config = await myConfig.LoadConfig("appsettings.json");
        if (config == null) return;

        if (string.IsNullOrEmpty(config.securitytoken))
        {
            Console.WriteLine("Please add the security token");
            string? securityToken = Console.ReadLine();
            config.securitytoken = securityToken ?? "";
            config = await myConfig.SaveConfig("appsettings.json", config);
        }
        else
        {
            Console.WriteLine("security Token is ready for use, starting server...");
            Console.WriteLine("Your security token is:" + config.securitytoken);
        }

        // közvetlenül await-eld
        //await Photogeneratorservice.RunPhotoGeneratorAsync(config);
        var demoComfyUIService = DemoComfyUIService.RunDemoComfyUIAsync(config);
        var photoTask = Photogeneratorservice.RunPhotoGeneratorAsync(config);
        var fileTask = FileService.RunFileRequestHandlerAsync(config);
        await Task.WhenAll(fileTask, photoTask,demoComfyUIService);
    }



    

}  //Program class end





