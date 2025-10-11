using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace APIMapSharp
{
    /// <summary>
    /// マークダウンの生成用クラス
    /// </summary>
    internal class MarkdownMaker
    {
        /// <summary>
        /// メンバー情報を任意のフォルダにマークダウンとして出力する
        /// </summary>
        /// <param name="members">メンバー情報のリスト</param>
        /// <param name="outputDir">出力先のフォルダ</param>
        internal static void Output(List<MemberModel> members, string outputDir)
        {
            var Trg = new List<MemberModel>(members);
            PrepareOutputDirectory(outputDir);
            var OutNsList = WriteNamespaceList(ref Trg, outputDir);
            var OutTypeList = WriteNamespaceInfo(OutNsList, ref Trg, outputDir);
            var OutMemberList = WriteTypeInfo(OutTypeList, ref Trg, outputDir);

            Console.WriteLine("Markdown files have been generated.");
        }

        /// <summary>
        /// 対象のフォルダを事前に作成、もしくはマークダウンを全削除
        /// </summary>
        /// <param name="outputDirectory">対象フォルダ</param>
        private static void PrepareOutputDirectory(string outputDirectory)
        {
            if (Directory.Exists(outputDirectory))
            {
                foreach (var file in Directory.GetFiles(outputDirectory, "*.md"))
                {
                    File.Delete(file);
                }
            }
            else
            {
                Directory.CreateDirectory(outputDirectory);
            }
        }

        /// <summary>
        /// 名前空間をリストアップしたマークダウンファイルを作る<br/>
        /// 出力された情報はメンバー情報から削除されます
        /// </summary>
        /// <param name="members">メンバー情報</param>
        /// <param name="outputDir">出力先のフォルダ</param>
        /// <returns>出力した名前空間名のリスト</returns>
        private static List<MemberModel> WriteNamespaceList(ref List<MemberModel> members, string outputDir)
        {
            var Sb = new StringBuilder();
            var OutList = new List<MemberModel>();

            Sb.AppendLine("# Namespaces\n");
            var i = 0;
            while (i < members.Count())
            {
                if (members[i].TypeName == "")
                {
                    Sb.AppendLine($"- [{members[i].NameSpace}](./{members[i].NameSpace}.md)");
                    OutList.Add(members[i]);
                    members.RemoveAt(i);
                }
                else
                {
                    i++;
                }
            }
            WriteMarkdownWithToc(Path.Combine(outputDir, "Namespaces.md"), Sb);
            return OutList;
        }

        /// <summary>
        /// 対象のフォルダに名前空間の情報についてマークダウンファイルを作成<br/>
        /// 出力された情報はメンバー情報から削除されます
        /// </summary>
        /// <param name="outNs">対象の名前空間名</param>
        /// <param name="members">メンバー情報</param>
        /// <param name="outputDir">出力先のフォルダ</param>
        /// <returns>出力したクラスや構造体のリスト</returns>
        private static List<MemberModel> WriteNamespaceInfo(List<MemberModel> outNs, ref List<MemberModel> members, string outputDir)
        {
            var OutList = new List<MemberModel>();
            foreach (var NS in outNs.Select(x => x.NameSpace))
            {
                var Sb = new StringBuilder();

                AppendBackLink(ref Sb, "Namespaces");
                Sb.AppendLine($"# Namespace: {NS}\n");

                foreach (TypeUnderNamespace WriteType in Enum.GetValues(typeof(TypeUnderNamespace)))
                {
                    var FirstAdd = true;

                    var Trg = 0;
                    while (Trg < members.Count())
                    {
                        if (members[Trg].NameSpace == NS & members[Trg].MemberName == "" & members[Trg].Type == WriteType)
                        {
                            if (FirstAdd) Sb.AppendLine($"## {Extensions.ToDescriptionString(WriteType)}");
                            OutList.Add(members[Trg]);
                            if (WriteType == TypeUnderNamespace.Enum | WriteType == TypeUnderNamespace.Struct)
                            {
                                Sb.AppendLine($"- {members[Trg].TypeName}");
                                Sb.AppendLine(XmlParser.ToMarkdown(members[Trg].XmlComment) + "\n");
                                OutList.AddRange(AppendNestMember(members[Trg], ref members, ref Sb, insideClass: false));
                            }
                            else
                            {
                                Sb.AppendLine($"- [{members[Trg].TypeName}](./{NS}_{members[Trg].TypeName}.md)");
                                Sb.AppendLine(XmlParser.ToMarkdown(members[Trg].XmlComment) + "\n");
                            }
                            members.RemoveAt(Trg);
                            FirstAdd = false;
                        }
                        else
                        {
                            Trg++;
                        }
                    }
                }
                AppendBackLink(ref Sb, "Namespaces");
                WriteMarkdownWithToc(Path.Combine(outputDir, $"{NS}.md"), Sb);
            }
            return OutList;
        }

        /// <summary>
        /// 対象のフォルダにクラスや構造体の情報についてマークダウンファイルを作成<br/>
        /// 出力された情報はメンバー情報から削除されます
        /// </summary>
        /// <param name="outType">対象のクラスや構造体情報</param>
        /// <param name="members">メンバー情報</param>
        /// <param name="outputDir">出力先のフォルダ</param>
        /// <returns>出力した情報のリスト</returns>
        private static List<MemberModel> WriteTypeInfo(List<MemberModel> outType, ref List<MemberModel> members, string outputDir)
        {
            var OutList = new List<MemberModel>();
            foreach (var NsType in outType)
            {
                var Sb = new StringBuilder();
                AppendBackLink(ref Sb, NsType.NameSpace);
                foreach (TypeUnderClass WriteType in Enum.GetValues(typeof(TypeUnderClass)))
                {
                    var FirstAdd = true;
                    var Trg = 0;
                    while (Trg < members.Count())
                    {
                        if (members[Trg].MemberType == WriteType & members[Trg].NameSpace == NsType.NameSpace & members[Trg].TypeName == NsType.TypeName & members[Trg].NestMemberName == "")
                        {
                            if (FirstAdd) Sb.AppendLine($"## {Extensions.ToDescriptionString(WriteType)}");
                            OutList.Add(members[Trg]);

                            if (WriteType == TypeUnderClass.Struct | WriteType == TypeUnderClass.Enum)
                            {
                                Sb.AppendLine($"### {Extensions.ToDescriptionString(members[Trg].MemberAcces)} {members[Trg].RetType} {members[Trg].MemberName}");
                                Sb.AppendLine(XmlParser.ToMarkdown(members[Trg].XmlComment + "\n"));
                                OutList.AddRange(AppendNestMember(members[Trg], ref members, ref Sb, insideClass: true));
                            }
                            else
                            {
                                Sb.AppendLine($"### {Extensions.ToDescriptionString(members[Trg].MemberAcces)} {members[Trg].RetType} {members[Trg].MemberName}");
                                Sb.AppendLine(XmlParser.ToMarkdown(members[Trg].XmlComment) + "\n");
                            }

                            members.RemoveAt(Trg);
                            FirstAdd = false;
                        }
                        else
                        {
                            Trg++;
                        }

                    }
                }
                AppendBackLink(ref Sb, NsType.NameSpace);
                WriteMarkdownWithToc(Path.Combine(outputDir, $"{NsType.NameSpace}_{NsType.TypeName}.md"), Sb);
            }
            return OutList;
        }

        /// <summary>
        /// 列挙型や構造体のように紐づく要素があるものについてマークダウン文字列で追記する<br/>
        /// 追記された情報はメンバー情報から削除されます
        /// </summary>
        /// <param name="parentMember">親メンバー</param>
        /// <param name="members">メンバー情報</param>
        /// <param name="sb">付与対象のマークダウン文字列</param>
        /// <param name="insideClass">クラス内の処理の場合はtrue</param>
        /// <returns>追記されたメンバー情報</returns>
        private static List<MemberModel> AppendNestMember(MemberModel parentMember, ref List<MemberModel> members, ref StringBuilder sb, bool insideClass)
        {
            var appendList = new List<MemberModel>();
            sb.AppendLine(">Member\n>---");
            var Trg = 0;
            var ParInfo = parentMember.NameSpace + "_" + parentMember.TypeName;
            var IsStruct = insideClass ? parentMember.MemberType == TypeUnderClass.Struct : parentMember.Type == TypeUnderNamespace.Struct;
            if (insideClass) ParInfo += "_" + parentMember.MemberName;
            while (Trg < members.Count())
            {
                var TrgInfo = members[Trg].NameSpace + "_" + members[Trg].TypeName;
                if (insideClass) TrgInfo += "_" + members[Trg].MemberName;

                var Name = insideClass ? members[Trg].NestMemberName : members[Trg].MemberName;
                if (ParInfo == TrgInfo & Name != "")
                {
                    if (IsStruct)
                    {
                        if (insideClass) sb.AppendLine($">>- {Extensions.ToDescriptionString(members[Trg].NestMemberAcces)} {members[Trg].RetType} {members[Trg].NestMemberName}");
                        else sb.AppendLine($">>- {Extensions.ToDescriptionString(members[Trg].MemberAcces)} {members[Trg].RetType} {members[Trg].MemberName}");
                    }
                    else
                    {
                        sb.AppendLine($">>- {Name}");
                    }
                    sb.AppendLine($">>{XmlParser.ToMarkdown(members[Trg].XmlComment)}");
                    sb.AppendLine(">>---");
                    appendList.Add(members[Trg]);
                    members.RemoveAt(Trg);
                }
                else
                {
                    Trg++;
                }
            }

            return appendList;
        }

        /// <summary>
        /// 対象のファイルに保存対象のマークダウン文字列の目次を付与して保存
        /// </summary>
        /// <param name="filePath">保存先ファイルパス</param>
        /// <param name="originalContent">保存対象のマークダウン文字列</param>
        private static void WriteMarkdownWithToc(string filePath, StringBuilder originalContent)
        {
            var lines = originalContent.ToString().Split('\n').ToList();
            var toc = GenerateTocFromLines(lines);

            var finalBuilder = new StringBuilder();

            bool inserted = false;
            for (int i = 0; i < lines.Count; i++)
            {
                // 最初の "##" セクションの次に TOC を挿入
                //if (!inserted && lines[i].StartsWith("## "))
                if (!inserted)
                {
                    finalBuilder.AppendLine();
                    finalBuilder.AppendLine(toc);
                    inserted = true;
                }
                finalBuilder.AppendLine(lines[i].TrimEnd());
            }

            File.WriteAllText(filePath, finalBuilder.ToString());
        }

        /// <summary>
        /// マークダウンの全文字列から目次を生成
        /// </summary>
        /// <param name="markdownLines">マークダウンの文字列</param>
        /// <returns>目次用文字列</returns>
        private static string GenerateTocFromLines(IEnumerable<string> markdownLines)
        {
            var TOC = new StringBuilder();
            TOC.AppendLine("# Table of Contents");

            foreach (var line in markdownLines)
            {
                if (line.StartsWith("## "))
                {
                    var title = line.Substring(3).Trim();
                    var anchor = GenerateMarkdownAnchor(title);
                    TOC.AppendLine($"- [{title}](#{anchor})");
                }
                else if (line.StartsWith("### "))
                {
                    var title = line.Substring(4).Trim();
                    var anchor = GenerateMarkdownAnchor(title);
                    TOC.AppendLine($"  - [{title}](#{anchor})");
                }
            }

            TOC.AppendLine();
            return TOC.ToString();
        }

        /// <summary>
        /// 任意のファイルに戻るようなマークダウン用リンクを末尾に付与<br/>
        /// 対象のファイルは同じフォルダにあることが前提です
        /// </summary>
        /// <param name="sb">付与対象の文字列</param>
        /// <param name="BackFilename">付与対象のファイル文字列</param>
        private static void AppendBackLink(ref StringBuilder sb, string BackFilename)
        {
            sb.AppendLine($"---\n");
            sb.AppendLine($"---\n");
            sb.AppendLine($"[← Back to {BackFilename}](./{BackFilename}.md)\n");
        }

        /// <summary>
        /// マークダウンのリンクを作成
        /// </summary>
        /// <param name="title">リンクのタイトル</param>
        /// <returns>リンク用アンカー文字列</returns>
        private static string GenerateMarkdownAnchor(string title)
        {
            // GitHub形式のアンカーを生成：小文字、空白→-、記号削除
            var Anchor = title.ToLowerInvariant();
            Anchor = Regex.Replace(Anchor, @"[^\w\s\-]", ""); // 記号除去
            Anchor = Regex.Replace(Anchor, @"\s+", "-");      // 空白→-
            return Anchor;
        }
    }
}
