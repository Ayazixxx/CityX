using CityX.Character;
using CityX.Net;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// The server answers each client's asks for a design within an allowance (bug sweep 2026-11-25, 8: "no limit on requests"): a full hub's
    /// shirts at once for a joining player, then a steady trickle; one client's asks never spend another's.
    /// </summary>
    public sealed class RequestBudgetTests
    {
        [Test]
        public void AJoiningPlayerIsAnsweredAFullHubAtOnceThenATrickle()
        {
            var budget = new RequestBudget(DesignNetwork.AsksAtOnce, DesignNetwork.AsksPerSecond);
            for (int i = 0; i < DesignNetwork.AsksAtOnce; i++)
            {
                Assert.IsTrue(budget.Allow(7, 10.0f), $"ask {i} of a joining player's first look round is refused");
            }
            Assert.IsFalse(budget.Allow(7, 10.0f), "a client asking without end is answered without end");
            Assert.IsTrue(budget.Allow(8, 10.0f), "one client's asks spent another's allowance");
            Assert.IsFalse(budget.Allow(7, 10.2f), "the allowance fills faster than its rate");
            Assert.IsTrue(budget.Allow(7, 10.6f), "half a second on, an ask is still refused");
            Assert.IsFalse(budget.Allow(7, 10.6f));
            for (int i = 0; i < DesignNetwork.AsksAtOnce; i++)
            {
                Assert.IsTrue(budget.Allow(7, 1000.0f), "a long rest does not fill the allowance again");
            }
            Assert.IsFalse(budget.Allow(7, 1000.0f), "a long rest fills it past its size");
        }

        /// <summary>A client spamming asks is told "not there" past its allowance, so the ask-again backoff of an honest client covers it.</summary>
        [Test]
        public void ARefusedAskIsAskedAgainLater()
        {
            Assert.Greater(DesignNetwork.AskAgainAfter(1), 0.0f);
            Assert.LessOrEqual(DesignNetwork.AskAgainAfter(50), DesignNetwork.AskAgainAtMostSeconds, "a refused client waits for ever");
        }
    }
}
