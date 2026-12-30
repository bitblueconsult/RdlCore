using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using Microsoft.Reporting.NETCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RdlCore.Chart.PackageTests
{
	[TestClass]
	public class DependencyTests
	{
		private static readonly string[] ForbiddenAssemblies = { "System.Drawing.Common", "System.Private.Windows.GdiPlus", "System.Private.Windows.Core" };

		[TestMethod]
		public void PackagedAssembly_DoesNotReferenceSystemDrawingCommon()
		{
			Assembly assembly = typeof(LocalReport).Assembly;
			string[] referenced = assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();
			foreach (string forbidden in ForbiddenAssemblies)
			{
				Assert.IsFalse(referenced.Contains(forbidden, StringComparer.OrdinalIgnoreCase), $"Merged assembly still references {forbidden}.");
				Assert.IsFalse(AppDomain.CurrentDomain.GetAssemblies().Any(a => string.Equals(a.GetName().Name, forbidden, StringComparison.OrdinalIgnoreCase)), $"{forbidden} is loaded in the test process.");
			}

			string baseDirectory = AppContext.BaseDirectory;
			Assert.IsFalse(File.Exists(Path.Combine(baseDirectory, "System.Drawing.Common.dll")), "System.Drawing.Common.dll must not be copied to package output.");
			foreach (string depsFile in Directory.GetFiles(baseDirectory, "*.deps.json"))
			{
				string deps = File.ReadAllText(depsFile);
				Assert.IsFalse(deps.Contains("System.Drawing.Common", StringComparison.Ordinal), $"{Path.GetFileName(depsFile)} declares a System.Drawing.Common dependency.");
				Assert.IsFalse(deps.Contains("System.Private.Windows.GdiPlus", StringComparison.Ordinal), $"{Path.GetFileName(depsFile)} declares a System.Private.Windows.GdiPlus dependency.");
			}
		}

		[TestMethod]
		public void PackedNuGetPackage_DoesNotDeclareSystemDrawingCommon()
		{
			string packagesRoot = Environment.GetEnvironmentVariable("NUGET_PACKAGES");
			if (string.IsNullOrEmpty(packagesRoot))
			{
				packagesRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
			}
			string packageVersion = typeof(LocalReport).Assembly.GetName().Version.ToString(3);
			string nupkgPath = Path.Combine(packagesRoot, "cai.rdlcore", packageVersion, "cai.rdlcore." + packageVersion + ".nupkg");
			Assert.IsTrue(File.Exists(nupkgPath), $"Expected restored package at {nupkgPath}.");

			using ZipArchive archive = ZipFile.OpenRead(nupkgPath);
			ZipArchiveEntry nuspec = archive.Entries.FirstOrDefault(e => e.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase));
			Assert.IsNotNull(nuspec, "Package nuspec not found.");
			using StreamReader reader = new StreamReader(nuspec.Open());
			string nuspecText = reader.ReadToEnd();
			Assert.IsFalse(nuspecText.Contains("System.Drawing.Common", StringComparison.Ordinal), "Package nuspec still declares System.Drawing.Common.");
			Assert.IsFalse(nuspecText.Contains("System.Private.Windows.GdiPlus", StringComparison.Ordinal), "Package nuspec still declares System.Private.Windows.GdiPlus.");

			foreach (ZipArchiveEntry entry in archive.Entries)
			{
				string name = entry.FullName;
				Assert.IsFalse(name.Contains("System.Drawing.Common.dll", StringComparison.OrdinalIgnoreCase), $"Package contains {name}.");
				Assert.IsFalse(name.Contains("System.Private.Windows.GdiPlus.dll", StringComparison.OrdinalIgnoreCase), $"Package contains {name}.");
				Assert.IsFalse(name.Contains("System.Private.Windows.Core.dll", StringComparison.OrdinalIgnoreCase), $"Package contains {name}.");
			}
		}
	}
}
