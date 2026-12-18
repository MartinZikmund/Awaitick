namespace Awaitick.Core.Tests.Credits;

[TestClass]
public class CreditsTests
{
	private static string Assets => Path.Combine(AppContext.BaseDirectory, "Assets");

	[TestMethod]
	public void EveryBundledFontHasACreditWithItsLicence()
	{
		var files = Directory.GetFiles(Path.Combine(Assets, "Fonts"), "*.ttf").Select(Path.GetFileName).ToArray();
		Assert.IsNotEmpty(files);

		foreach (var file in files)
		{
			var credit = Models.Credits.Credits.Fonts.SingleOrDefault(f => f.FileName == file);
			Assert.IsNotNull(credit, $"No credit for {file}");
			Assert.IsFalse(string.IsNullOrWhiteSpace(credit.Authors), file);

			var licence = File.ReadAllText(Path.Combine(Assets, "Fonts", "Licenses", credit.LicenceFile));
			StringAssert.Contains(licence, "SIL OPEN FONT LICENSE", StringComparison.OrdinalIgnoreCase);
		}
	}

	[TestMethod]
	public void NoFontCreditPointsAtAMissingFile()
	{
		foreach (var credit in Models.Credits.Credits.Fonts)
		{
			Assert.IsTrue(File.Exists(Path.Combine(Assets, "Fonts", credit.FileName)), credit.FileName);
			Assert.IsTrue(File.Exists(Path.Combine(Assets, "Fonts", "Licenses", credit.LicenceFile)), credit.LicenceFile);
		}
	}

	[TestMethod]
	public void EveryBuiltInPhotoHasACredit()
	{
		var files = Directory.GetFiles(Path.Combine(Assets, "EventBackgrounds"), "*.jpg").Select(Path.GetFileName).ToArray();
		Assert.IsNotEmpty(files);

		foreach (var file in files)
		{
			Assert.IsTrue(Models.Credits.Credits.Photos.Any(p => p.FileName == file), $"No credit for {file}");
		}
	}

	[TestMethod]
	public void NoPhotoIsCreditedTwiceOrForAMissingFile()
	{
		var names = Models.Credits.Credits.Photos.Select(p => p.FileName).ToArray();

		Assert.HasCount(names.Distinct().Count(), names);
		foreach (var name in names)
		{
			Assert.IsTrue(File.Exists(Path.Combine(Assets, "EventBackgrounds", name)), name);
		}
	}

	[TestMethod]
	public void EveryLineOfTheAttributionsFileIsInTheCredits()
	{
		var lines = File.ReadAllLines(Path.Combine(Assets, "EventBackgrounds", "Attributions.txt"))
			.Select(l => l.Trim('﻿', ' '))
			.Where(l => l.Length > 0)
			.ToArray();
		Assert.IsNotEmpty(lines);

		foreach (var line in lines)
		{
			var parts = line.Split(" - ", 2);
			var credit = Models.Credits.Credits.Photos.SingleOrDefault(p => p.FileName == parts[0]);
			Assert.IsNotNull(credit, line);
			Assert.AreEqual(parts[1], credit.Source, line);
		}
	}

	[TestMethod]
	public void APhotoWithoutARecordedSourceIsNotGivenAMadeUpOne()
	{
		var attributed = File.ReadAllLines(Path.Combine(Assets, "EventBackgrounds", "Attributions.txt"))
			.Select(l => l.Trim('﻿', ' ').Split(" - ")[0])
			.ToHashSet();

		foreach (var credit in Models.Credits.Credits.Photos.Where(p => !attributed.Contains(p.FileName)))
		{
			Assert.IsNull(credit.Source, credit.FileName);
		}
	}
}
