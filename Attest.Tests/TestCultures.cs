using System.Collections.Generic;
using System.Globalization;

namespace Attest.Tests
{
    internal static class TestCultures
    {
        /// <summary>
        /// The invariant baseline plus the cultures where 'i' folds to something other than 'I'.
        /// The devbox has no ICU and runs .NET in invariant globalization mode, where only the
        /// invariant culture exists and constructing tr-TR throws; CI ships ICU and runs all three.
        /// </summary>
        internal static readonly CultureInfo[] ForSweeps = ForThisRuntime();

        private static CultureInfo[] ForThisRuntime()
        {
            var cultures = new List<CultureInfo> { CultureInfo.InvariantCulture };
            foreach (string name in new[] { "tr-TR", "az-AZ" })
            {
                try
                {
                    cultures.Add(new CultureInfo(name));
                }
                catch (CultureNotFoundException)
                {
                    // Invariant globalization mode: only the invariant culture exists here.
                }
            }
            return cultures.ToArray();
        }
    }
}
