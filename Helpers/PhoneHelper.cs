using System.Text.RegularExpressions;

namespace aznews.Helpers
{
    public static class PhoneHelper
    {
        public static string Normalize(string? phone)
        {
            var digits = Regex.Replace(phone ?? string.Empty, @"\D", "");
            if (digits.StartsWith("84") && digits.Length >= 11)
                digits = "0" + digits.Substring(2);
            return digits;
        }
    }
}