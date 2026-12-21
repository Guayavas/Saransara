using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace HablaConmigo.Caregiver
{
    public static class ParentalSecurity
    {
        private const int PinLength = 4;
        private const int SaltByteLength = 16;

        public static bool IsValidPin(string pin)
        {
            if (string.IsNullOrEmpty(pin) || pin.Length != PinLength)
            {
                return false;
            }

            for (int i = 0; i < pin.Length; i++)
            {
                if (pin[i] < '0' || pin[i] > '9')
                {
                    return false;
                }
            }

            return true;
        }

        public static string NormalizeAnswer(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }

            string decomposed = raw.Trim().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            bool lastWasSpace = false;

            for (int i = 0; i < decomposed.Length; i++)
            {
                char c = decomposed[i];
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                if (char.IsWhiteSpace(c))
                {
                    if (!lastWasSpace)
                    {
                        sb.Append(' ');
                        lastWasSpace = true;
                    }
                    continue;
                }

                sb.Append(char.ToLowerInvariant(c));
                lastWasSpace = false;
            }

            return sb.ToString().Trim();
        }

        public static string GenerateSalt()
        {
            var bytes = new byte[SaltByteLength];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            return ToLowerHex(bytes);
        }

        public static string ComputeHash(string salt, string value)
        {
            string input = $"{salt}:{value}";
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
                return ToLowerHex(hash);
            }
        }

        public static bool VerifyHash(string salt, string value, string expectedHash)
        {
            if (string.IsNullOrEmpty(expectedHash) || value == null)
            {
                return false;
            }

            string actual = ComputeHash(salt ?? string.Empty, value);
            if (actual.Length != expectedHash.Length)
            {
                return false;
            }

            int diff = 0;
            for (int i = 0; i < actual.Length; i++)
            {
                diff |= actual[i] ^ expectedHash[i];
            }

            return diff == 0;
        }

        private static string ToLowerHex(byte[] bytes)
        {
            var sb = new StringBuilder(bytes.Length * 2);
            for (int i = 0; i < bytes.Length; i++)
            {
                sb.Append(bytes[i].ToString("x2"));
            }
            return sb.ToString();
        }
    }
}
