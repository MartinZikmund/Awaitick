using Awaitick.Core.Models.Display;
using Microsoft.UI;
using Windows.UI;

namespace Awaitick.Core.Services.Display;

public enum CelebrationShape
{
	Strip,
	Dot,
}

/// <summary>
/// Where the centre of a shape is, in DIPs, at a share of its way.
/// </summary>
public readonly record struct CelebrationPoint(double Progress, double X, double Y);

public readonly record struct CelebrationFade(double Progress, double Opacity);

/// <summary>
/// One shape of a celebration effect: its look, when it goes, its way, how much it turns and how often it flips over.
/// </summary>
public sealed record CelebrationPiece(
	CelebrationShape Shape,
	double Width,
	double Height,
	Color Color,
	TimeSpan Delay,
	TimeSpan Duration,
	IReadOnlyList<CelebrationPoint> Path,
	IReadOnlyList<CelebrationFade> Fade,
	double Angle,
	double Spin,
	double Flips);

/// <summary>
/// Plans the shapes of a celebration effect, at random within each effect's recipe; the same seed plans the same.
/// </summary>
public static class CelebrationPlanner
{
	public const int PoolSize = 60;

	public static readonly TimeSpan Length = TimeSpan.FromSeconds(10);

	private const int Bursts = 6;
	private const int FallPoints = 17;
	private const int BurstPoints = 13;

	private static readonly Color[] Palette =
	[
		Color.FromArgb(0xFF, 0xF8, 0xD6, 0x05),
		Color.FromArgb(0xFF, 0x28, 0xAF, 0xEA),
		Color.FromArgb(0xFF, 0xFF, 0x5D, 0x8F),
		Colors.White,
		Color.FromArgb(0xFF, 0x7B, 0xE4, 0x95),
	];

	private static readonly CelebrationFade[] SparkFade = [new(0, 1), new(0.55, 1), new(1, 0)];

	private static readonly FallRecipe Confetti = new(
		Palette,
		CelebrationShape.Strip,
		Size: new(8, 12),
		Aspect: 1.5,
		Duration: new(3.6, 4.8),
		LastStart: 5,
		Sway: new(8, 26),
		SwayCycles: new(1, 2.5),
		Spin: new(240, 720),
		Flips: new(1.5, 4),
		Opacity: new(1, 1),
		ShareStartingInside: 0.35);

	private static readonly FallRecipe Snow = new(
		[Colors.White],
		CelebrationShape.Dot,
		Size: new(5, 10),
		Aspect: 1,
		Duration: new(6, 7.4),
		LastStart: 2.4,
		Sway: new(12, 36),
		SwayCycles: new(0.6, 1.4),
		Spin: new(0, 0),
		Flips: new(0, 0),
		Opacity: new(0.6, 0.95),
		ShareStartingInside: 0.5);

	public static IReadOnlyList<CelebrationPiece> Plan(CelebrationEffect effect, double width, double height, int seed)
	{
		if (width <= 0 || height <= 0)
		{
			return Array.Empty<CelebrationPiece>();
		}

		Random random = new(seed);
		var scale = Math.Clamp(Math.Min(width, height) / 700, 0.8, 1.3);
		return effect switch
		{
			CelebrationEffect.Confetti => Fall(Confetti, width, height, scale, random),
			CelebrationEffect.Snow => Fall(Snow, width, height, scale, random),
			CelebrationEffect.Fireworks => Fireworks(width, height, scale, random),
			_ => Array.Empty<CelebrationPiece>(),
		};
	}

