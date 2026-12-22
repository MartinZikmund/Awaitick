using Awaitick.Core.Services.Home;

namespace Awaitick.Core.Tests.Home;

[TestClass]
public class EventDeckTests
{
	private static EventDeck Deck(string current, params string[] ids)
	{
		EventDeck deck = new();
		deck.Load(ids);
		Assert.IsTrue(deck.Select(current));
		return deck;
	}

	[TestMethod]
	public void NextLoopsToTheFirst()
	{
		var deck = Deck("C", "A", "B", "C");

		deck.Next();

		Assert.AreEqual("A", deck.CurrentId);
	}

	[TestMethod]
	public void PreviousLoopsToTheLast()
	{
		var deck = Deck("A", "A", "B", "C");

		deck.Previous();

		Assert.AreEqual("C", deck.CurrentId);
	}

	[TestMethod]
	public void OneEventStays()
	{
		var deck = Deck("A", "A");

		deck.Next();
		Assert.AreEqual("A", deck.CurrentId);
		deck.Previous();
		Assert.AreEqual("A", deck.CurrentId);
	}

	[TestMethod]
	public void ReloadKeepsTheCurrentEvent()
	{
		var deck = Deck("B", "A", "B", "C");

		deck.Load(new[] { "C", "B", "A" });

		Assert.AreEqual("B", deck.CurrentId);
		Assert.AreEqual(1, deck.CurrentIndex);
	}

	[TestMethod]
	public void DeletingTheCurrentShowsTheNext()
	{
		var deck = Deck("B", "A", "B", "C");

		deck.Load(new[] { "A", "C" });

		Assert.AreEqual("C", deck.CurrentId);
	}

	[TestMethod]
	public void DeletingTheLastPositionWraps()
	{
		var deck = Deck("B", "A", "B");

		deck.Load(new[] { "A" });

		Assert.AreEqual("A", deck.CurrentId);
	}

	[TestMethod]
	public void EmptyHasNoCurrent()
	{
		EventDeck deck = new();

		deck.Load(Array.Empty<string>());
		deck.Next();

		Assert.IsNull(deck.CurrentId);
	}

	[TestMethod]
	public void FirstLoadShowsTheFirst()
	{
		EventDeck deck = new();

		deck.Load(new[] { "A", "B" });

		Assert.AreEqual("A", deck.CurrentId);
	}

	[TestMethod]
	public void SelectUnknownIdChangesNothing()
	{
		var deck = Deck("B", "A", "B");

		Assert.IsFalse(deck.Select("Z"));
		Assert.AreEqual("B", deck.CurrentId);
	}

	[TestMethod]
	public void MoveKeepsTheCurrentEvent()
	{
		var deck = Deck("B", "A", "B", "C");

		deck.Move("C", 0);

		CollectionAssert.AreEqual(new[] { "C", "A", "B" }, deck.Ids.ToArray());
		Assert.AreEqual("B", deck.CurrentId);
		Assert.AreEqual(2, deck.CurrentIndex);
	}
}
