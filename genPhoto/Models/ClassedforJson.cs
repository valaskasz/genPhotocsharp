using genPhoto.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace genPhoto.Models
{
    internal class ClassedforJson
    {
    }

    public class FileRequestResponse
    {
        public string Status { get; set; }
        public int Id { get; set; }
        public FileData File { get; set; }
        public string User { get; set; }
        public bool Tostore { get; set; }
    }

    public class FileData
    {
        public int Id { get; set; }
        public string Filename { get; set; }
        public string Directory { get; set; }
    }

    public class FileInfoResponse
    {
        public string Status { get; set; }
        public FileData File { get; set; }
    }

}
public class PhotoTask
{
    public int id { get; set; }
    public string dcreated { get; set; }
    public string promptpositive { get; set; }
    public string promptnegative { get; set; }
    public string resolution { get; set; }
    public int priority { get; set; }
    public string modelname { get; set; }
    public string user { get; set; }
    public FileData inputfile { get; set; }
    public bool useinputfile { get; set; }
    public int batchsize { get; set; }  //ToDo: New value, should be updated on serverside
}
