using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace APIMapSharp
{
    /// <summary>
    /// C#のソースコードの構造解析クラス
    /// </summary>
    internal class CsFileParser
    {
        /// <summary>名前空間より外になる{}のカウント差</summary>
        private const int OUT_OF_NAMESPACE_BRACE_CNT = 0;
        /// <summary>名前空間の直下となる{}のカウント値</summary>
        private const int UNDER_NAMESPACE_BRACE_CNT = 1;
        /// <summary>名前空間の二段下の階層(クラス内や構造体内)となる{}のカウント値</summary>
        private const int UNDER_TYPE_BRACE_CNT = 2;
        /// <summary>クラス内の列挙型や構造体の階層となる{}のカウント値</summary>
        private const int UNDER_NEST_MEMBER_BRACE_BNT = 3;


        /// <summary>
        /// 対象のファイルからクラスやメソッドの情報をリストで取得する
        /// </summary>
        /// <param name="filePath">対象のファイルパス</param>
        /// <returns>対象ファイルに含まれる全メソッドやフィールド</returns>
        internal static List<MemberModel> ParseFileToInfoList(string filePath)
        {
            var Members = new List<MemberModel>();
            var CurrentMemberInfo = new MemberModel();
            var XmlComment = new StringBuilder();
            var Lines = File.ReadAllLines(filePath);
            var BraceCnt = 0;

            foreach (var Line in Lines)
            {
                var Trimmed = Line.Trim();
                if (Trimmed.StartsWith("{")) BraceCnt++;
                else if (Trimmed.StartsWith("}")) BraceCnt--;

                if (TryParseXmlComment(Trimmed, ref XmlComment)) continue;
                if (IsLineComment(Trimmed)) continue;

                switch (BraceCnt)
                {
                    case OUT_OF_NAMESPACE_BRACE_CNT:
                        InitTypeInfo(ref CurrentMemberInfo);

                        if (TryParseNamespace(Trimmed, ref CurrentMemberInfo)) AddMember(CurrentMemberInfo, ref Members, ref XmlComment);
                        break;
                    case UNDER_NAMESPACE_BRACE_CNT:
                        InitTypeInfo(ref CurrentMemberInfo);

                        if (TryParseTypeDeclaration(Trimmed, ref CurrentMemberInfo, insideType: false)) AddMember(CurrentMemberInfo, ref Members, ref XmlComment);
                        break;
                    case UNDER_TYPE_BRACE_CNT:
                        InitUnderTypeInfo(ref CurrentMemberInfo);

                        if (TryParseTypeDeclaration(Trimmed, ref CurrentMemberInfo, insideType: true)) AddMember(CurrentMemberInfo, ref Members, ref XmlComment);
                        else if (TryParseMember(Line, ref CurrentMemberInfo, insideClass: false)) AddMember(CurrentMemberInfo, ref Members, ref XmlComment);
                        else if (TryParseEnumMember(Line, ref CurrentMemberInfo, insideClass: false)) AddMember(CurrentMemberInfo, ref Members, ref XmlComment);
                        break;
                    case UNDER_NEST_MEMBER_BRACE_BNT:
                        if (CurrentMemberInfo.MemberType == TypeUnderClass.Enum)
                        {
                            if (TryParseEnumMember(Line, ref CurrentMemberInfo, insideClass: true)) AddMember(CurrentMemberInfo, ref Members, ref XmlComment);
                        }
                        else if (CurrentMemberInfo.MemberType == TypeUnderClass.Struct)
                        {
                            if (TryParseMember(Line, ref CurrentMemberInfo, insideClass: true)) AddMember(CurrentMemberInfo, ref Members, ref XmlComment);
                        }
                        break;
                    default: break;
                }
            }

            return Members;
        }

        /// <summary>
        /// メンバー情報の重複を削除する
        /// </summary>
        /// <param name="members">メンバー情報</param>
        internal static void Duplicate(ref List<MemberModel> members)
        {
            var RefIndex = 0;
            while (RefIndex < members.Count())
            {
                var CompIndex = RefIndex + 1;
                while (CompIndex < members.Count())
                {
                    if (members[RefIndex].Equals(members[CompIndex])) members.RemoveAt(CompIndex);
                    else CompIndex++;
                }
                RefIndex++;
            }
        }

        /// <summary>
        /// アクセス修飾子がprivateとinternal
        /// </summary>
        /// <param name="members">メンバー情報</param>
        internal static void RemovePrivateAndInternal(ref List<MemberModel> members)
        {
            var i = 0;
            var Accees = new Accesibility[3] { Accesibility.Internal, Accesibility.Private, Accesibility.ProtectedInternal };
            while (i < members.Count())
            {
                if (Accees.Contains(members[i].TypeAcces)) members.RemoveAt(i);
                else if (Accees.Contains(members[i].MemberAcces)) members.RemoveAt(i);
                else if (Accees.Contains(members[i].NestMemberAcces)) members.RemoveAt(i);
                else i++;
            }
        }

        /// <summary>
        /// 対象の行がxmlコメントの対象であればバッファに追加する
        /// </summary>
        /// <param name="line">先頭と末尾から空白を削除済みの対象の行</param>
        /// <param name="buf">角のy先バッファ</param>
        /// <returns>xmlコメントの対象行だった場合はtrue</returns>
        private static bool TryParseXmlComment(string line, ref StringBuilder buf)
        {
            if (line.StartsWith("///"))
            {
                buf.Append(line.Substring(3).Trim());
                return true;
            }
            else
            {
                return false;
            }
        }

        /// <summary>
        /// 対象の行がコメント行であるかどうかを確認する
        /// </summary>
        /// <param name="line">先頭と末尾から空白を削除済みの対象の行</param>
        /// <returns>コメント行であった場合はtrue</returns>
        private static bool IsLineComment(string line)
        {
            return line.StartsWith("//");
        }

        /// <summary>
        /// 対象の文字列が名前空間に関する記述であれば、格納情報を更新する
        /// </summary>
        /// <param name="line">対象の文字列</param>
        /// <param name="member">情報格納変数</param>
        /// <returns>名前空間に関する記述の場合true</returns>
        private static bool TryParseNamespace(string line, ref MemberModel member)
        {
            var regex = new Regex(@"^\s*namespace\s+([a-zA-Z0-9_.]+)");
            var match = regex.Match(line);

            if (match.Success)
            {
                member.NameSpace = match.Groups[1].Value;
                return true;
            }
            else
            {
                return false;
            }
        }

        /// <summary>
        /// 対象の文字列がクラスや構造体に関する記述であるか確認<br/>
        /// クラスや構造体であればメンバー情報を更新する
        /// </summary>
        /// <param name="line">対象の文字列</param>
        /// <param name="member">メンバー情報</param>
        /// <param name="insideType">クラスや構造体の内部であればtrue</param>
        /// <returns>クラスや構造体に関する記述であればtrue</returns>
        private static bool TryParseTypeDeclaration(string line, ref MemberModel member, bool insideType)
        {
            var regex = BuildTypeRegex();
            var match = regex.Match(line);

            if (match.Success)
            {
                var modifiers = match.Groups["modifier"].Captures.Cast<Capture>().Select(c => c.Value.Trim()).ToList();

                //アクセス修飾子（public, protected, internal, private）がない場合はデフォルトで 'internal'
                var Access = ParseAccessEnum(modifiers, Accesibility.Internal);

                //型の種類（class, struct, enum, interface）
                var Type = TypeUnderNamespace.Unknown;
                switch (match.Groups[1].Value.ToLower())
                {
                    case "interface": Type = TypeUnderNamespace.Interface; break;
                    case "class": Type = TypeUnderNamespace.Class; break;
                    case "struct": Type = TypeUnderNamespace.Struct; break;
                    case "enum": Type = TypeUnderNamespace.Enum; break;
                    default: break;
                }
                //クラス名
                var Name = match.Groups[2].Value;
                //メンバー情報を更新
                if (insideType)
                {
                    member.MemberAcces = Access;
                    if (Type == TypeUnderNamespace.Struct) member.MemberType = TypeUnderClass.Struct;
                    else if (Type == TypeUnderNamespace.Enum) member.MemberType = TypeUnderClass.Enum;
                    member.MemberName = Name;
                }
                else
                {
                    member.TypeAcces = Access;
                    member.Type = Type;
                    member.TypeName = Name;
                }

                return true;
            }

            return false;
        }


        /// <summary>
        /// 対象の文字列がメソッドやフィールド等に関する記述であるか確認<br/>
        /// メソッドやフィールドであればメンバー情報を更新する
        /// </summary>
        /// <param name="line">対象文字列</param>
        /// <param name="member">メンバー情報</param>
        /// <param name="insideClass">クラス内の処理であればtrue</param>
        /// <returns>メソッドやフィールドに関する記述であればtrue</returns>
        private static bool TryParseMember(string line, ref MemberModel member, bool insideClass)
        {
            var MethodRegex = BuildMethodRegex();
            var FieldRegex = BuildFieldRegex();

            var MethodMatch = MethodRegex.Match(line);
            var FieldMatch = FieldRegex.Match(line);

            if (MethodMatch.Success || FieldMatch.Success)
            {
                var IsMethod = MethodMatch.Success;
                var Match = IsMethod ? MethodMatch : FieldMatch;

                //デフォルトのアクセス修飾子（interface なら public、それ以外は private）
                var DefAccess = member.Type == TypeUnderNamespace.Interface ? Accesibility.Public : Accesibility.Private;

                //修飾子の抽出
                var modifiers = Match.Groups["modifier"].Captures.Cast<Capture>().Select(c => c.Value.Trim()).ToList();

                //アクセス修飾子の判定（protected internal の対応も含む）
                var Access = ParseAccessEnum(modifiers, DefAccess);

                //型、名前、引数を抽出
                var RetType = Match.Groups["type"].Value.Trim();
                var Name = Match.Groups["name"].Value.Trim();
                var ParameterList = Match.Groups["params"].Value.Trim();

                //メンバー情報を更新
                if (insideClass)
                {
                    member.NestMemberType = IsMethod ? TypeUnderClass.Method : TypeUnderClass.Field;
                    member.NestMemberAcces = Access;
                    member.NestMemberName = Name;
                }
                else
                {
                    member.MemberType = IsMethod ? TypeUnderClass.Method : TypeUnderClass.Field;
                    member.MemberAcces = Access;
                    member.MemberName = IsMethod ? $"{Name}({ParameterList})" : Name;
                }
                member.RetType = RetType;

                return true;
            }
            return false;
        }

        /// <summary>
        /// 対象の文字列がenumのメンバーに関する記述であれば情報を追加する
        /// </summary>
        /// <param name="line">対象文字列</param>
        /// <param name="member">メンバー情報</param>
        /// <param name="insideClass">クラス内の処理の場合はtrue</param>
        /// <returns>enumのメンバーに関する記述であればtrue</returns>
        private static bool TryParseEnumMember(string line, ref MemberModel member, bool insideClass)
        {
            var Regex = new Regex(@"^\s*([a-zA-Z0-9_]+)\s*(=\s*[^,]+)?\s*,?");
            var Match = Regex.Match(line);

            if (Match.Success)
            {
                var name = Match.Groups[1].Value;

                if (insideClass) member.NestMemberName = name;
                else member.MemberName = name;
                return true;
            }
            else
            {
                return false;
            }
        }

        /// <summary>
        /// リストへxmlコメントとともに追加<br/>
        /// xmlコメントの格納バッファは初期化されます
        /// </summary>
        /// <param name="Member">追加するメンバー情報</param>
        /// <param name="MemberList">追加先のリスト</param>
        /// <param name="xmlComment">xmlコメントの格納バッファ</param>
        private static void AddMember(MemberModel Member, ref List<MemberModel> MemberList, ref StringBuilder xmlComment)
        {
            Member.XmlComment = xmlComment.ToString();
            xmlComment.Clear();
            MemberList.Add(Member);
        }

        /// <summary>
        /// 修飾子のリストから列挙型へ変換する
        /// </summary>
        /// <param name="modifiers">修飾子のリスト</param>
        /// <param name="defAccess">変換不可の場合のアクセス修飾子の種類</param>
        /// <returns>アクセス修飾子</returns>
        private static Accesibility ParseAccessEnum(List<string> modifiers, Accesibility defAccess)
        {
            Accesibility Access;

            if (modifiers.Contains("protected") && modifiers.Contains("internal")) Access = Accesibility.ProtectedInternal;
            else if (modifiers.Contains("public")) Access = Accesibility.Public;
            else if (modifiers.Contains("private")) Access = Accesibility.Private;
            else if (modifiers.Contains("protected")) Access = Accesibility.Protected;
            else Access = defAccess;

            return Access;
        }

        /// <summary>
        /// メンバー情報からクラス等の名前空間より階層が下の情報を初期化する
        /// </summary>
        /// <param name="member">メンバー情報</param>
        private static void InitTypeInfo(ref MemberModel member)
        {
            member.Type = TypeUnderNamespace.Unknown;
            member.TypeAcces = Accesibility.Unknown;
            member.TypeName = "";

            InitUnderTypeInfo(ref member);
        }

        /// <summary>
        /// メンバー情報からクラスや構造体等の名前空間より2階層以下の情報を初期化する
        /// </summary>
        /// <param name="member">メンバー情報</param>
        private static void InitUnderTypeInfo(ref MemberModel member)
        {
            member.MemberType = TypeUnderClass.Unknown;
            member.TypeAcces = Accesibility.Unknown;
            member.MemberName = "";
            member.RetType = "";

            InitNestMember(ref member);
        }

        /// <summary>
        /// メンバー情報からネスト情報を初期化する
        /// </summary>
        /// <param name="member">メンバー情報</param>
        private static void InitNestMember(ref MemberModel member)
        {
            member.NestMemberName = "";
        }

        /// <summary>
        /// クラスや構造体用の正規表現インスタンスを作成
        /// </summary>
        /// <returns>正規表現インスタンス</returns>
        private static Regex BuildTypeRegex()
        {
            // 全修飾子を1つにまとめる
            var allModifiersPattern = @"(?:(?<modifier>public|protected|internal|private|static|readonly|sealed|virtual|abstract|async|extern|partial)\s+)*";
            // クラス、構造体、インターフェース、列挙型
            var typePattern = @"(class|struct|enum|interface)\s+";
            // 名前
            var namePattern = @"([a-zA-Z0-9_]+)";
            // 最終的な正規表現
            var regexPattern = $@"^\s*{allModifiersPattern}{typePattern}{namePattern}";
            return new Regex(regexPattern);
        }

        /// <summary>
        /// メソッド用の正規表現インスタンスを作成
        /// </summary>
        /// <returns>正規表現インスタンス</returns>
        private static Regex BuildMethodRegex()
        {
            var modifiersPattern = @"(?:(?<modifier>public|protected|internal|private|static|sealed|virtual|override|abstract|async|extern)\s+)*";
            var typePattern = @"(?<type>[a-zA-Z0-9_<>,\[\]\s]+)\s+";
            var methodNamePattern = @"(?<name>[a-zA-Z0-9_]+)\s*";
            var parameterPattern = @"\((?<params>[^)]*)\)\s*;?";
            var whitespace = @"\s*";

            var methodPattern = $"^{whitespace}{modifiersPattern}{typePattern}{methodNamePattern}{parameterPattern}";
            return new Regex(methodPattern);
        }

        /// <summary>
        /// フィールド変数用の正規表現インスタンスを作成
        /// </summary>
        /// <returns>正規表現インスタンス</returns>
        private static Regex BuildFieldRegex()
        {
            var modifiersPattern = @"(?:(?<modifier>public|protected|internal|private|static|sealed|virtual|override|abstract|async|extern|readonly|const)\s+)*";
            var typePattern = @"(?<type>[a-zA-Z0-9_<>,\[\]\s]+)\s+";
            var fieldNamePattern = @"(?<name>[a-zA-Z0-9_]+)";
            var initializerPattern = @"(?:\s*=\s*[^;]+)?";
            var whitespace = @"\s*";

            var fieldPattern = $"^{whitespace}{modifiersPattern}{typePattern}{fieldNamePattern}{initializerPattern};";
            return new Regex(fieldPattern);
        }
    }
}
