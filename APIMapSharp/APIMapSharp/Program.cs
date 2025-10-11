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
                ParseMembers.AddRange(CsFileParser.ParseFileToInfoList(file));
            }

            CsFileParser.Duplicate(ref ParseMembers);

            foreach (var member in ParseMembers)
            {
                Console.Write(member.NameSpace);
                Console.Write("_");
                Console.Write(member.TypeName);
                Console.Write("_");
                Console.Write(member.MemberName);
                Console.Write("_");
                Console.Write(member.NestMemberName);
                Console.WriteLine();
            }

            MarkdownMaker.Output(ParseMembers, OutputDir + @"\Overall");
            CsFileParser.RemovePrivateAndInternal(ref ParseMembers);
            MarkdownMaker.Output(ParseMembers, OutputDir + @"\ApiDoc");
        }
    }
}
