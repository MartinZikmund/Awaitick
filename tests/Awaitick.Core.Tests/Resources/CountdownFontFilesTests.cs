using System.Text;
using System.Text.RegularExpressions;
using Awaitick.Core.Models.Display;
using SkiaSharp;

namespace Awaitick.Core.Tests.Resources;

[TestClass]
public partial class CountdownFontFilesTests
{
	private const string Digits = "0123456789";
	private const string CzechLetters = "ěščřžýáíéúůďťňóĚŠČŘŽÝÁÍÉÚŮĎŤŇÓ";
	private const string Punctuation = "'!?×";

	private static string FontsFolder => Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts");

	public static IEnumerable<string> FontFiles =>
		Directory.GetFiles(FontsFolder, "*.ttf").Select(Path.GetFileName)!;

	[TestMethod]
	[DynamicData(nameof(FontFiles))]
	public void EveryFontHasDigitsAndCzechLetters(string file)
	{
		using var typeface = SKTypeface.FromFile(Path.Combine(FontsFolder, file));
		Assert.IsNotNull(typeface, file);

		var missing = (Digits + CzechLetters + Punctuation)
			.Where(c => typeface.GetGlyphs(c.ToString())[0] == 0)
			.ToList();

		Assert.IsEmpty(missing, $"{file} has no glyph for: {string.Concat(missing)}");
	}

	[TestMethod]
	[DynamicData(nameof(FontFiles))]
	public void EveryFontHasItsLicence(string file)
	{
		var family = file.Split('-')[0];
		var licence = Path.Combine(FontsFolder, "Licenses", $"{family}-OFL.txt");

		Assert.IsTrue(File.Exists(licence), $"{file} needs {licence}");
		StringAssert.Contains(File.ReadAllText(licence), "SIL OPEN FONT LICENSE Version 1.1", StringComparison.OrdinalIgnoreCase);
	}

	[TestMethod]
	[DynamicData(nameof(FontFiles))]
	public void EveryFontIsNamedInTheCreditsList(string file) =>
		StringAssert.Contains(File.ReadAllText(Path.Combine(FontsFolder, "Licenses", "README.md")), file);

	[TestMethod]
	[DynamicData(nameof(FontFiles))]
	public void EveryFontIsAStaticFont(string file) =>
		Assert.IsFalse(TableNames(Path.Combine(FontsFolder, file)).Contains("fvar"), $"{file} is a variable font");

	[TestMethod]
	[DynamicData(nameof(FontFiles))]
	public void ReservedFontNamesAreOnlyUsedByUnchangedFonts(string file)
	{
		var licence = File.ReadAllText(Path.Combine(FontsFolder, "Licenses", $"{file.Split('-')[0]}-OFL.txt"));
		var reserved = ReservedName().Matches(licence).Select(m => m.Groups["name"].Value);
		var usesIt = FamilyNames(Path.Combine(FontsFolder, file)).Intersect(reserved).Any();
		var row = File.ReadAllLines(Path.Combine(FontsFolder, "Licenses", "README.md")).FirstOrDefault(l => l.Contains(file));

		Assert.IsTrue(!usesIt || (row?.Contains("Unchanged", StringComparison.Ordinal) ?? false), $"{file} uses a Reserved Font Name but is not marked Unchanged");
	}

	[TestMethod]
	public void EveryCountdownFontPointsToARealFileAndFamily()
	{
		var source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Sources", "CountdownFonts.cs"));
		var paths = PathPattern().Matches(source);

		Assert.HasCount(Enum.GetValues<CountdownFont>().Length, paths);
		foreach (Match path in paths)
		{
			var file = path.Groups["file"].Value;
			var families = FamilyNames(Path.Combine(FontsFolder, file));
			CollectionAssert.Contains(families, path.Groups["family"].Value, $"{file} is named {string.Join(" / ", families)}");
		}
	}

	[TestMethod]
	public void FontPathsDoNotCarryTheProjectFolder() =>
		Assert.DoesNotContain("ms-appx:///Awaitick/", File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Sources", "CountdownFonts.cs")));

	[GeneratedRegex(@"Reserved Font Name ""(?<name>[^""]+)""")]
	private static partial Regex ReservedName();

	[GeneratedRegex(@"ms-appx:///Assets/Fonts/(?<file>[^#""]+)#(?<family>[^""]+)""")]
	private static partial Regex PathPattern();

	private static List<string> TableNames(string path)
	{
		var data = File.ReadAllBytes(path);
		var count = ReadUInt16(data, 4);
		return Enumerable.Range(0, count)
			.Select(i => Encoding.ASCII.GetString(data, 12 + i * 16, 4))
			.ToList();
	}

	// Family (1) and typographic family (16) of the Windows records in the name table.
	private static List<string> FamilyNames(string path)
	{
		var data = File.ReadAllBytes(path);
		var count = ReadUInt16(data, 4);
		for (var i = 0; i < count; i++)
		{
			var entry = 12 + i * 16;
			if (Encoding.ASCII.GetString(data, entry, 4) != "name")
			{
				continue;
			}

			var table = (int)ReadUInt32(data, entry + 8);
			var records = ReadUInt16(data, table + 2);
			var strings = table + ReadUInt16(data, table + 4);
			List<string> names = new();
			for (var r = 0; r < records; r++)
			{
				var record = table + 6 + r * 12;
				var nameId = ReadUInt16(data, record + 6);
				if (ReadUInt16(data, record) == 3 && (nameId == 1 || nameId == 16))
				{
					names.Add(Encoding.BigEndianUnicode.GetString(data, strings + ReadUInt16(data, record + 10), ReadUInt16(data, record + 8)));
				}
			}

			return names;
		}

		throw new InvalidDataException($"{path} has no name table");
	}

	private static int ReadUInt16(byte[] data, int offset) => (data[offset] << 8) | data[offset + 1];

	private static uint ReadUInt32(byte[] data, int offset) =>
		((uint)data[offset] << 24) | ((uint)data[offset + 1] << 16) | ((uint)data[offset + 2] << 8) | data[offset + 3];
}
