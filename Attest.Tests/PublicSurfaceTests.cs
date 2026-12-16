using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Xunit;

namespace Attest.Tests
{
    /// <summary>
    /// The public surface of the two shipped packages (Attest, Attest.DataAnnotations): every exported type
    /// and its public members, held in public-api.txt. A change fails here on purpose. Regenerate the file with
    /// ATTEST_UPDATE_SURFACE=1 in the same commit and bump the version by the rule: an addition is a minor,
    /// a removal or a changed signature is a major.
    /// </summary>
    public class PublicSurfaceTests
    {
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private static IEnumerable<string> Describe(Assembly assembly)
        {
            var name = assembly.GetName().Name;
            foreach (var type in assembly.GetExportedTypes().OrderBy(t => t.FullName, StringComparer.Ordinal))
            {
                yield return $"{name}: {type.FullName}";
                foreach (var m in type.GetMembers(Members).Select(m => m.ToString()).OrderBy(s => s, StringComparer.Ordinal))
                {
                    yield return $"  {m}";
                }
            }
        }

        [Fact]
        public void The_exported_types_and_members_of_both_packages_match_public_api_txt()
        {
            var actual = new[] { typeof(Identifiers).Assembly, typeof(DataAnnotations.IdentifierAttribute).Assembly }
                .SelectMany(Describe).ToArray();
            var file = Path.Combine(AppContext.BaseDirectory, "public-api.txt");
            var source = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "public-api.txt"));
            if (Environment.GetEnvironmentVariable("ATTEST_UPDATE_SURFACE") == "1")
            {
                File.WriteAllLines(source, actual);
            }
            else
            {
                var expected = File.ReadAllLines(file);
                Assert.True(expected.SequenceEqual(actual),
                    "The public surface changed: " + string.Join(" | ", actual.Except(expected).Take(5).Select(l => "+" + l.Trim()))
                    + " " + string.Join(" | ", expected.Except(actual).Take(5).Select(l => "-" + l.Trim()))
                    + ". If intended, run with ATTEST_UPDATE_SURFACE=1, commit public-api.txt and bump the version by the rule.");
            }
        }
    }
}
