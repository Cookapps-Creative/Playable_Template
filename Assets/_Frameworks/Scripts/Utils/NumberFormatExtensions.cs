using System;
using UnityEngine;

namespace Utils
{
    /// <summary>
    /// 전투 스탯 숫자 축약 표기
    /// 1,000 부터 유효숫자 3자리 내림 - 999 / 1.50K / 26.9K / 132K ...
    /// </summary>
    public static class NumberFormatExtensions
    {
        private const double UNIT_THRESHOLD = 1000.0;
        private static readonly string[] SUFFIXES = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };
        
        public static string ToUnitString(this int value) => Format(value);
        
        private static string Format(double value)
        {
            if (value == 0.0) return "0";
            bool isNegative = value < 0.0;
            string body = FormatPositive(isNegative ? -value : value);
            return isNegative ? "-" + body : body;
        }

        private static string FormatPositive(double abs)
        {
            if (abs < UNIT_THRESHOLD)
                return ((long)Math.Floor(abs)).ToString();

            int tier = 0;
            double divisor = 1.0;
            while (abs >= divisor * 1000.0 && tier < SUFFIXES.Length - 1)
            {
                divisor *= 1000.0;
                tier++;
            }
            
            double display = abs / divisor;
            int decimals = display < 10.0 ? 2 : display < 100.0 ? 1 : 0;
            double scale = Math.Pow(10, decimals);
            double floored = Math.Floor(display * scale + 1e-9) / scale;
            return floored.ToString("F" + decimals) + SUFFIXES[tier];
        }
    }
}


