using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Reporting.NETCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.ReportViewer.Chart.Rdl.Tests
{
	[TestClass]
	public class PortableDrawingDependencyTests
	{
		private static readonly string[] ForbiddenPatterns =
		{
			@"PackageReference\s+Include\s*=\s*""System\.Drawing\.Common""",
			@"<dependency\s+id\s*=\s*""System\.Drawing\.Common""",
			@"using\s+System\.Drawing\.Common\s*;",
			@"PackageReference\s+Include\s*=\s*""System\.Private\.Windows\.GdiPlus""",
			@"PackageReference\s+Include\s*=\s*""System\.Private\.Windows\.Core"""
		};

		private static string FindRepositoryRoot()
		{
			DirectoryInfo directory = new DirectoryInfo(AppContext.BaseDirectory);
			while (directory != null)
			{
				if (File.Exists(Path.Combine(directory.FullName, "RdlCore.sln")))
				{
					return directory.FullName;
				}
				directory = directory.Parent;
			}
			return null;
		}

		[TestMethod]
		public void RepositorySource_DoesNotDeclareSystemDrawingCommonDependency()
		{
			string root = FindRepositoryRoot();
			Assert.IsNotNull(root, "RdlCore.sln not found above test output directory.");

			List<string> errors = new List<string>();
			IEnumerable<string> projectFiles = Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
				.Where(path => path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".targets", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
				.Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) && !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase));

			foreach (string path in projectFiles)
			{
				string text = File.ReadAllText(path);
				foreach (string pattern in ForbiddenPatterns)
				{
					if (Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
					{
						errors.Add($"{Path.GetRelativePath(root, path)} matches {pattern}");
					}
				}
			}

			Assert.IsTrue(errors.Count == 0, string.Join(Environment.NewLine, errors));
		}

		[TestMethod]
		public void BuiltAssemblies_DoNotReferenceSystemDrawingCommon()
		{
			string[] forbidden = { "System.Drawing.Common", "System.Private.Windows.GdiPlus", "System.Private.Windows.Core" };
			List<Assembly> assemblies = new List<Assembly> { typeof(LocalReport).Assembly };
			foreach (string assemblyName in new[] { "Microsoft.ReportViewer.Common", "Microsoft.ReportViewer.DataVisualization" })
			{
				try
				{
					assemblies.Add(Assembly.Load(assemblyName));
				}
				catch (FileNotFoundException)
				{
				}
			}
			foreach (Assembly assembly in assemblies)
			{
				string[] references = assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();
				foreach (string name in forbidden)
				{
					Assert.IsFalse(references.Contains(name, StringComparer.OrdinalIgnoreCase), $"{assembly.GetName().Name} references {name}.");
				}
			}
		}
	}
}
