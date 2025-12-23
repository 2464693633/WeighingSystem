using System;
using System.Text;
using System.Text.RegularExpressions;

namespace WeighingSystem.Services
{
    public class WeightParser
    {
        public static double? ParseWeight(string data)
        {
            if (string.IsNullOrWhiteSpace(data))
                return null;

            StringBuilder cleanData = new StringBuilder();
            foreach (char c in data)
            {
                if (char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '+' || c == ' ')
                {
                    cleanData.Append(c);
                }
            }

            string cleaned = cleanData.ToString();
            var matches = Regex.Matches(cleaned, @"([+-]?\d+\.\d+)|([+-]?\d+)");
            
            double? bestMatch = null;
            int maxLength = 0;
            
            foreach (Match match in matches)
            {
                string numberStr = match.Value.Trim();
                
                if (double.TryParse(numberStr, System.Globalization.NumberStyles.Float, 
                    System.Globalization.CultureInfo.InvariantCulture, out double weight))
                {
                    if (numberStr.Contains(".") || numberStr.Length > maxLength)
                    {
                        bestMatch = weight;
                        maxLength = numberStr.Length;
                    }
                }
            }

            return bestMatch;
        }

    }
}

