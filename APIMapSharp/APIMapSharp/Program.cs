using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Globalization;

namespace APIMapSharp
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var RootDir = args.Length > 0 ? args[0] : Path.GetDirectoryName(Assembly.GetEntryAssembly().Location);
            var OutputDir = args.Length > 1 ? args[1] : RootDir;
            var files = Directory.GetFiles(RootDir, "*.cs", SearchOption.AllDirectories);
            var ParseMembers = new List<MemberModel>();
            foreach (var file in files)
            {
                var Parser = new CsFileParser();
                ParseMembers.AddRange(Parser.ParseFileToInfoList(file));
            }
        }
    }
}
