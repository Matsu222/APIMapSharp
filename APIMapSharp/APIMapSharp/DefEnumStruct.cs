using System;
using System.ComponentModel;

namespace APIMapSharp
{
    /// <summary>クラスやメソッド、フィールド等の情報格納構造体</summary>
    internal struct MemberModel
    {
        /// <summary>所属する名前空間の名称</summary>
        internal string NameSpace;
        /// <summary>名前空間直下の要素種類</summary>
        internal TypeUnderNamespace Type;
        /// <summary>名前空間直下の要素のアクセス修飾子</summary>
        internal Accesibility TypeAcces;
        /// <summary>名前空間直下の要素名</summary>
        internal string TypeName;
        /// <summary>クラスやインターフェース下の要素種類</summary>
        internal TypeUnderClass MemberType;
        /// <summary>クラスやインターフェース下の要素のアクセス修飾子</summary>
        internal Accesibility MemberAcces;
        /// <summary>メンバー名称</summary>
        internal string MemberName;
        /// <summary>ネストされたメンバー(クラス内の列挙型や構造体の内部)の要素種類</summary>
        internal TypeUnderClass NestMemberType;
        /// <summary>ネストされたメンバー(クラス内の列挙型や構造体の内部)のアクセス修飾子</summary>
        internal Accesibility NestMemberAcces;
        /// <summary>ネストされたメンバー(クラス内の列挙型や構造体の内部)の名称</summary>
        internal string NestMemberName;
        /// <summary>フィールド変数やメソッド戻り値の型名</summary>
        internal string RetType;
        /// <summary>xmlコメント</summary>
        internal string XmlComment;
    }

    /// <summary>アクセス修飾子の種類</summary>
    internal enum Accesibility
    {
        /// <summary>public</summary>
        [Description("public")]
        Public,
        /// <summary>internal</summary>
        [Description("internal")]
        Internal,
        /// <summary>protected</summary>
        [Description("protected")]
        Protected,
        /// <summary>protected internal</summary>
        [Description("protected internal")]
        ProtectedInternal,
        /// <summary>private</summary>
        [Description("private")]
        Private,
        /// <summary>未定義</summary>
        [Description("unknown")]
        Unknown
    }

    /// <summary>クラスや構造体等の名前空間直下に存在する要素タイプ</summary>
    internal enum TypeUnderNamespace
    {
        /// <summary>クラス</summary>
        [Description("class")]
        Class,
        /// <summary>インターフェンス</summary>
        [Description("interface")]
        Interface,
        /// <summary>列挙型</summary>
        [Description("enum")]
        Enum,
        /// <summary>構造体</summary>
        [Description("struct")]
        Struct,
        /// <summary>未定義</summary>
        [Description("unknown")]
        Unknown
    }

    /// <summary>クラスやインターフェースに所属している要素タイプ</summary>
    internal enum TypeUnderClass
    {
        /// <summary>フィールド</summary>
        [Description("field")]
        Field,
        /// <summary>メソッド</summary>
        [Description("method")]
        Method,
        /// <summary>列挙型</summary>
        [Description("enum")]
        Enum,
        /// <summary>構造体</summary>
        [Description("struct")]
        Struct,
        /// <summary>未定義</summary>
        [Description("unknon")]
        Unknown
    }
}
