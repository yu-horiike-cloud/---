using System;

namespace FsrpcDiagram.Utils
{
    public static class DateTimeUtilities
	{
		public static string GetCurrentDateTime()
		{
			return DateTime.Now.Ticks.ToString();
		}

		public static bool IsAAfterB(string strA, string strB)
		{
			long.TryParse(strA, out long a);
			long.TryParse(strB, out long b);

			return a > b;
		}		

        public static int AAfterB(string strA, string strB)
        {
            long.TryParse(strA, out long a);
            long.TryParse(strB, out long b);
            return a.CompareTo(b);
        }
	}
}
