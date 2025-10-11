using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;

namespace TestSample
{
    /// <summary>
    /// テスト用クラス1
    /// </summary>
    public class Class1
    {
        /// <summary>公開フィールド1</summary>
        public double a;
        /// <summary>公開フィールド2</summary>
        public double b;

        /// <summary>
        /// 公開メソッド1
        /// </summary>
        /// <param name="a">引数1</param>
        /// <param name="b">引数2</param>
        /// <returns>戻り値</returns>
        static public bool Method1(double a, double b)
        {
            return false;
        }

        /// <summary>
        /// 公開メソッド2
        /// </summary>
        /// <returns>戻り値</returns>
        public static string Method2()
        {
            return "test";
        }

        /// <summary>
        /// 非公開メソッド3
        /// </summary>
        /// <param name="s">引数</param>
        /// <returns>戻り値</returns>
        private double Method3(string s)
        {
            return 0;
        }

        /// <summary>
        /// Test用enum(クラス内)
        /// </summary>
        public enum Test
        {
            /// <summary>1つ目(クラス内)</summary>
            enum1,
            /// <summary>2つ目(クラス内)</summary>
            enum2
        }

        /// <summary>
        /// テスト用構造体
        /// </summary>
        public struct TestStr
        {
            /// <summary>構造体メンバー1</summary>
            public double a;
            /// <summary>構造体メンバー2</summary>
            public string s;
        }
    }

    /// <summary>テスト用enum外部</summary>
    public enum Test1Ext
    {
        /// <summary>1つ目(外部)</summary>
        enum1,
        /// <summary>2つ目(外部)</summary>
        enum2
    }

    /// <summary>テスト用構造体(クラス外部)</summary>
    public struct TestStrExt
    {
        /// <summary>クラス外部メンバー1</summary>
        public double b;
        /// <summary>クラス外部メンバー2</summary>
        public string str;
    }
}
