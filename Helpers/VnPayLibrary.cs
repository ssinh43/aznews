using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace aznews.Helpers
{
    public class VnPayLibrary
    {
        private readonly SortedList<string, string> _requestData = new(new VnPayCompare());
        private readonly SortedList<string, string> _responseData = new(new VnPayCompare());

        public void AddRequestData(string key, string? value)
        {
            if (!string.IsNullOrEmpty(value)) _requestData[key] = value;
        }

        public void AddResponseData(string key, string? value)
        {
            if (!string.IsNullOrEmpty(value)) _responseData[key] = value;
        }

        public string GetResponseData(string key) =>
            _responseData.TryGetValue(key, out var v) ? v : string.Empty;

        public string CreateRequestUrl(string baseUrl, string hashSecret)
        {
            var data = new StringBuilder();
            foreach (var kv in _requestData)
            {
                data.Append(WebUtility.UrlEncode(kv.Key) + "=" + WebUtility.UrlEncode(kv.Value) + "&");
            }
            string query = data.ToString();
            string signData = query.Length > 0 ? query.Remove(query.Length - 1, 1) : query;
            string secureHash = HmacSHA512(hashSecret, signData);
            return baseUrl + "?" + query + "vnp_SecureHash=" + secureHash;
        }

        public bool ValidateSignature(string inputHash, string secretKey)
        {
            string rawData = BuildResponseRawData();
            string myHash = HmacSHA512(secretKey, rawData);
            return myHash.Equals(inputHash, StringComparison.InvariantCultureIgnoreCase);
        }

        private string BuildResponseRawData()
        {
            var data = new StringBuilder();
            foreach (var kv in _responseData)
            {
                if (kv.Key == "vnp_SecureHash" || kv.Key == "vnp_SecureHashType") continue;
                data.Append(WebUtility.UrlEncode(kv.Key) + "=" + WebUtility.UrlEncode(kv.Value) + "&");
            }
            if (data.Length > 0) data.Remove(data.Length - 1, 1);
            return data.ToString();
        }

        public static string HmacSHA512(string key, string inputData)
        {
            var hash = new StringBuilder();
            byte[] keyBytes = Encoding.UTF8.GetBytes(key);
            byte[] inputBytes = Encoding.UTF8.GetBytes(inputData);
            using (var hmac = new HMACSHA512(keyBytes))
            {
                foreach (byte b in hmac.ComputeHash(inputBytes))
                    hash.Append(b.ToString("x2"));
            }
            return hash.ToString();
        }

        public static string GetIpAddress(HttpContext context)
        {
            var ip = context.Connection.RemoteIpAddress;
            if (ip == null || IPAddress.IsLoopback(ip)) return "127.0.0.1";
            if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
            return ip.ToString();
        }
    }

    public class VnPayCompare : IComparer<string>
    {
        public int Compare(string? x, string? y)
        {
            if (x == y) return 0;
            if (x == null) return -1;
            if (y == null) return 1;
            return CompareInfo.GetCompareInfo("en-US").Compare(x, y, CompareOptions.Ordinal);
        }
    }
}