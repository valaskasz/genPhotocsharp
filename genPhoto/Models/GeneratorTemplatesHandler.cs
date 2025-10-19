using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Threading.Tasks;
using genPhoto.Models;

namespace genPhoto.Photoserver
{
    public class ConvertResolutionString
    {
        public string Width { get; set; }
        public string Height { get; set; }
        public ConvertResolutionString(string resstring)
        {
            string[] data = resstring.Split('x','X');
            if (data.Length == 2 &&
                int.TryParse(data[0], out int w) &&
                int.TryParse(data[1], out int h))
            {
                Width = data[0];
                Height = data[1];
            } else
            {
                throw new ArgumentException("Invalid resolution format. Expected format: WWWxHHH");
            }
        }
    }

    public class GeneratorTemplatesHandler
    {
        //ToDo: Inputfile-t kezelni (he kell, letölteni) 
        public static async Task RunComfyUIAsync(Config config, PhotoTask photoTask)
        {
            //Console.WriteLine("Comfy indító elindult, paraméterek feldolgozása elkezd");
            using var client = new HttpClient();
            var myres = new ConvertResolutionString(photoTask.resolution);

            var workflowJson = File.ReadAllText(Path.Combine(config.templatedir, "simplegen.json");
            workflowJson = workflowJson
                //A modelname nem a konrétan haszánlt modellt fogja jelezni .Replace("MODEL_PLACEHOLDER", photoTask.modelname)
                //.Replace("LORA_PLACEHOLDER", )
                .Replace("WIDTH_PLACEHOLDER", myres.Width)
                .Replace("HEIGHT_PLACEHOLDER", myres.Height)
                .Replace("BATCH_PLACEHOLDER", photoTask.batchsize.ToString());
            //.Replace("LORA_WEIGHT_PLACEHOLDER", loraWeight.ToString(System.Globalization.CultureInfo.InvariantCulture));

           // Console.WriteLine("ComfyUI elindiítása az alábbi paraméterekkel:");Console.WriteLine(workflowJson);
            var content = new StringContent(workflowJson, Encoding.UTF8, "application/json");
            var response = await client.PostAsync(config.comfyUI, content);

            response.EnsureSuccessStatusCode();
            Console.WriteLine("[ComfyUI] Workflow elindítva.");
        }
    }
}