	// Each shape gets its own column and start time, so they cover the whole width and the whole time.
	// Some start inside the window and fade in, so there is something to see at once.
	private static List<CelebrationPiece> Fall(FallRecipe recipe, double width, double height, double scale, Random random)
	{
		var inside = (int)Math.Round(PoolSize * recipe.ShareStartingInside);
		var columns = Shuffled(PoolSize, random);
		var starts = Shuffled(PoolSize - inside, random);
		List<CelebrationPiece> pieces = new(PoolSize);
		for (var i = 0; i < PoolSize; i++)
		{
			var pieceWidth = recipe.Size.Pick(random) * scale;
			var pieceHeight = pieceWidth * recipe.Aspect;
			var top = -pieceHeight * 1.5;
			var bottom = height + pieceHeight * 1.5;
			var x = (columns[i] + random.NextDouble()) / PoolSize * width;
			var fullDuration = recipe.Duration.Pick(random);
			var opacity = recipe.Opacity.Pick(random);

			var startsInside = i < inside;
			var startY = startsInside ? random.NextDouble() * 0.6 * height : top;
			var duration = fullDuration * (bottom - startY) / (bottom - top);
			var delay = startsInside
				? random.NextDouble() * 0.6
				: recipe.LastStart * Math.Pow((starts[i - inside] + random.NextDouble()) / (PoolSize - inside), 1.6);

			var sway = recipe.Sway.Pick(random);
			var cycles = recipe.SwayCycles.Pick(random) * duration / fullDuration;
			var phase = random.NextDouble() * 2 * Math.PI;
			List<CelebrationPoint> path = new(FallPoints);
			for (var point = 0; point < FallPoints; point++)
			{
				var progress = (double)point / (FallPoints - 1);
				path.Add(new(
					progress,
					x + sway * Math.Sin(2 * Math.PI * cycles * progress + phase),
					startY + (bottom - startY) * progress));
			}

			CelebrationFade[] fade = startsInside
				? [new(0, 0), new(Math.Min(0.15, 0.4 / duration), opacity), new(1, opacity)]
				: [new(0, opacity), new(1, opacity)];

			pieces.Add(new(
				recipe.Shape,
				pieceWidth,
				pieceHeight,
				recipe.Colors[i % recipe.Colors.Length],
				TimeSpan.FromSeconds(delay),
				TimeSpan.FromSeconds(duration),
				path,
				fade,
				random.NextDouble() * 360,
				recipe.Spin.Pick(random) * (random.Next(2) == 0 ? -1 : 1),
				recipe.Flips.Pick(random)));
		}

		return pieces;
	}

	// Bursts one after another, each in one colour, spread across the window and away from its edges.
	// Sparks are streaks pointing the way they fly.
	private static List<CelebrationPiece> Fireworks(double width, double height, double scale, Random random)
	{
		const int sparks = PoolSize / Bursts;
		var slots = Shuffled(Bursts, random);
		var firstColour = random.Next(Palette.Length);
		var radius = Math.Clamp(0.2 * Math.Min(width, height), 70, 240);
		List<CelebrationPiece> pieces = new(PoolSize);
		for (var burst = 0; burst < Bursts; burst++)
		{
			var centreX = width * (0.12 + 0.76 * (slots[burst] + 0.2 + 0.6 * random.NextDouble()) / Bursts);
			var centreY = height * (0.15 + 0.35 * random.NextDouble());
			var at = burst * 1.2 + random.NextDouble() * 0.4;
			var colour = Palette[(firstColour + burst) % Palette.Length];
			var turn = random.NextDouble() * 2 * Math.PI;
			for (var spark = 0; spark < sparks; spark++)
			{
				var angle = turn + 2 * Math.PI * (spark + 0.3 * random.NextDouble()) / sparks;
				var reach = radius * (0.7 + 0.3 * random.NextDouble());
				var drop = 0.35 * radius;
				List<CelebrationPoint> path = new(BurstPoints);
				for (var point = 0; point < BurstPoints; point++)
				{
					var progress = (double)point / (BurstPoints - 1);
					var distance = reach * (1 - Math.Pow(1 - progress, 3));
					path.Add(new(
						progress,
						centreX + Math.Cos(angle) * distance,
						centreY + Math.Sin(angle) * distance + drop * progress * progress));
				}

				pieces.Add(new(
					CelebrationShape.Strip,
					4 * scale,
					16 * scale,
					colour,
					TimeSpan.FromSeconds(at),
					TimeSpan.FromSeconds(2.2 + 0.5 * random.NextDouble()),
					path,
					SparkFade,
					angle * 180 / Math.PI - 90,
					0,
					0));
			}
		}

		return pieces;
	}

	private static int[] Shuffled(int count, Random random)
	{
		var order = Enumerable.Range(0, count).ToArray();
		random.Shuffle(order);
		return order;
	}

	private readonly record struct Range(double Min, double Max)
	{
		public double Pick(Random random) => Min + (Max - Min) * random.NextDouble();
	}

	/// <summary>
	/// How a falling effect looks and moves. Sizes in DIPs before scaling, times in seconds, sway in DIPs, spin in degrees.
	/// </summary>
	private sealed record FallRecipe(
		Color[] Colors,
		CelebrationShape Shape,
		Range Size,
		double Aspect,
		Range Duration,
		double LastStart,
		Range Sway,
		Range SwayCycles,
		Range Spin,
		Range Flips,
		Range Opacity,
		double ShareStartingInside);
}
