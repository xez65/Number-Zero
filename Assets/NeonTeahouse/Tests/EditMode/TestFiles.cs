using System.IO;

namespace NeonTeahouse.Tests
{
    internal static class TestFiles
    {
        public static string Read(string projectRelativePath)
        {
            return File.ReadAllText(Path.GetFullPath(projectRelativePath));
        }
    }
}
