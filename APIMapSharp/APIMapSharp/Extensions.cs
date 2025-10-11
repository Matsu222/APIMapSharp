using System;
using System.ComponentModel;
using System.Reflection;

namespace APIMapSharp
{
    /// <summary>
    /// 各種拡張メソッドクラス
    /// </summary>
    internal class Extensions
    {
        /// <summary>
        /// コンストラクタ
        /// </summary>
        internal Extensions()
        {
        }

        /// <summary>
        /// enumのDescription属性を文字列で取得します
        /// </summary>
        /// <param name="value">任意のenumの値</param>
        /// <returns>対応するDescription文字列</returns>
        static internal string ToDescriptionString(Enum value)
        {
            FieldInfo fi = value.GetType().GetField(value.ToString());
            if (fi?.GetCustomAttribute<DescriptionAttribute>() is DescriptionAttribute attr)
            {
                return attr.Description;
            }

            return value.ToString();
        }

    }
}
