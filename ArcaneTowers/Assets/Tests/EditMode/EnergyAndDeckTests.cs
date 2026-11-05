using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    /// <summary>Правила енергії (розділ 4) і колоди (розділ 5).</summary>
    public class EnergyAndDeckTests
    {
        private GameObject temp;
        private readonly List<Object> createdAssets = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            if (temp != null) Object.DestroyImmediate(temp);
            foreach (Object asset in createdAssets) Object.DestroyImmediate(asset);
            createdAssets.Clear();
        }

        private EnergySystem CreateEnergy()
        {
            temp = new GameObject("Energy");
            var energy = temp.AddComponent<EnergySystem>();
            energy.ResetToStart(); // у EditMode Awake не викликається
            return energy;
        }

        private List<CardData> CreateCards(int count)
        {
            var cards = new List<CardData>();
            for (int i = 0; i < count; i++)
            {
                var card = ScriptableObject.CreateInstance<UnitCardData>();
                card.name = $"Card{i}";
                card.cost = i + 1;
                cards.Add(card);
                createdAssets.Add(card);
            }
            return cards;
        }

        [Test]
        public void Energy_StartsAtFive_MaxTen()
        {
            EnergySystem energy = CreateEnergy();
            Assert.AreEqual(5f, energy.Current, 0.001f);
            Assert.AreEqual(10f, energy.Max, 0.001f);
        }

        [Test]
        public void Energy_RegeneratesOnePerTwoSeconds()
        {
            EnergySystem energy = CreateEnergy();
            energy.Regenerate(2f, lastMinute: false);
            Assert.AreEqual(6f, energy.Current, 0.001f);
        }

        [Test]
        public void Energy_LastMinute_RegeneratesOnePerSecond()
        {
            EnergySystem energy = CreateEnergy();
            energy.Regenerate(2f, lastMinute: true);
            Assert.AreEqual(7f, energy.Current, 0.001f);
        }

        [Test]
        public void Energy_DoesNotExceedMax()
        {
            EnergySystem energy = CreateEnergy();
            energy.Regenerate(100f, lastMinute: false);
            Assert.AreEqual(10f, energy.Current, 0.001f);
        }

        [Test]
        public void Energy_TrySpend_FailsWhenNotEnough_AndDoesNotChangeAmount()
        {
            EnergySystem energy = CreateEnergy();
            Assert.IsFalse(energy.TrySpend(6));
            Assert.AreEqual(5f, energy.Current, 0.001f);

            Assert.IsTrue(energy.TrySpend(5));
            Assert.AreEqual(0f, energy.Current, 0.001f);
        }

        [Test]
        public void Deck_HasFourInHand_TwoInQueue()
        {
            var deck = new Deck(CreateCards(6));
            Assert.AreEqual(4, deck.Hand.Count);
            Assert.AreEqual(2, deck.Queue.Count);
        }

        [Test]
        public void Deck_UsedCard_GoesToEndOfQueue_NextTakesItsSlot()
        {
            List<CardData> cards = CreateCards(6);
            var deck = new Deck(cards); // без перемішування: рука 0-3, черга 4-5

            CardData used = deck.Hand[1];
            CardData expectedNext = deck.Next;

            deck.Use(1);

            Assert.AreSame(expectedNext, deck.Hand[1], "На місце зіграної карти стає перша з черги");
            Assert.AreSame(used, deck.Queue.Last(), "Зіграна карта йде в кінець черги");
            Assert.AreEqual(4, deck.Hand.Count);
            Assert.AreEqual(2, deck.Queue.Count);
        }

        [Test]
        public void Deck_AlwaysContainsAllSixCards_AfterManyPlays()
        {
            List<CardData> cards = CreateCards(6);
            var deck = new Deck(cards, new System.Random(42));

            for (int i = 0; i < 50; i++)
            {
                deck.Use(i % 4);
                var all = deck.Hand.Concat(deck.Queue).ToList();
                CollectionAssert.AreEquivalent(cards, all);
            }
        }

        [Test]
        public void MatchTimer_Format()
        {
            Assert.AreEqual("4:00", MatchTimer.Format(240f));
            Assert.AreEqual("1:00", MatchTimer.Format(60f));
            Assert.AreEqual("0:05", MatchTimer.Format(4.2f));
            Assert.AreEqual("0:00", MatchTimer.Format(0f));
        }
    }
}
