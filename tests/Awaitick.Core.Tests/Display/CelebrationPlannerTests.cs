using Awaitick.Core.Models.Display;
using Awaitick.Core.Services.Display;
using Microsoft.UI;
using Windows.UI;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class CelebrationPlannerTests
{
	private static readonly Color[] Palette =
	[
		Color.FromArgb(0xFF, 0xF8, 0xD6, 0x05),
		Color.FromArgb(0xFF, 0x28, 0xAF, 0xEA),
		Color.FromArgb(0xFF, 0xFF, 0x5D, 0x8F),
		Colors.White,
		Color.FromArgb(0xFF, 0x7B, 0xE4, 0x95),
	];

	private static IReadOnlyList<CelebrationPiece> Plan(CelebrationEffect effect, double width = 1366, double height = 768, int seed = 7) =>
		CelebrationPlanner.Plan(effect, width, height, seed);

	private static string Describe(CelebrationPiece piece) =>
		$"{piece.Shape} {piece.Width:F2}x{piece.Height:F2} {piece.Color} {piece.Delay.TotalMilliseconds:F0}+{piece.Duration.TotalMilliseconds:F0} "
		+ string.Join(";", piece.Path.Select(point => $"{point.Progress:F3},{point.X:F1},{point.Y:F1}"));

	[TestMethod]
	public void NothingPlansNoShapes() => Assert.AreEqual(0, Plan(CelebrationEffect.None).Count);

	[TestMethod]
	public void NoRoomPlansNoShapes()
	{
		Assert.AreEqual(0, Plan(CelebrationEffect.Confetti, width: 0).Count);
		Assert.AreEqual(0, Plan(CelebrationEffect.Snow, height: 0).Count);
	}

	[TestMethod]
	[DataRow(CelebrationEffect.Confetti)]
	[DataRow(CelebrationEffect.Fireworks)]
	[DataRow(CelebrationEffect.Snow)]
	public void EveryEffectUsesTheWholePool(CelebrationEffect effect) =>
		Assert.AreEqual(CelebrationPlanner.PoolSize, Plan(effect).Count);

	[TestMethod]
	[DataRow(CelebrationEffect.Confetti, 1366, 768)]
	[DataRow(CelebrationEffect.Confetti, 360, 640)]
	[DataRow(CelebrationEffect.Fireworks, 1366, 768)]
	[DataRow(CelebrationEffect.Fireworks, 844, 390)]
	[DataRow(CelebrationEffect.Snow, 3440, 1440)]
	[DataRow(CelebrationEffect.Snow, 390, 844)]
	public void ItLastsAboutTenSecondsAndNoLonger(CelebrationEffect effect, double width, double height)
	{
		var ends = Plan(effect, width, height).Select(piece => piece.Delay + piece.Duration).ToList();

		Assert.IsTrue(ends.All(end => end <= CelebrationPlanner.Length), $"Longest: {ends.Max()}");
		Assert.IsTrue(ends.Max() >= TimeSpan.FromSeconds(8), $"Longest: {ends.Max()}");
		Assert.AreEqual(TimeSpan.FromSeconds(10), CelebrationPlanner.Length);
	}

	[TestMethod]
	[DataRow(CelebrationEffect.Confetti)]
	[DataRow(CelebrationEffect.Fireworks)]
	[DataRow(CelebrationEffect.Snow)]
	public void SomethingShowsAtOnce(CelebrationEffect effect) =>
		Assert.IsTrue(Plan(effect).Count(piece => piece.Delay < TimeSpan.FromSeconds(0.5)) >= 5);

	[TestMethod]
	[DataRow(CelebrationEffect.Confetti)]
	[DataRow(CelebrationEffect.Fireworks)]
	[DataRow(CelebrationEffect.Snow)]
	public void TheSameSeedPlansTheSameAndAnotherDoesNot(CelebrationEffect effect)
	{
		var first = Plan(effect, seed: 42).Select(Describe).ToList();

		CollectionAssert.AreEqual(first, Plan(effect, seed: 42).Select(Describe).ToList());
		CollectionAssert.AreNotEqual(first, Plan(effect, seed: 43).Select(Describe).ToList());
	}

	[TestMethod]
	public void ConfettiUsesTheFiveBrandColours()
	{
		var colours = Plan(CelebrationEffect.Confetti).Select(piece => piece.Color).Distinct().ToList();

		CollectionAssert.AreEquivalent(Palette, colours);
	}

	[TestMethod]
	public void SnowIsWhite() =>
		Assert.IsTrue(Plan(CelebrationEffect.Snow).All(piece => piece.Color == Colors.White && piece.Shape == CelebrationShape.Dot));

	[TestMethod]
	public void ConfettiAreSpinningStrips()
	{
		var pieces = Plan(CelebrationEffect.Confetti);

		Assert.IsTrue(pieces.All(piece => piece.Shape == CelebrationShape.Strip && piece.Height > piece.Width));
		Assert.IsTrue(pieces.All(piece => Math.Abs(piece.Spin) >= 180 && piece.Flips >= 1));
	}

	[TestMethod]
	public void SnowFallsSlowerThanConfetti()
	{
		var slowestConfetti = Plan(CelebrationEffect.Confetti).Max(piece => Speed(piece));
		var fastestSnow = Plan(CelebrationEffect.Snow).Max(piece => Speed(piece));

		Assert.IsTrue(fastestSnow < slowestConfetti * 0.8, $"Snow {fastestSnow}, confetti {slowestConfetti}");

		static double Speed(CelebrationPiece piece) => (piece.Path[^1].Y - piece.Path[0].Y) / piece.Duration.TotalSeconds;
	}

	[TestMethod]
	[DataRow(CelebrationEffect.Confetti, 1366, 768)]
	[DataRow(CelebrationEffect.Confetti, 360, 640)]
	[DataRow(CelebrationEffect.Snow, 3440, 1440)]
	[DataRow(CelebrationEffect.Snow, 844, 390)]
	public void FallingShapesComeInFromAboveOrFadeInAndLeaveAtTheBottom(CelebrationEffect effect, double width, double height)
	{
		foreach (var piece in Plan(effect, width, height))
		{
			var first = piece.Path[0];
			var last = piece.Path[^1];
			Assert.IsTrue(first.Y + piece.Height < 0 || piece.Fade[0].Opacity == 0, Describe(piece));
			Assert.IsTrue(last.Y - piece.Height > height, Describe(piece));
		}
	}

	[TestMethod]
	[DataRow(CelebrationEffect.Confetti, 1366, 768)]
	[DataRow(CelebrationEffect.Confetti, 3440, 1440)]
	[DataRow(CelebrationEffect.Snow, 360, 640)]
	public void FallingShapesSpreadOverTheWholeWidth(CelebrationEffect effect, double width, double height)
	{
		var columns = Plan(effect, width, height)
			.GroupBy(piece => (int)Math.Clamp(piece.Path[0].X / width * 5, 0, 4))
			.ToDictionary(group => group.Key, group => group.Count());

		for (var column = 0; column < 5; column++)
		{
			Assert.IsTrue(columns.GetValueOrDefault(column) >= 8, $"Column {column}: {columns.GetValueOrDefault(column)}");
		}
	}

	[TestMethod]
	[DataRow(1366, 768)]
	[DataRow(360, 640)]
	[DataRow(844, 390)]
	[DataRow(3440, 1440)]
	public void FireworksBurstAllOverAndNotInTheCorners(double width, double height)
	{
		var bursts = Plan(CelebrationEffect.Fireworks, width, height)
			.GroupBy(piece => (piece.Path[0].X, piece.Path[0].Y))
			.ToList();

		Assert.AreEqual(6, bursts.Count);
		foreach (var burst in bursts)
		{
			var (x, y) = burst.Key;
			Assert.IsTrue(x >= 0.1 * width && x <= 0.9 * width, $"x {x}");
			Assert.IsTrue(y >= 0.1 * height && y <= 0.6 * height, $"y {y}");
			Assert.AreEqual(10, burst.Count());
			Assert.AreEqual(1, burst.Select(piece => piece.Color).Distinct().Count());
			CollectionAssert.Contains(Palette, burst.First().Color);
		}

		var thirds = bursts.Select(burst => (int)(burst.Key.X / width * 3)).Distinct().Count();
		Assert.AreEqual(3, thirds);
	}

	[TestMethod]
	public void FireworkSparksAreStreaksThatFlyOutAndFade()
	{
		foreach (var spark in Plan(CelebrationEffect.Fireworks))
		{
			Assert.AreEqual(CelebrationShape.Strip, spark.Shape);
			var centre = spark.Path[0];
			var end = spark.Path[^1];
			Assert.IsTrue(Math.Sqrt(Math.Pow(end.X - centre.X, 2) + Math.Pow(end.Y - centre.Y, 2)) > 40, Describe(spark));
			Assert.AreEqual(1, spark.Fade[0].Opacity);
			Assert.AreEqual(0, spark.Fade[^1].Opacity);
		}
	}

	[TestMethod]
	[DataRow(CelebrationEffect.Confetti)]
	[DataRow(CelebrationEffect.Fireworks)]
	[DataRow(CelebrationEffect.Snow)]
	public void PathsAndFadesRunFromStartToEnd(CelebrationEffect effect)
	{
		foreach (var piece in Plan(effect))
		{
			AssertRuns(piece.Path.Select(point => point.Progress).ToList());
			AssertRuns(piece.Fade.Select(point => point.Progress).ToList());
			Assert.IsTrue(piece.Fade.All(point => point.Opacity is >= 0 and <= 1));
		}

		static void AssertRuns(List<double> progress)
		{
			Assert.AreEqual(0, progress[0]);
			Assert.AreEqual(1, progress[^1]);
			Assert.IsTrue(progress.Zip(progress.Skip(1)).All(pair => pair.Second > pair.First));
		}
	}

	[TestMethod]
	[DataRow(CelebrationEffect.Confetti)]
	[DataRow(CelebrationEffect.Fireworks)]
	[DataRow(CelebrationEffect.Snow)]
	public void ShapesAreSmallOnPhonesAndNeverTiny(CelebrationEffect effect)
	{
		foreach (var (width, height) in new[] { (360.0, 640.0), (3440.0, 1440.0) })
		{
			Assert.IsTrue(Plan(effect, width, height).All(piece => piece.Width >= 3 && piece.Height <= 24));
		}
	}
}
