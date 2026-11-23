
using System;
using System.Security.Cryptography;

namespace SADAssignment.Services
{
    public class AttendanceCodeService
    {
        private const int CodeValiditySeconds = 30;

        // Generate a unique secret for a teaching session.
        public string GenerateSecret()
        {
            byte[] secret = RandomNumberGenerator.GetBytes(32);

            return Convert.ToBase64String(secret);
        }

        // Generate the current six-digit attendance code.
        public string GenerateCode(string secret)
        {
            long timeStep =
                DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                / CodeValiditySeconds;

            return GenerateCodeForTimeStep(secret, timeStep);
        }

        // Check whether the student's code is valid.
        public bool ValidateCode(string secret, string enteredCode)
        {
            if (string.IsNullOrWhiteSpace(secret) ||
                string.IsNullOrWhiteSpace(enteredCode))
            {
                return false;
            }

            enteredCode = enteredCode.Trim();

            if (enteredCode.Length != 6 ||
                !enteredCode.All(char.IsAsciiDigit))
            {
                return false;
            }

            long timeStep =
                DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                / CodeValiditySeconds;

            string expectedCode =
                GenerateCodeForTimeStep(secret, timeStep);

            return CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.ASCII.GetBytes(expectedCode),
                System.Text.Encoding.ASCII.GetBytes(enteredCode));
        }

        private string GenerateCodeForTimeStep(
            string secret,
            long timeStep)
        {
            byte[] key = Convert.FromBase64String(secret);

            byte[] counter = BitConverter.GetBytes(timeStep);

            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(counter);
            }

            using var hmac = new HMACSHA256(key);

            byte[] hash = hmac.ComputeHash(counter);

            int offset = hash[^1] & 0x0F;

            uint binaryCode =
                ((uint)(hash[offset] & 0x7F) << 24) |
                ((uint)hash[offset + 1] << 16) |
                ((uint)hash[offset + 2] << 8) |
                hash[offset + 3];

            uint code = binaryCode % 1_000_000;

            return code.ToString("D6");
        }
    }
}
