namespace GasSafari.Online
{
    public static class OnlineRoomCode
    {
        public const int Length = 6;

        public static string Normalize(string value)
        {
            string code = value?.Trim();
            if (code?.Length != Length)
                return null;

            foreach (char character in code)
            {
                bool letter = (character >= 'A' && character <= 'Z') || (character >= 'a' && character <= 'z');
                if (!letter && !(character >= '0' && character <= '9'))
                    return null;
            }

            return code.ToUpperInvariant();
        }
    }
}
